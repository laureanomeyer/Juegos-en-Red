using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// Datos de un Pokémon ya listos para usar
public class PokemonData
{
    public int Id;
    public string Name;     // como lo manda la API, ej: "pikachu"
    public Sprite Sprite;   // 1 unidad de ancho (Pixels Per Unit = ancho de la imagen)

    public string DisplayName =>
        string.IsNullOrEmpty(Name) ? "" : char.ToUpper(Name[0]) + Name.Substring(1);
}

// Solo los campos que usamos de la respuesta de https://pokeapi.co/api/v2/pokemon/{id}
// (JsonUtility ignora el resto del JSON)
[Serializable] class PokeApiSprites { public string front_default; }
[Serializable] class PokeApiPokemon { public int id; public string name; public PokeApiSprites sprites; }
[Serializable] class PokeApiCacheInfo { public int id; public string name; }

// SERVICIO. Descarga el sprite y el nombre de un Pokémon desde PokeAPI.
// No usa Photon ni conoce el juego: es independiente, cualquier script lo puede pedir.
//
// La política de uso de PokeAPI pide cachear localmente todo lo que se descarga, así que:
//   1) memoria  -> 2) disco (persistentDataPath/pokemon)  -> 3) red (solo si falta).
// Se crea solo la primera vez que alguien lo usa.
public class PokemonService : MonoBehaviour
{
    const string ApiUrl = "https://pokeapi.co/api/v2/pokemon/";
    const int TimeoutSeconds = 10;

    static PokemonService _instance;

    public static PokemonService Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("PokemonService");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<PokemonService>();
            }
            return _instance;
        }
    }

    readonly Dictionary<int, PokemonData> _memory = new Dictionary<int, PokemonData>();
    readonly Dictionary<int, List<Action<PokemonData>>> _pending = new Dictionary<int, List<Action<PokemonData>>>();

    string CacheFolder => Path.Combine(Application.persistentDataPath, "pokemon");

    // Pide un Pokémon por su número de Pokédex. onDone recibe null si no se pudo obtener.
    // Si ya está en memoria se llama en el acto; si ya hay una descarga en curso, se suma a la espera.
    public void Get(int pokemonId, Action<PokemonData> onDone)
    {
        if (_memory.TryGetValue(pokemonId, out var cached))
        {
            onDone?.Invoke(cached);
            return;
        }

        if (_pending.TryGetValue(pokemonId, out var waiting))
        {
            waiting.Add(onDone);
            return;
        }

        _pending[pokemonId] = new List<Action<PokemonData>> { onDone };
        StartCoroutine(Load(pokemonId));
    }

    IEnumerator Load(int id)
    {
        string infoPath = Path.Combine(CacheFolder, id + ".json");
        string pngPath = Path.Combine(CacheFolder, id + ".png");

        string pokemonName = null;
        byte[] pngBytes = null;

        // 1) Disco
        if (File.Exists(infoPath) && File.Exists(pngPath))
        {
            try
            {
                pokemonName = JsonUtility.FromJson<PokeApiCacheInfo>(File.ReadAllText(infoPath)).name;
                pngBytes = File.ReadAllBytes(pngPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PokeAPI] Caché ilegible para el Pokémon {id}, se vuelve a descargar. {e.Message}");
                pokemonName = null;
                pngBytes = null;
            }
        }

        // 2) Red, solo si no estaba en disco
        if (pngBytes == null)
        {
            string spriteUrl;

            using (var request = UnityWebRequest.Get(ApiUrl + id))
            {
                request.timeout = TimeoutSeconds;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[PokeAPI] No se pudo obtener el Pokémon {id}: {request.error}");
                    Finish(id, null);
                    yield break;
                }

                var dto = JsonUtility.FromJson<PokeApiPokemon>(request.downloadHandler.text);
                pokemonName = dto.name;
                spriteUrl = dto.sprites != null ? dto.sprites.front_default : null;
            }

            if (string.IsNullOrEmpty(spriteUrl))
            {
                Debug.LogWarning($"[PokeAPI] El Pokémon {id} no tiene sprite frontal.");
                Finish(id, null);
                yield break;
            }

            using (var request = UnityWebRequest.Get(spriteUrl))
            {
                request.timeout = TimeoutSeconds;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[PokeAPI] No se pudo descargar el sprite del Pokémon {id}: {request.error}");
                    Finish(id, null);
                    yield break;
                }

                pngBytes = request.downloadHandler.data;
            }

            // Guardamos para no volver a pedirlo (política de uso de PokeAPI)
            try
            {
                Directory.CreateDirectory(CacheFolder);
                File.WriteAllBytes(pngPath, pngBytes);
                File.WriteAllText(infoPath, JsonUtility.ToJson(new PokeApiCacheInfo { id = id, name = pokemonName }));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PokeAPI] No se pudo guardar el caché del Pokémon {id}: {e.Message}");
            }
        }

        // 3) Imagen -> Sprite
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(pngBytes))
        {
            Debug.LogWarning($"[PokeAPI] La imagen del Pokémon {id} está dañada.");
            Destroy(texture);
            DeleteCache(infoPath, pngPath);
            Finish(id, null);
            yield break;
        }

        texture.filterMode = FilterMode.Point;   // pixel art nítido
        texture.wrapMode = TextureWrapMode.Clamp;

        var sprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            texture.width);   // Pixels Per Unit = ancho: el sprite mide 1 unidad de ancho

        Finish(id, new PokemonData { Id = id, Name = pokemonName, Sprite = sprite });
    }

    void Finish(int id, PokemonData data)
    {
        if (data != null) _memory[id] = data;

        if (_pending.TryGetValue(id, out var callbacks))
        {
            _pending.Remove(id);
            foreach (var callback in callbacks) callback?.Invoke(data);
        }
    }

    static void DeleteCache(string infoPath, string pngPath)
    {
        try
        {
            if (File.Exists(infoPath)) File.Delete(infoPath);
            if (File.Exists(pngPath)) File.Delete(pngPath);
        }
        catch (Exception) { /* si no se puede borrar, no pasa nada */ }
    }
}
