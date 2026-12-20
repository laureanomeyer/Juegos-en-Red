using UnityEngine;

public class PaintingSprite : MonoBehaviour
{
    [SerializeField] string remoteKey;
    [SerializeField] SpriteRenderer target;
    [SerializeField] float worldSize = 0.8f;

    public string PokemonName { get; private set; }

    int _request;
    IConfigService _config;

    void OnEnable()
    {
        _config = ServiceLocator.Get<IConfigService>();
        if (_config != null) _config.OnConfigUpdated += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (_config != null) _config.OnConfigUpdated -= Refresh;
    }

    void Refresh()
    {
        if (target == null) return;

        int id = 0;
        if (_config != null && _config.HasKey(remoteKey))
            id = _config.GetInt(remoteKey, 0);
        else if (TryGetComponent(out PaintingObject painting))
            id = painting.Id;

        if (id <= 0) return;

        target.enabled = false;
        int request = ++_request;
        ServiceLocator.Get<IPokemonService>().Get(id, data =>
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
