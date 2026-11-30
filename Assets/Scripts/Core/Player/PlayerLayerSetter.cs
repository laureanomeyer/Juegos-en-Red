using Photon.Pun;
using UnityEngine;

public class PlayerLayerSetter : MonoBehaviourPun, IPunInstantiateMagicCallback
{
    public void OnPhotonInstantiate(PhotonMessageInfo info)
    {
        object[] data = photonView.InstantiationData;
        if (data == null || data.Length == 0) return;

        string layerName = (string)data[0];
        int layer = LayerMask.NameToLayer(layerName);

        if (layer < 0)
        {
            Debug.LogError($"[PlayerLayer] La capa '{layerName}' no existe en Tags and Layers.");
            return;
        }

        SetLayerRecursive(transform, layer);
    }

    static void SetLayerRecursive(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        foreach (Transform child in t) SetLayerRecursive(child, layer);
    }
}