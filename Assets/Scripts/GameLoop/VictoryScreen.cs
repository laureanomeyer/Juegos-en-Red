using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class VictoryScreen : MonoBehaviour
{
    [SerializeField] VictoryCondition victory;
    [Tooltip("Panel de la UI con el cartel de victoria. Arranca oculto.")]
    [SerializeField] GameObject panel;
    [Tooltip("Opcional: texto de la cuenta regresiva")]
    [SerializeField] TMP_Text countdownLabel;

    [Header("Localization")]
    [SerializeField] string tableName = "ScriptsStringsTable";
    [SerializeField] string countdownKey = "VictoryCountdownMsg";

    string countdownFormat = "Volviendo a la sala central en {0}...";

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

        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        StartCoroutine(LoadLocalizedStrings());
    }

    void OnDisable()
    {
        if (victory != null) victory.VictoryChanged -= Show;
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        SetUiOpen(false);
    }

    void OnLocaleChanged(Locale newLocale)
    {
        StartCoroutine(LoadLocalizedStrings());
    }

    IEnumerator LoadLocalizedStrings()
    {
        yield return LocalizationSettings.InitializationOperation;

        var op = LocalizationSettings.StringDatabase.GetLocalizedStringAsync("ScriptsStringsTable", "VictoryCountdownMsg");
        yield return op;

        if (!string.IsNullOrEmpty(op.Result))
            countdownFormat = op.Result;

        if (_uiOpen)
            UpdateCountdownText();
    }

    void Show(bool visible)
    {
        if (panel != null) panel.SetActive(visible);
        if (visible)
        {
            _restartAt = Time.unscaledTime + victory.RestartDelay;
            UpdateCountdownText();
        }
        SetUiOpen(visible);
    }

    void Update()
    {
        if (!_uiOpen || countdownLabel == null) return;
        UpdateCountdownText();
    }

    void UpdateCountdownText()
    {
        if (countdownLabel == null) return;
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, _restartAt - Time.unscaledTime));
        countdownLabel.text = string.Format(countdownFormat, seconds);
    }

    void SetUiOpen(bool open)
    {
        if (_uiOpen == open) return;
        _uiOpen = open;

        if (open) UIState.Open(); else UIState.Close();
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }
}
