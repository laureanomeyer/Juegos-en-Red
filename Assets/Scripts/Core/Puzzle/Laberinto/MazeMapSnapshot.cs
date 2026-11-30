using System.Collections;
using UnityEngine;

// GAME LOOP. Cámara ortográfica cenital que "saca una foto" del laberinto a una RenderTexture
// para el mapa. Dibuja unos frames y se apaga: la RenderTexture conserva la imagen y no cuesta nada más.
// Funciona igual con Built-in y URP (no usa Camera.Render()).
[RequireComponent(typeof(Camera))]
public class MazeMapSnapshot : MonoBehaviour
{
    [Tooltip("Frames que la cámara queda prendida antes de apagarse")]
    [SerializeField] int framesToRender = 3;

    IEnumerator Start()
    {
        var cam = GetComponent<Camera>();
        cam.enabled = true;

        for (int i = 0; i < Mathf.Max(1, framesToRender); i++)
            yield return new WaitForEndOfFrame();

        cam.enabled = false;
    }
}