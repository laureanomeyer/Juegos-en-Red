using TMPro;
using UnityEngine;
using UnityEngine.UI;

// GAME LOOP / UI. Muestra el sprite de un Pokémon (PokeAPI) en una Image de un Canvas.
// Va directamente en el objeto Image: el RequireComponent lo agrega si falta
// y el script lo toma solo, no hay nada que arrastrar.
//
// Sirve para la consola: cada jugador ve su propia UI, y como el número de Pokémon
// está en el prefab, no hace falta sincronizar nada por red.
[RequireComponent(typeof(Image))]
public class PokemonImage : MonoBehaviour
{
    [Tooltip("Número de Pokédex (ej: 25 = Pikachu). Usá los mismos que los cuadros")]
    [SerializeField] int pokemonId = 25;
    [Tooltip("Opcional: texto donde mostrar el nombre del Pokémon")]
    [SerializeField] TMP_Text nameLabel;

    Image _image;

    void Awake()
    {
        _image = GetComponent<Image>();
        _image.preserveAspect = true;   // el sprite no se estira al tamaño del rectángulo
        _image.enabled = false;         // oculta hasta que llegue la imagen
    }

    void Start()
    {
        PokemonService.Instance.Get(pokemonId, Apply);
    }

    void Apply(PokemonData data)
    {
        if (this == null || data == null) return;   // la UI ya no existe, o falló la descarga

        _image.sprite = data.Sprite;
        _image.enabled = true;

        if (nameLabel != null) nameLabel.text = data.DisplayName;
    }
}
