using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class UnityLocalizationService : ILocalizationService
{
    public const string DEFAULT_TABLE = "ScriptsStringsTable";

    private Action languageChanged;
    private bool hooked;

    public event Action OnLanguageChanged
    {
        add
        {
            Hook();
            languageChanged += value;
        }
        remove => languageChanged -= value;
    }

    private void Hook()
    {
        if (hooked) return;
        hooked = true;
        LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
    }

    private void HandleLocaleChanged(Locale _) => languageChanged?.Invoke();

    public IEnumerator WaitUntilReady()
    {
        yield return LocalizationSettings.InitializationOperation;
    }

    public string Get(string key, string fallback = "") => Get(DEFAULT_TABLE, key, fallback);

    public string Get(string table, string key, string fallback)
    {
        try
        {
            string value = LocalizationSettings.StringDatabase.GetLocalizedString(table, key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Localization] No se pudo leer '{table}/{key}': {e.Message}");
            return fallback;
        }
    }

    public IReadOnlyList<string> Languages
    {
        get
        {
            var locales = LocalizationSettings.AvailableLocales.Locales;
            var names = new List<string>(locales.Count);

            foreach (var locale in locales)
            {
                string label = locale.Identifier.CultureInfo != null
                    ? locale.Identifier.CultureInfo.NativeName
                    : locale.LocaleName;

                if (!string.IsNullOrEmpty(label))
                    label = char.ToUpper(label[0]) + label.Substring(1);

                names.Add(label);
            }
            return names;
        }
    }

    public int CurrentLanguage => Mathf.Max(0, LocalizationSettings.AvailableLocales.Locales.IndexOf(LocalizationSettings.SelectedLocale));

    public void SetLanguage(int index)
    {
        var locales = LocalizationSettings.AvailableLocales.Locales;
        if (index >= 0 && index < locales.Count && locales[index] != LocalizationSettings.SelectedLocale)
            LocalizationSettings.SelectedLocale = locales[index];
    }
}
