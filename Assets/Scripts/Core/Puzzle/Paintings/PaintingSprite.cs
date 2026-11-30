using Unity.Services.RemoteConfig;
using UnityEngine;

public class PaintingSprite : MonoBehaviour
{
    [SerializeField] string remoteKey;
    [SerializeField] SpriteRenderer target;
    [SerializeField] float worldSize = 0.8f;

    public string PokemonName { get; private set; }

    int _request;

    void OnEnable()
    {
        RemoteConfigService.Instance.FetchCompleted += OnFetchCompleted;
        Refresh();   
    }

    void OnDisable()
    {
        if (RemoteConfigService.Instance != null)
            RemoteConfigService.Instance.FetchCompleted -= OnFetchCompleted;
    }

    void OnFetchCompleted(ConfigResponse _) => Refresh();

    void Refresh()
    {
        if (target == null) return;

        int id = 0;
        var config = RemoteConfigService.Instance.appConfig;
        if (!string.IsNullOrEmpty(remoteKey) && config.HasKey(remoteKey))
            id = config.GetInt(remoteKey);
        else if (TryGetComponent(out PaintingObject painting))
            id = painting.Id;   

        if (id <= 0) return;

        target.enabled = false;
        int request = ++_request;
        PokemonService.Instance.Get(id, data =>
        {
            if (this == null || request != _request) return;
            Apply(data);
        });
    }

    void Apply(PokemonData data)
    {
        if (data == null) return;

        PokemonName = data.DisplayName;
        target.sprite = data.Sprite;

        Transform t = target.transform;
        Vector3 parentScale = t.parent != null ? t.parent.lossyScale : Vector3.one;
        t.localScale = new Vector3(worldSize / parentScale.x, worldSize / parentScale.y, 1f);

        target.enabled = true;
    }
}