using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using Photon.Pun;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
#endif

// TOOLS (solo editor). Construye un laberinto en la escena a partir de un dibujo de texto:
// paredes, piso, trampas, respawn, meta, puerta, y el mapa (cámara + RenderTexture + quad).
//
// Uso: poné este componente en un empty, cargá un preset y hacé
// click derecho en el título del componente → "Generar laberinto". Se puede regenerar cuantas veces quieras:
// borra lo generado antes (el hijo "_Generado") y lo vuelve a crear.
//
// Leyenda (cada carácter = una casilla):
//   #  pared        .  piso libre (un "." en el borde es una abertura)
//   S  inicio: ahí vuelve el jugador al pisar una trampa
//   G  meta (MazeGoal)
//   T  trampa invisible
//   D  puerta (SlidingDoor), ej: la entrada del segundo laberinto
// La primera fila del texto queda del lado +Z del objeto.
public class MazeBuilder : MonoBehaviour
{
    // Lo recorre B primero. Entrada abajo a la izquierda, salida arriba a la derecha.
    public const string PresetB =
        "###########.#\n" +
        "#T#T.......G#\n" +
        "#.###.#.#####\n" +
        "#...#.#.T...#\n" +
        "###.#.#####.#\n" +
        "#.#.#.#...#.#\n" +
        "#.#.###.#.#.#\n" +
        "#.#.....#...#\n" +
        "#.#########T#\n" +
        "#.....#.....#\n" +
        "#.#####.#####\n" +
        "#S...T......#\n" +
        "#.###########";

    // Lo recorre A después. Entrada con puerta abajo a la derecha, salida arriba a la izquierda.
    public const string PresetA =
        "#.###########\n" +
        "#G#.........#\n" +
        "#.#.#.#####.#\n" +
        "#.#.#.#..T#.#\n" +
        "#.#.#.#.###.#\n" +
        "#.#T#.#.....#\n" +
        "#T###.#######\n" +
        "#...#...#...#\n" +
        "###.###.#.#.#\n" +
        "#.#T..#...#.#\n" +
        "#.###.#####.#\n" +
        "#.....T....S#\n" +
        "###########D#";

    // Versiones chicas (9x9). Mismo recorrido general: B entra abajo-izq y sale arriba-der; A al revés.
    public const string PresetBChico =
        "#######.#\n" +
        "#T#....G#\n" +
        "#.#.###.#\n" +
        "#.#.T.#.#\n" +
        "#.###.###\n" +
        "#...#...#\n" +
        "###.###T#\n" +
        "#S..T...#\n" +
        "#.#######";

    public const string PresetAChico =
        "#.#######\n" +
        "#G....T.#\n" +
        "#######.#\n" +
        "#..T#...#\n" +
        "#.#.#T###\n" +
        "#.#...#T#\n" +
        "#.#####.#\n" +
        "#......S#\n" +
        "#######D#";

    [Tooltip("El dibujo del laberinto. Todas las filas tienen que tener el mismo largo.")]
    [SerializeField, TextArea(13, 30)] string layout = PresetB;
    [Tooltip("Se agrega a los nombres generados: TrampasB, MetaB, RT_MapaB...")]
    [SerializeField] string suffix = "B";

    [Header("Medidas")]
    [SerializeField] float cellSize = 2f;
    [SerializeField] float wallHeight = 3f;
    [Tooltip("Altura del respawn sobre el piso. Si el pivote del Player está en los pies, con 0.1 alcanza.")]
    [SerializeField] float respawnHeight = 1f;

    [Header("Materiales del laberinto (opcionales)")]
    [SerializeField] Material wallMaterial;
    [SerializeField] Material floorMaterial;

    [Header("Modelos (opcionales: si están, reemplazan a los cubos grises)")]
    [Tooltip("PREFAB de un panel de pared (no el mesh suelto). Se pone uno en cada cara de pared que da a un pasillo " +
             "y se ajusta solo al tamaño de la casilla. Las colisiones las siguen haciendo cubos invisibles.")]
    [SerializeField] GameObject wallPrefab;
    [Tooltip("PREFAB de una baldosa de piso. Se pone una por casilla y se ajusta sola.")]
    [SerializeField] GameObject floorPrefab;
    [Tooltip("Tildalo si las paredes se ven al revés (invisibles desde el pasillo o mirando hacia adentro)")]
    [SerializeField] bool flipWallFacing;

