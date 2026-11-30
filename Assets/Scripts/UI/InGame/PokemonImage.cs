using TMPro;
using Unity.Services.RemoteConfig;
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

    void Awake()
    {
        _image = GetComponent<Image>();
        _image.preserveAspect = true;
        _image.enabled = false;
    }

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
        int id = RemoteIds.Get(remoteKey, fallbackId);
        if (id <= 0) return;

        _image.enabled = false;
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
        _image.sprite = data.Sprite;
        _image.enabled = true;
        if (nameLabel != null) nameLabel.text = data.DisplayName;
    }
}