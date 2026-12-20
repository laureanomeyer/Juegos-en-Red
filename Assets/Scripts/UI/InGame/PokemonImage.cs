using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class PokemonImage : MonoBehaviour
{
    [SerializeField] string remoteKey;
    [SerializeField] int fallbackId = 4;
    [SerializeField] TMP_Text nameLabel;

    Image _image;
    int _request;
    IConfigService _config;

    void Awake()
    {
        _image = GetComponent<Image>();
        _image.preserveAspect = true;
        _image.enabled = false;
    }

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
        int id = RemoteIds.Get(remoteKey, fallbackId);
        if (id <= 0) return;

        _image.enabled = false;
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
        _image.sprite = data.Sprite;
        _image.enabled = true;
        if (nameLabel != null) nameLabel.text = data.DisplayName;
    }
}
