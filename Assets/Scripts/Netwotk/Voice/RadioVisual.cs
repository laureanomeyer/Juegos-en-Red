using Photon.Pun;
using UnityEngine;

public class RadioVisual : MonoBehaviour
{
    [SerializeField] private RadioPushToTalk radio;
    [Tooltip("Modelo de radio hijo de la cámara. Solo lo ve el dueño")]
    [SerializeField] private GameObject firstPersonRadio;
    [Tooltip("Modelo de radio hijo de la mano del personaje. Lo ve el otro jugador")]
    [SerializeField] private GameObject worldRadio;

    private bool isMine;
    private bool shown;

    void Awake()
    {
        var view = GetComponent<PhotonView>();
        isMine = view == null || view.IsMine;
        Show(false);
    }

    void Update()
    {
        bool show = radio.IsUsingRadio;
        if (show == shown) return;
        Show(show);
    }

    private void Show(bool show)
    {
        shown = show;
        if (firstPersonRadio != null) firstPersonRadio.SetActive(show && isMine);
        if (worldRadio != null) worldRadio.SetActive(show && !isMine);
    }
}
