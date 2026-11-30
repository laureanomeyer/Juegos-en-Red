using TMPro;
using UnityEngine;

// GAME LOOP. Pantalla de victoria: muestra el panel, la cuenta regresiva y bloquea el input mientras está abierta.
// Va en un objeto que NO sea el panel (el panel se apaga y se prende).
public class VictoryScreen : MonoBehaviour
{
    [SerializeField] VictoryCondition victory;
    [Tooltip("Panel de la UI con el cartel de victoria. Arranca oculto.")]
    [SerializeField] GameObject panel;
    [Tooltip("Opcional: texto de la cuenta regresiva")]
    [SerializeField] TMP_Text countdownLabel;
    [SerializeField] string countdownFormat = "Volviendo a la sala central en {0}...";

    float _restartAt;
    bool _uiOpen;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable()
    {
        if (victory == null) { Debug.LogError("[VictoryScreen] Falta asignar VictoryCondition.", this); return; }
        victory.VictoryChanged += Show;
        if (victory.IsVictory) Show(true);
    }

    void OnDisable()
    {
        if (victory != null) victory.VictoryChanged -= Show;
        SetUiOpen(false);
    }

    void Show(bool visible)
    {
        if (panel != null) panel.SetActive(visible);
        if (visible) _restartAt = Time.unscaledTime + victory.RestartDelay;
        SetUiOpen(visible);
    }

    void Update()
    {
        if (!_uiOpen || countdownLabel == null) return;
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, _restartAt - Time.unscaledTime));
        countdownLabel.text = string.Format(countdownFormat, seconds);
    }

    // Mientras está abierta: sin movimiento ni cámara (UIState) y con el mouse libre
    void SetUiOpen(bool open)
    {
        if (_uiOpen == open) return;
        _uiOpen = open;

        if (open) UIState.Open(); else UIState.Close();
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }
}