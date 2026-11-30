using Photon.Pun;
using Photon.Voice.PUN;
using Photon.Voice.Unity;
using UnityEngine;

// SOLO PARA DEBUG. Va en el prefab del jugador (objeto raíz). Borralo cuando termines.
// Muestra en pantalla, para cada jugador:
//  - Mi jugador: si estoy transmitiendo y cuánto volumen capta el micrófono.
//  - El otro: si llegan paquetes de voz, si el Speaker reproduce y cuánto volumen sale del Audio Source.
public class VoiceDebugHUD : MonoBehaviour
{
    [SerializeField] private Recorder recorder;
    [SerializeField] private Speaker speaker;
    [SerializeField] private AudioSource speakerSource;

    private PhotonView view;
    private PhotonVoiceView voiceView;
    private readonly float[] samples = new float[256];
    private float outputLevel;

    void Awake()
    {
        view = GetComponent<PhotonView>();
        voiceView = GetComponent<PhotonVoiceView>();
    }

    void Update()
    {
        if (view.IsMine || speakerSource == null) return;

        // Volumen real que está sacando el Audio Source del otro jugador (0 = silencio)
        speakerSource.GetOutputData(samples, 0);
        float sum = 0f;
        foreach (float s in samples) sum += s * s;
        outputLevel = Mathf.Sqrt(sum / samples.Length);
    }

    void OnGUI()
    {
        var client = PunVoiceClient.Instance;
        GUI.color = Color.yellow;

        if (view.IsMine)
        {
            GUI.Label(new Rect(10, 10, 600, 25),
                $"[YO] Transmitiendo: {recorder.IsCurrentlyTransmitting}   " +
                $"Nivel micrófono: {recorder.LevelMeter.CurrentAvgAmp:0.000}");
            if (client != null)
                GUI.Label(new Rect(10, 35, 600, 25),
                    $"Frames de voz recibidos/seg: {client.FramesReceivedPerSecond:0.0}   " +
                    $"Perdidos: {client.FramesLostPercent:0.0}%");
        }
        else
        {
            float dist = Camera.main != null
                ? Vector3.Distance(Camera.main.transform.position, transform.position) : -1f;

            GUI.Label(new Rect(10, 60, 700, 25),
                $"[OTRO] Hablando: {voiceView != null && voiceView.IsSpeaking}   " +
                $"Speaker reproduce: {speaker.IsPlaying}   " +
                $"Nivel que sale: {outputLevel:0.000}");
            GUI.Label(new Rect(10, 85, 700, 25),
                $"Spatial Blend: {speakerSource.spatialBlend}   Volumen: {speakerSource.volume}   " +
                $"Mute: {speakerSource.mute}   Distancia: {dist:0.0} m (Max {speakerSource.maxDistance})");
        }
    }
}
