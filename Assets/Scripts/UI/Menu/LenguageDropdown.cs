using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

[RequireComponent(typeof(TMP_Dropdown))]
public class LanguageDropdown : MonoBehaviour
{
    TMP_Dropdown _dropdown;
    bool _isChanging;

    void Awake()
    {
        _dropdown = GetComponent<TMP_Dropdown>();
    }

    IEnumerator Start()
    {
        yield return LocalizationSettings.InitializationOperation;

        PopulateDropdown();
        _dropdown.onValueChanged.AddListener(OnDropdownChanged);
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChangedExternally;
    }

    void OnDestroy()
    {
        if (_dropdown != null)
            _dropdown.onValueChanged.RemoveListener(OnDropdownChanged);
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChangedExternally;
    }

    void PopulateDropdown()
    {
        var locales = LocalizationSettings.AvailableLocales.Locales;
        var options = new List<string>();
        int currentIndex = 0;

        for (int i = 0; i < locales.Count; i++)
        {
            string label = locales[i].Identifier.CultureInfo != null
                ? locales[i].Identifier.CultureInfo.NativeName
                : locales[i].LocaleName;

            if (!string.IsNullOrEmpty(label))
                label = char.ToUpper(label[0]) + label.Substring(1);

            options.Add(label);

            if (locales[i] == LocalizationSettings.SelectedLocale)
                currentIndex = i;
        }

        _dropdown.ClearOptions();
        _dropdown.AddOptions(options);
        _dropdown.SetValueWithoutNotify(currentIndex);
    }

    void OnDropdownChanged(int index)
    {
        if (_isChanging) return;
        StartCoroutine(SetLocaleRoutine(index));
    }

    IEnumerator SetLocaleRoutine(int index)
    {
        _isChanging = true;
        yield return LocalizationSettings.InitializationOperation;

        var locales = LocalizationSettings.AvailableLocales.Locales;
        if (index >= 0 && index < locales.Count)
            LocalizationSettings.SelectedLocale = locales[index];

        _isChanging = false;
    }

    void OnLocaleChangedExternally(Locale newLocale)
    {
        var locales = LocalizationSettings.AvailableLocales.Locales;
        int index = locales.IndexOf(newLocale);
        if (index >= 0)
            _dropdown.SetValueWithoutNotify(index);
    }
}
