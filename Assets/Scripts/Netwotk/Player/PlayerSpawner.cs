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
        // El segundo jugador puede llegar a esta escena un instante antes de que Photon
        // lo marque como "dentro de la sala": esperamos en lugar de rendirnos.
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

        yield return SpawnOrRecoverLocalPlayer();
    }

    // Reconexión sin salir de la escena (ReconnectAndRejoin).
    private void HandleReconnected() => StartCoroutine(SpawnOrRecoverLocalPlayer());

    // Si ya estuve en esta sala (hay posición guardada), Photon me devuelve mi jugador viejo
    // unos frames después de entrar: lo espero y, apenas aparece, lo muevo a donde estaba.
    // Si no aparece, creo uno nuevo en esa posición. Si es la primera vez, spawn normal.
    private IEnumerator SpawnOrRecoverLocalPlayer()
    {
        if (isSpawning) yield break;
        isSpawning = true;

        bool wasHere = PlayerPositionSync.TryGetSavedPose(PhotonNetwork.LocalPlayer, out Vector3 savedPos, out Quaternion savedRot);
        PlayerPositionSync existing = FindLocalPlayer();

        // Rejoin: Photon devuelve mi jugador unos frames después de entrar.
        // Lo busco cada frame (como máximo reconnectCheckDelay) para moverlo apenas aparece.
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
            PhotonNetwork.Instantiate(playerPrefab.name, savedPos, savedRot);
        }
        else
        {
            SpawnLocalPlayer();
        }

        isSpawning = false;
    }

    // Busca el jugador que me pertenece (el mío, no el del compañero).
    private static PlayerPositionSync FindLocalPlayer()
    {
        foreach (var player in FindObjectsOfType<PlayerPositionSync>())
            if (player.photonView.IsMine) return player;
        return null;
    }

    // Con CharacterController hay que apagarlo para poder mover el transform a mano.
    private static void Teleport(Transform target, Vector3 position, Quaternion rotation)
    {
        var cc = target.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        target.SetPositionAndRotation(position, rotation);

        if (cc != null) cc.enabled = true;
    }

    private void SpawnLocalPlayer()
    {
        Vector3 position = Vector3.zero;
        Quaternion rotation = Quaternion.identity;

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            // Cada jugador usa el punto según su orden en la sala (el primero en entrar, el punto 0).
            int index = System.Array.IndexOf(PhotonNetwork.PlayerList, PhotonNetwork.LocalPlayer);
            Transform point = spawnPoints[Mathf.Max(index, 0) % spawnPoints.Length];
            position = point.position;
            rotation = point.rotation;
        }

        Debug.Log($"[Spawner] Instanciando '{playerPrefab.name}' (Actor {PhotonNetwork.LocalPlayer.ActorNumber}) en {position}");
        PhotonNetwork.Instantiate(playerPrefab.name, position, rotation);
    }
}