    [Header("Puzzle")]
    [SerializeField] MazePuzzle puzzle;
    [Tooltip("0 = el primer laberinto que se recorre (el de B), 1 = el segundo (el de A)")]
    [SerializeField] int goalIndex;
    [Tooltip("Agrega la puerta 'D' a First Stage Doors del puzzle")]
    [SerializeField] bool doorIsFirstStage = true;

    [Header("Mapa")]
    [Tooltip("Dónde se ve el mapa. Si está vacío se crea un quad, que después movés al lado del compañero.")]
    [SerializeField] Renderer mapDisplay;
    [SerializeField] int mapResolution = 1024;
    [Tooltip("Altura de la cámara del mapa. Solo ve el layer MazeMap, así que techos y paredes no la tapan.")]
    [SerializeField] float mapCameraHeight = 40f;

#if UNITY_EDITOR
    const string GeneratedName = "_Generado";
    const string AssetFolder = "Assets/Laberinto_Generado";
    const string MapLayerName = "MazeMap";
    const string UndoName = "Generar laberinto";

    [ContextMenu("Cargar preset B (lo recorre B primero)")]
    void LoadPresetB()
    {
        Undo.RecordObject(this, UndoName);
        layout = PresetB; suffix = "B"; goalIndex = 0;
    }

    [ContextMenu("Cargar preset A (con puerta de entrada)")]
    void LoadPresetA()
    {
        Undo.RecordObject(this, UndoName);
        layout = PresetA; suffix = "A"; goalIndex = 1;
    }

    [ContextMenu("Cargar preset B chico (9x9)")]
    void LoadPresetBChico()
    {
        Undo.RecordObject(this, UndoName);
        layout = PresetBChico; suffix = "B"; goalIndex = 0;
    }

    [ContextMenu("Cargar preset A chico (9x9)")]
    void LoadPresetAChico()
    {
        Undo.RecordObject(this, UndoName);
        layout = PresetAChico; suffix = "A"; goalIndex = 1;
    }

