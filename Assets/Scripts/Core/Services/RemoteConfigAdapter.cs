using System;
using Unity.Services.RemoteConfig;

public class RemoteConfigAdapter : IConfigService
{
    public event Action OnConfigUpdated;

    public RemoteConfigAdapter()
    {
        RemoteConfigService.Instance.FetchCompleted += HandleFetchCompleted;
    }

    private void HandleFetchCompleted(ConfigResponse _) => OnConfigUpdated?.Invoke();

    private static RuntimeConfig Config => RemoteConfigService.Instance != null ? RemoteConfigService.Instance.appConfig : null;

    public bool HasKey(string key) => !string.IsNullOrEmpty(key) && Config != null && Config.HasKey(key);

    public int GetInt(string key, int fallback) => HasKey(key) ? Config.GetInt(key, fallback) : fallback;

    public float GetFloat(string key, float fallback) => HasKey(key) ? Config.GetFloat(key, fallback) : fallback;
}
