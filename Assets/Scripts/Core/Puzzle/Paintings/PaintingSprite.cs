using UnityEngine;

// GAME LOOP. Muestra el sprite de un Pokémon (PokeAPI) sobre una cara del cuadro.
// El sprite lo dibuja un SpriteRenderer en un hijo del cuadro, pegado a la cara frontal.
// No necesita red: el número de Pokémon está en el prefab, así los dos jugadores ven lo mismo.
public class PaintingSprite : MonoBehaviour
{
    [Tooltip("Número de Pokédex (ej: 25 = Pikachu). Si es 0 se usa el Id del PaintingObject")]
    [SerializeField] int pokemonId;
    [Tooltip("Hijo con SpriteRenderer, pegado a la cara frontal del cuadro")]
    [SerializeField] SpriteRenderer target;
    [Tooltip("Tamaño con el que se ve el sprite, en unidades del mundo (no depende de la escala del cuadro)")]
    [SerializeField] float worldSize = 0.8f;

    public string PokemonName { get; private set; }

    void Start()
    {
        int id = pokemonId > 0 ? pokemonId : (TryGetComponent(out PaintingObject painting) ? painting.Id : 0);

        if (id <= 0 || target == null)
        {
            Debug.LogWarning($"[PaintingSprite] '{name}' necesita un Pokemon Id (o un Id en PaintingObject) y un Target.", this);
            return;
        }

        target.enabled = false;   // oculto hasta que llegue el sprite
        PokemonService.Instance.Get(id, Apply);
    }

    void Apply(PokemonData data)
    {
        if (this == null || data == null) return;   // el cuadro ya no existe, o falló la descarga

        PokemonName = data.DisplayName;
        target.sprite = data.Sprite;

        // Compensamos la escala del cuadro (suele ser un cubo aplastado) para que el sprite no se deforme
        Transform t = target.transform;
        Vector3 parentScale = t.parent != null ? t.parent.lossyScale : Vector3.one;
        t.localScale = new Vector3(worldSize / parentScale.x, worldSize / parentScale.y, 1f);

        target.enabled = true;
    }
}
