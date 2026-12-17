using System.Collections;
using Photon.Pun;
using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    [Tooltip("El prefab Player. Tiene que estar dentro de una carpeta Resources.")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float waitForRoomTimeout = 10f;
    [SerializeField] private float reconnectCheckDelay = 1.5f;

    [Header("Capas")]
    [SerializeField] private string firstPlayerLayer = "player1";
    [SerializeField] private string secondPlayerLayer = "player2";

    private bool isSpawning;

    private void OnEnable()
    {
        if (PhotonManager.Instance != null)
            PhotonManager.Instance.OnReconnected += HandleReconnected;
    }

    private void OnDisable()
    {
        if (PhotonManager.Instance != null)
            PhotonManager.Instance.OnReconnected -= HandleReconnected;
    }

    private IEnumerator Start()
    {
        float remaining = waitForRoomTimeout;
        while (!PhotonNetwork.InRoom && remaining > 0f)
        {
            remaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning("[Spawner] No se entró a una sala a tiempo. Arrancá desde la escena Menu.");
            yield break;
        }

        if (playerPrefab == null || Resources.Load<GameObject>(playerPrefab.name) == null)
        {
            Debug.LogError("[Spawner] El prefab Player no está asignado o no está dentro de una carpeta Resources.");
            yield break;
        }

        yield return SpawnOrRecoverLocalPlayer(false);
    }

    private void HandleReconnected() => StartCoroutine(SpawnOrRecoverLocalPlayer(true));

    private IEnumerator SpawnOrRecoverLocalPlayer(bool fromReconnect)
    {
        if (isSpawning) yield break;
        isSpawning = true;

        // Al reconectar se usa primero la pose local (exacta al momento del corte).
        // Si no hay (por ejemplo, se cerró el juego y se volvió desde el menú), se usa la que
        // quedó en las Custom Properties del jugador, como antes.
        Vector3 savedPos = Vector3.zero;
        Quaternion savedRot = Quaternion.identity;

        bool wasHere = fromReconnect
            && PlayerPositionSync.TryTakeLocalPose(out savedPos, out savedRot);

        if (!wasHere)
            wasHere = PlayerPositionSync.TryGetSavedPose(PhotonNetwork.LocalPlayer, out savedPos, out savedRot);

        PlayerPositionSync existing = FindLocalPlayer();

        float waited = 0f;
        while (wasHere && existing == null && waited < reconnectCheckDelay)
        {
            yield return null;
            waited += Time.unscaledDeltaTime;
            existing = FindLocalPlayer();
        }

        if (existing != null)
        {
            if (wasHere) Teleport(existing.transform, savedPos, savedRot);
            Debug.Log("[Spawner] Ya tengo jugador, no instancio otro.");
        }
        else if (wasHere)
        {
            Debug.Log($"[Spawner] Reconexión: instanciando en la posición guardada {savedPos}");
            PhotonNetwork.Instantiate(playerPrefab.name, savedPos, savedRot, 0, new object[] { GetLayerName() });
        }
        else
        {
            SpawnLocalPlayer();
        }

        isSpawning = false;
    }

    private static PlayerPositionSync FindLocalPlayer()
    {
        foreach (var player in FindObjectsOfType<PlayerPositionSync>())
            if (player.photonView.IsMine) return player;
        return null;
    }

    private static void Teleport(Transform target, Vector3 position, Quaternion rotation)
    {
        var cc = target.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        target.SetPositionAndRotation(position, rotation);

        if (cc != null) cc.enabled = true;
    }

    public const string SLOT_KEY = "slot";

    private static int GetSlot()
    {
        var me = PhotonNetwork.LocalPlayer;
        if (me.CustomProperties.TryGetValue(SLOT_KEY, out object saved)) return (int)saved;

        bool slot0Taken = false;
        foreach (var other in PhotonNetwork.PlayerListOthers)
            if (other.CustomProperties.TryGetValue(SLOT_KEY, out object s) && (int)s == 0)
                slot0Taken = true;

        int slot = slot0Taken ? 1 : 0;
        me.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { SLOT_KEY, slot } });
        return slot;
    }

    private string GetLayerName() => GetSlot() == 0 ? firstPlayerLayer : secondPlayerLayer;

    private void SpawnLocalPlayer()
    {
        Vector3 position = Vector3.zero;
        Quaternion rotation = Quaternion.identity;

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            Transform point = spawnPoints[GetSlot() % spawnPoints.Length];
            position = point.position;
            rotation = point.rotation;
        }

        string layerName = GetLayerName();
        PhotonNetwork.Instantiate(playerPrefab.name, position, rotation, 0, new object[] { layerName });
    }
}