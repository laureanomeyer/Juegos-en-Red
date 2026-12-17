#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Herramienta de prueba para la reconexión. NO hay que ponerla en ninguna escena:
/// se crea sola al dar Play (RuntimeInitializeOnLoadMethod) y solo existe en el Editor
/// y en Development Builds; en la Build final no se compila.
///
/// F9 (o el botón arriba a la derecha) corta la red: Photon pierde el 100% de los paquetes
/// que entran y salen, como si se desenchufara el cable. Volver a apretar F9 la restaura.
/// </summary>
public class DebugDisconnect : MonoBehaviour
{
    private bool cut;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var go = new GameObject("DebugDisconnect");
        DontDestroyOnLoad(go);
        go.AddComponent<DebugDisconnect>();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f9Key.wasPressedThisFrame) Toggle();
    }

    private void Toggle()
    {
        cut = !cut;

        // SimulateConnectionLoss(true) activa la simulación de red de Photon con 100% de pérdida.
        // El cliente deja de recibir respuestas y, al pasar DISCONNECT_TIMEOUT_MS (20 s),
        // Photon dispara OnDisconnected(ClientTimeout): la misma caída que con un corte real.
        // Con false se desactiva la simulación y la red vuelve a andar.
        PhotonNetwork.NetworkingClient.SimulateConnectionLoss(cut);

        Debug.LogWarning(cut
            ? "[DebugDisconnect] RED CORTADA. En ~20 s se detecta la caída. F9 para restaurar."
            : "[DebugDisconnect] Red restaurada. Los próximos intentos de reconexión deberían funcionar.");
    }

    private void OnGUI()
    {
        const float width = 260f;
        var rect = new Rect(Screen.width - width - 10f, 10f, width, 40f);
        string label = cut ? "Restaurar red (F9)" : "Cortar red (F9)";

        if (GUI.Button(rect, label)) Toggle();
    }
}
#endif
