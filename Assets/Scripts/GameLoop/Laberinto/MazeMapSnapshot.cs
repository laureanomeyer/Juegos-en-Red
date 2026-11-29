using System.Collections;
using UnityEngine;

// GAME LOOP. Cámara ortográfica cenital que "saca una foto" del laberinto a una RenderTexture
// para el mapa. Dibuja un frame y se apaga: la RenderTexture conserva la imagen y no cuesta nada más.
// Funciona igual con Built-in y URP (no usa Camera.Render()).
[RequireComponent(typeof(Camera))]
public class MazeMapSnapshot : MonoBehaviour
{
    IEnumerator Start()
    {
        var cam = GetComponent<Camera>();
        cam.enabled = true;
        yield return new WaitForEndOfFrame();
        cam.enabled = false;
    }
}