    [ContextMenu("Borrar laberinto generado")]
    void Clear()
    {
        var old = transform.Find(GeneratedName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
    }

    [ContextMenu("Generar laberinto")]
    void Generate()
    {
        int mapLayer = LayerMask.NameToLayer(MapLayerName);
        if (mapLayer < 0)
        {
            Debug.LogError($"[MazeBuilder] Falta el layer '{MapLayerName}'. Crealo en Project Settings → Tags and Layers.", this);
            return;
        }

        string[] rows = Parse(out string error);
        if (rows == null) { Debug.LogError($"[MazeBuilder] {error}", this); return; }

        int h = rows.Length, w = rows[0].Length;
        Vector2Int start = Find(rows, 'S'), goal = Find(rows, 'G');

        List<Vector2Int> path = FindPath(rows, start, goal, "#");
        if (path == null) { Debug.LogError("[MazeBuilder] No hay camino de S a G.", this); return; }
        if (FindPath(rows, start, goal, "#T") != null)
            Debug.LogWarning("[MazeBuilder] Se puede llegar a la meta sin pisar ninguna trampa: el botón no haría falta.", this);
        if (puzzle == null)
            Debug.LogWarning("[MazeBuilder] No hay MazePuzzle asignado: la meta no va a avisar a nadie.", this);

        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        Clear();
        Transform root = NewEmpty(GeneratedName, transform, Vector3.zero);

        Material mMapFloor = GetMaterial("M_MapPiso", new Color(0.85f, 0.82f, 0.72f), false);
        Material mMapWall = GetMaterial("M_MapPared", new Color(0.12f, 0.12f, 0.16f), false);
        Material mMapPath = GetMaterial("M_MapCamino", new Color(1f, 0.78f, 0.1f), false);
        Material mMapTrap = GetMaterial("M_MapTrampa", new Color(0.9f, 0.1f, 0.1f), false);
        Material mMapStart = GetMaterial("M_MapInicio", new Color(0.15f, 0.75f, 0.25f), false);
        Material mMapGoal = GetMaterial("M_MapMeta", new Color(0.2f, 0.45f, 1f), false);

        Vector3 Cell(Vector2Int p) =>
            new Vector3((p.y - (w - 1) * 0.5f) * cellSize, 0f, ((h - 1) * 0.5f - p.x) * cellSize);

        // ── Piso (el cubo siempre hace la colisión; si hay modelo, queda invisible) ──
        GameObject floorGo = NewPrimitive(PrimitiveType.Cube, "Piso", root, new Vector3(0f, -0.1f, 0f),
                                          new Vector3(w * cellSize, 0.2f, h * cellSize), floorMaterial, true);
        if (floorPrefab != null)
        {
            floorGo.GetComponent<Renderer>().enabled = false;
            BuildFloorModels(rows, root, Cell);
        }

        Transform mapRoot = NewEmpty("Mapa (layer MazeMap)", root, Vector3.zero);
        MapQuad("Piso", mapRoot, Vector3.zero, w * cellSize, h * cellSize, 0.01f, mMapFloor, mapLayer);

        // ── Paredes: se juntan las casillas seguidas de cada fila en un solo cubo ──
        Transform walls = NewEmpty("Paredes", root, Vector3.zero);
        for (int r = 0; r < h; r++)
        {
            int c = 0;
            while (c < w)
            {
                if (rows[r][c] != '#') { c++; continue; }
                int s = c;
                while (c < w && rows[r][c] == '#') c++;
                int len = c - s;

                Vector3 center = (Cell(new Vector2Int(r, s)) + Cell(new Vector2Int(r, c - 1))) * 0.5f;
                GameObject wallGo = NewPrimitive(PrimitiveType.Cube, $"Pared_{r}_{s}", walls, center + Vector3.up * (wallHeight * 0.5f),
                                                 new Vector3(len * cellSize, wallHeight, cellSize), wallMaterial, true);
                if (wallPrefab != null) wallGo.GetComponent<Renderer>().enabled = false;   // colisión invisible
                MapQuad($"Pared_{r}_{s}", mapRoot, center, len * cellSize, cellSize, 0.02f, mMapWall, mapLayer);
            }
        }

        if (wallPrefab != null) BuildWallModels(rows, root, Cell);

        // ── Camino a la salida (solo en el mapa) ──
        float line = cellSize * 0.22f;
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = Cell(path[i]), b = Cell(path[i + 1]);
            bool horizontal = path[i].x == path[i + 1].x;
            MapQuad($"Camino_{i}", mapRoot, (a + b) * 0.5f,
                    horizontal ? cellSize + line : line, horizontal ? line : cellSize + line, 0.03f, mMapPath, mapLayer);
        }
        MapQuad("Inicio", mapRoot, Cell(start), cellSize * 0.6f, cellSize * 0.6f, 0.04f, mMapStart, mapLayer);
        MapQuad("Meta", mapRoot, Cell(goal), cellSize * 0.6f, cellSize * 0.6f, 0.04f, mMapGoal, mapLayer);

        // ── Respawn, mirando hacia el primer paso del camino ──
        Transform respawn = NewEmpty("Respawn" + suffix, root, Cell(start) + Vector3.up * respawnHeight);
        if (path.Count > 1) respawn.localRotation = Quaternion.LookRotation(Cell(path[1]) - Cell(start));

        // ── Trampas ──
        GameObject groupGo = NewEmpty("Trampas" + suffix, root, Vector3.zero).gameObject;
        var group = Undo.AddComponent<MazeTrapGroup>(groupGo);
        var view = Undo.AddComponent<PhotonView>(groupGo);
        view.OwnershipTransfer = OwnershipOption.Fixed;
        view.Synchronization = ViewSynchronization.Off;
        Undo.AddComponent<PhotonMazeTrapSync>(groupGo);
        SetProperty(group, "respawnPoint", p => p.objectReferenceValue = respawn);

        int traps = 0;
        for (int r = 0; r < h; r++)
            for (int c = 0; c < w; c++)
            {
                if (rows[r][c] != 'T') continue;

                Transform t = NewEmpty($"Trampa_{++traps:00}", groupGo.transform, Cell(new Vector2Int(r, c)));
                var box = Undo.AddComponent<BoxCollider>(t.gameObject);
                box.isTrigger = true;
                box.size = new Vector3(cellSize * 0.8f, 2f, cellSize * 0.8f);   // más chica que la casilla: rozar el borde no cuenta
                box.center = new Vector3(0f, 1f, 0f);
                Undo.AddComponent<MazeTrap>(t.gameObject);

                MapQuad("Visual", t, Vector3.zero, cellSize * 0.7f, cellSize * 0.7f, 0.05f, mMapTrap, mapLayer);
            }

        // ── Meta ──
        Transform goalT = NewEmpty("Meta" + suffix, root, Cell(goal));
        var goalBox = Undo.AddComponent<BoxCollider>(goalT.gameObject);
        goalBox.isTrigger = true;
        goalBox.size = new Vector3(cellSize, wallHeight, cellSize);
        goalBox.center = new Vector3(0f, wallHeight * 0.5f, 0f);
        var mazeGoal = Undo.AddComponent<MazeGoal>(goalT.gameObject);
        SetProperty(mazeGoal, "puzzle", p => p.objectReferenceValue = puzzle);
        SetProperty(mazeGoal, "goalIndex", p => p.intValue = goalIndex);

        // ── Puertas ──
        var doors = new List<GameObject>();
        for (int r = 0; r < h; r++)
            for (int c = 0; c < w; c++)
            {
                if (rows[r][c] != 'D') continue;

                // Si tiene pared a los costados se extiende en X, si no en Z
                bool spansX = (c > 0 && rows[r][c - 1] == '#') || (c < w - 1 && rows[r][c + 1] == '#');
                Vector3 size = spansX ? new Vector3(cellSize, wallHeight, cellSize * 0.3f)
                                      : new Vector3(cellSize * 0.3f, wallHeight, cellSize);

                GameObject door = NewPrimitive(PrimitiveType.Cube, "Puerta" + suffix, root,
                                               Cell(new Vector2Int(r, c)) + Vector3.up * (wallHeight * 0.5f), size, wallMaterial, false);
                var sliding = Undo.AddComponent<SlidingDoor>(door);
                SetProperty(sliding, "openOffset", p => p.vector3Value = new Vector3(0f, wallHeight + 0.1f, 0f));
                doors.Add(door);
            }

        if (doorIsFirstStage && puzzle != null && doors.Count > 0)
        {
            SetProperty(puzzle, "firstStageDoors", arr =>
            {
                for (int i = arr.arraySize - 1; i >= 0; i--)   // limpia las de una generación anterior
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == null) arr.DeleteArrayElementAtIndex(i);

                foreach (var door in doors)
                {
                    int i = arr.arraySize;
                    arr.InsertArrayElementAtIndex(i);
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = door;
                }
            });
        }

