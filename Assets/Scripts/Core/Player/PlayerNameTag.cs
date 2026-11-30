using TMPro;
using UnityEngine;


public class PlayerNameTag : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] bool faceCamera = true;

    void Awake()
    {
        if (label != null) label.richText = false;
    }

    public void SetName(string value)
    {
        if (label != null) label.text = value;
    }

    public void SetVisible(bool visible) => gameObject.SetActive(visible);

    void LateUpdate()
    {
        if (!faceCamera) return;

        var cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
    }
}
