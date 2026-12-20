using System;

public interface IConfigService
{
    event Action OnConfigUpdated;

    bool HasKey(string key);
    int GetInt(string key, int fallback);
    float GetFloat(string key, float fallback);
}