        // ── Cámara del mapa + RenderTexture ──
        RenderTexture rt = GetRenderTexture("RT_Mapa" + suffix);

        Transform camT = NewEmpty("MapCam" + suffix, root, Vector3.up * mapCameraHeight);
        camT.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var cam = Undo.AddComponent<Camera>(camT.gameObject);
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Max(w, h) * cellSize * 0.5f + cellSize * 0.25f;
        cam.cullingMask = 1 << mapLayer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.05f, 0.07f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = mapCameraHeight + 5f;
        cam.depth = -10f;
        cam.targetTexture = rt;
        Undo.AddComponent<MazeMapSnapshot>(camT.gameObject);

        // ── Cartel del mapa ──
        Material mMap = GetMaterial("M_Mapa" + suffix, Color.white, true);
        mMap.mainTexture = rt;
        EditorUtility.SetDirty(mMap);

        if (mapDisplay == null)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Undo.RegisterCreatedObjectUndo(quad, UndoName);
            DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = $"Mapa{suffix} (movelo al lado del compañero)";
            quad.transform.SetParent(transform, false);   // fuera de _Generado: regenerar no lo borra
            quad.transform.localPosition = new Vector3(0f, 1.6f, -(h * cellSize * 0.5f + 2f));
            quad.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            SetProperty(this, "mapDisplay", p => p.objectReferenceValue = quad.GetComponent<Renderer>());
        }

        Undo.RecordObject(mapDisplay, UndoName);
        mapDisplay.sharedMaterial = mMap;

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log($"[MazeBuilder] Laberinto {suffix}: {w}x{h} casillas, {traps} trampas, camino de {path.Count} casillas.", this);
    }

    // ───────────── Modelos del pack ─────────────
    // Un panel en cada cara de pared que da a un lugar caminable (o al exterior del laberinto)
    void BuildWallModels(string[] rows, Transform root, System.Func<Vector2Int, Vector3> cell)
    {
        int h = rows.Length, w = rows[0].Length;
        Transform parent = NewEmpty("Paredes (modelo)", root, Vector3.zero);
        Bounds b = MeasureBounds(wallPrefab);

        // El ancho del panel puede venir en X o en Z: se detecta solo
        bool widthAlongZ = b.size.z > b.size.x;
        float width = Mathf.Max(0.001f, widthAlongZ ? b.size.z : b.size.x);
        float thick = widthAlongZ ? b.size.x : b.size.z;
        Quaternion extra = widthAlongZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        Vector3 scale = widthAlongZ
            ? new Vector3(1f, wallHeight / Mathf.Max(0.001f, b.size.y), cellSize / width)
            : new Vector3(cellSize / width, wallHeight / Mathf.Max(0.001f, b.size.y), 1f);

        Vector2Int[] dirs = { new(-1, 0), new(1, 0), new(0, -1), new(0, 1) };
        for (int r = 0; r < h; r++)
            for (int c = 0; c < w; c++)
            {
                if (rows[r][c] != '#') continue;
                var cur = new Vector2Int(r, c);

                foreach (var d in dirs)
                {
                    var n = cur + d;
                    bool inside = n.x >= 0 && n.x < h && n.y >= 0 && n.y < w;
                    if (inside && rows[n.x][n.y] == '#') continue;   // pared con pared: no se ve

                    Vector3 dir = (new Vector3(d.y, 0f, -d.x)).normalized;   // fila-1 = +Z, columna+1 = +X
                    Vector3 face = cell(cur) + dir * (cellSize * 0.5f);
                    Quaternion rot = Quaternion.LookRotation(flipWallFacing ? -dir : dir) * extra;

                    // El panel queda apoyado en la cara, con su grosor hacia adentro de la pared
                    Vector3 center = face - dir * (thick * 0.5f) + Vector3.up * (wallHeight * 0.5f);
                    PlaceModel(wallPrefab, parent, $"Pared_{r}_{c}", center, rot, scale, b);
                }
            }
    }

    // Una baldosa por casilla caminable, con la cara de arriba en Y = 0
    void BuildFloorModels(string[] rows, Transform root, System.Func<Vector2Int, Vector3> cell)
    {
        Transform parent = NewEmpty("Piso (modelo)", root, Vector3.zero);
        Bounds b = MeasureBounds(floorPrefab);
        Vector3 scale = new Vector3(cellSize / Mathf.Max(0.001f, b.size.x), 1f, cellSize / Mathf.Max(0.001f, b.size.z));

        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < rows[0].Length; c++)
            {
                if (rows[r][c] == '#') continue;
                Vector3 center = cell(new Vector2Int(r, c)) + Vector3.down * (b.size.y * 0.5f);
                PlaceModel(floorPrefab, parent, $"Piso_{r}_{c}", center, Quaternion.identity, scale, b);
            }
    }

    // Instancia el modelo para que el CENTRO de sus bounds quede en "center", sin importar dónde tenga el pivote
    static void PlaceModel(GameObject prefab, Transform parent, string name, Vector3 center,
                           Quaternion rot, Vector3 scale, Bounds b)
    {
        var go = Instantiate(prefab, parent);
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        go.name = name;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        go.transform.localPosition = center - rot * Vector3.Scale(b.center, scale);

        // Las colisiones las hacen los cubos invisibles: sacamos las del modelo para no duplicar
        foreach (var col in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(col);
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
    }

    // Tamaño y centro del modelo en su espacio local (sin rotar ni escalar)
    static Bounds MeasureBounds(GameObject prefab)
    {
        var temp = Instantiate(prefab);
        temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        temp.transform.localScale = Vector3.one;

        var renderers = temp.GetComponentsInChildren<Renderer>();
        Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(Vector3.zero, Vector3.one);
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

        DestroyImmediate(temp);
        return b;
    }

    // ───────────── Lectura del dibujo ─────────────
    string[] Parse(out string error)
    {
        error = null;
        var lines = new List<string>();
        foreach (var raw in layout.Split('\n'))
        {
            string l = raw.Trim();
            if (l.Length > 0) lines.Add(l);
        }

        if (lines.Count < 3) { error = "El dibujo tiene que tener al menos 3 filas."; return null; }

        int w = lines[0].Length, starts = 0, goals = 0;
        for (int r = 0; r < lines.Count; r++)
        {
            if (lines[r].Length != w)
            {
                error = $"La fila {r + 1} tiene {lines[r].Length} caracteres y la primera {w}: todas tienen que medir lo mismo.";
                return null;
            }

            foreach (char ch in lines[r])
            {
                if ("#.SGTD".IndexOf(ch) < 0) { error = $"Carácter '{ch}' no válido en la fila {r + 1}. Usá # . S G T D"; return null; }
                if (ch == 'S') starts++;
                if (ch == 'G') goals++;
            }
        }

        if (starts != 1 || goals != 1) { error = $"Tiene que haber exactamente una S y una G (hay {starts} S y {goals} G)."; return null; }
        return lines.ToArray();
    }

    static Vector2Int Find(string[] rows, char ch)
    {
        for (int r = 0; r < rows.Length; r++)
        {
            int c = rows[r].IndexOf(ch);
            if (c >= 0) return new Vector2Int(r, c);
        }
        return new Vector2Int(-1, -1);
    }

    // BFS en la grilla. x = fila, y = columna. "blocked" = caracteres que no se pueden pisar.
    static List<Vector2Int> FindPath(string[] rows, Vector2Int from, Vector2Int to, string blocked)
    {
        int h = rows.Length, w = rows[0].Length;
        var prev = new Dictionary<Vector2Int, Vector2Int> { [from] = from };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(from);
        Vector2Int[] dirs = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };

        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            if (cur == to) break;

            foreach (var d in dirs)
            {
                var n = cur + d;
                if (n.x < 0 || n.x >= h || n.y < 0 || n.y >= w) continue;
                if (prev.ContainsKey(n) || blocked.IndexOf(rows[n.x][n.y]) >= 0) continue;
                prev[n] = cur;
                queue.Enqueue(n);
            }
        }

        if (!prev.ContainsKey(to)) return null;

        var path = new List<Vector2Int>();
        for (var c = to; c != from; c = prev[c]) path.Add(c);
        path.Add(from);
        path.Reverse();
        return path;
    }

    // ───────────── Creación de objetos ─────────────
    static Transform NewEmpty(string name, Transform parent, Vector3 localPos)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    static GameObject NewPrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPos,
                                   Vector3 scale, Material material, bool isStatic)
    {
        var go = GameObject.CreatePrimitive(type);
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.isStatic = isStatic;
        if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    // Quad acostado, mirando hacia arriba, sin collider y sin sombras: solo lo ve la cámara del mapa
    static void MapQuad(string name, Transform parent, Vector3 localPos, float sizeX, float sizeZ,
                        float height, Material material, int layer)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.layer = layer;
        go.isStatic = true;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos + Vector3.up * height;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(sizeX, sizeZ, 1f);

        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    static void SetProperty(Object target, string property, System.Action<SerializedProperty> set)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(property);
        if (p == null) { Debug.LogError($"[MazeBuilder] '{target.GetType().Name}' no tiene el campo '{property}'."); return; }
        set(p);
        so.ApplyModifiedProperties();
    }

    // ───────────── Assets (materiales y RenderTexture) ─────────────
    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(AssetFolder))
            AssetDatabase.CreateFolder("Assets", "Laberinto_Generado");
    }

    static Material GetMaterial(string name, Color color, bool textured)
    {
        EnsureFolder();
        string path = $"{AssetFolder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        // URP si el proyecto lo usa; si no, los Unlit del pipeline Built-in
        Shader shader = GraphicsSettings.currentRenderPipeline != null
            ? Shader.Find("Universal Render Pipeline/Unlit")
            : null;
        if (shader == null) shader = Shader.Find(textured ? "Unlit/Texture" : "Unlit/Color");

        mat = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    RenderTexture GetRenderTexture(string name)
    {
        EnsureFolder();
        string path = $"{AssetFolder}/{name}.renderTexture";
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
        if (rt != null) return rt;

        rt = new RenderTexture(mapResolution, mapResolution, 16) { name = name };
        AssetDatabase.CreateAsset(rt, path);
        return rt;
    }
#endif
}