using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Dropdown))]
public class LanguageDropdown : MonoBehaviour
{
    TMP_Dropdown _dropdown;
    ILocalizationService _localization;

    void Awake()
    {
        _dropdown = GetComponent<TMP_Dropdown>();
    }

    IEnumerator Start()
    {
        _localization = ServiceLocator.Get<ILocalizationService>();
        if (_localization == null) yield break;

        yield return _localization.WaitUntilReady();

        PopulateDropdown();
        _dropdown.onValueChanged.AddListener(OnDropdownChanged);
        _localization.OnLanguageChanged += OnLanguageChangedExternally;
    }

    void OnDestroy()
    {
        if (_dropdown != null)
            _dropdown.onValueChanged.RemoveListener(OnDropdownChanged);
        if (_localization != null)
            _localization.OnLanguageChanged -= OnLanguageChangedExternally;
    }

    void PopulateDropdown()
    {
        _dropdown.ClearOptions();
        _dropdown.AddOptions(new System.Collections.Generic.List<string>(_localization.Languages));
        _dropdown.SetValueWithoutNotify(_localization.CurrentLanguage);
    }

    void OnDropdownChanged(int index) => _localization.SetLanguage(index);

    void OnLanguageChangedExternally() => _dropdown.SetValueWithoutNotify(_localization.CurrentLanguage);
}
