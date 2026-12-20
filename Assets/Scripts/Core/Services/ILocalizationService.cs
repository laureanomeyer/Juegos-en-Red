using System;
using System.Collections;
using System.Collections.Generic;

public interface ILocalizationService
{
    event Action OnLanguageChanged;

    IEnumerator WaitUntilReady();

    string Get(string key, string fallback = "");

    string Get(string table, string key, string fallback);

    IReadOnlyList<string> Languages { get; }

    int CurrentLanguage { get; }

    void SetLanguage(int index);
}
