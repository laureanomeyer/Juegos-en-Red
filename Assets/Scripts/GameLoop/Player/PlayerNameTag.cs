using TMPro;
using UnityEngine;

// GAME LOOP. Cartel con el nombre que flota sobre un jugador y mira siempre a la cámara.
// No sabe de dónde viene el nombre: alguien (la capa de red) le llama a SetName().
public class PlayerNameTag : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] bool faceCamera = true;

    void Awake()
    {
        // Los nombres de otros jugadores llegan por red: sin rich text para que
        // nadie pueda romper el cartel con etiquetas como <size=500>.
        if (label != null) label.richText = false;
    }

    public void SetName(string value)
    {
        if (label != null) label.text = value;
    }

    public void SetVisible(bool visible) => gameObject.SetActive(visible);

    void LateUpdate()
    {
        if (!faceCamera) return;

        var cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
    }
}
