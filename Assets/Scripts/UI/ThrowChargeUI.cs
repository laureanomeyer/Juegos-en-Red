using UnityEngine;
using UnityEngine.UI;

// Va en el panel de la barra de carga (con CanvasGroup). Se muestra solo mientras se carga.
[RequireComponent(typeof(CanvasGroup))]
public class ThrowChargeUI : MonoBehaviour
{
    [SerializeField] ThrowController thrower;
    [SerializeField] Image fill;                       // Image Type = Filled
    [SerializeField] Color lowColor = new Color(1f, 0.9f, 0.3f);
    [SerializeField] Color highColor = new Color(1f, 0.25f, 0.2f);

    CanvasGroup _group;

    void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        _group.alpha = 0f;
    }

    void Update()
    {
        bool show = thrower != null && thrower.IsCharging;
        _group.alpha = show ? 1f : 0f;
        if (!show) return;

        float c = thrower.Charge01;
        fill.fillAmount = c;
        fill.color = Color.Lerp(lowColor, highColor, c);
    }
}
