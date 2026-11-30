using System.Collections;
using UnityEngine;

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