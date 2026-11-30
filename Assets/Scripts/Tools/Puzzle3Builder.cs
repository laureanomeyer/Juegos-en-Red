using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
#endif

// TOOLS (solo editor). Arma TODO el puzzle 3: ubica y regenera LaberintoA/B, y crea o reubica
// piso, pared divisoria, cabina de B, pasillo de salida de A, mapas, botones y salidas.
// También conecta las referencias (Traps de los botones, Doors del puzzle).
//
// Va en el empty padre "Puzzle3". Todo queda en coordenadas LOCALES de este objeto:
// el origen es el punto medio del frente (por donde llegan los jugadores) y los laberintos van hacia +Z.
// Si los objetos ya existen sueltos en la escena (por nombre), los trae adentro y los reubica.
//
// El tamaño de cada laberinto y dónde están sus aberturas se leen del dibujo (Layout) de su MazeBuilder:
// la abertura de la fila de ABAJO es la entrada (en A, la puerta D) y la de la fila de ARRIBA es la salida.
// B tiene que quedar a la izquierda y A a la derecha (mirando hacia +Z).
public class Puzzle3Builder : MonoBehaviour
{
    [Header("Tamaño de los laberintos")]
    [SerializeField] float cellSize = 2f;
    [SerializeField] float wallHeight = 3f;
    [SerializeField] float respawnHeight = 1f;

    [Header("Espacios")]
    [Tooltip("Separación entre los dos laberintos (la pared divisoria va en el medio)")]
    [SerializeField] float gap = 4f;
    [Tooltip("Espacio delante de los laberintos: antesala de A y entrada de B")]
    [SerializeField] float front = 3.5f;
    [SerializeField] float boothDepth = 5f;
    [SerializeField] float exitCorridorLength = 4f;
    [SerializeField] float wallThickness = 0.3f;

    [Header("Materiales (opcionales)")]
    [SerializeField] Material wallMaterial;
    [SerializeField] Material floorMaterial;

    [Header("Modelos del pack (opcionales)")]
    [Tooltip("PREFAB de un panel de pared recto. Se les pasa a los dos laberintos.")]
    [SerializeField] GameObject wallPrefab;
    [Tooltip("PREFAB de una baldosa de piso")]
    [SerializeField] GameObject floorPrefab;
    [Tooltip("Tildalo si las paredes se ven al revés")]
    [SerializeField] bool flipWallFacing;

#if UNITY_EDITOR
    const string UndoName = "Armar puzzle 3";

    // Lo que se necesita saber del dibujo de un laberinto
    struct MazeInfo
    {
        public int w, h;          // casillas
        public int entranceCol;   // abertura de la fila de abajo
        public int exitCol;       // abertura de la fila de arriba
    }

    [ContextMenu("Armar puzzle 3")]
    void Build()
    {
        if ((transform.lossyScale - Vector3.one).sqrMagnitude > 0.0001f)
        {
            Debug.LogError("[Puzzle3Builder] El objeto (y sus padres) tienen que tener Scale (1, 1, 1).", this);
            return;
        }

        GameObject puzzleGo = Adopt("Puzzle3_Laberinto");
        GameObject mazeAGo = Adopt("LaberintoA");
        GameObject mazeBGo = Adopt("LaberintoB");
        if (puzzleGo == null || mazeAGo == null || mazeBGo == null)
        {
            Debug.LogError("[Puzzle3Builder] Faltan objetos: tienen que existir 'Puzzle3_Laberinto', 'LaberintoA' y 'LaberintoB'.", this);
            return;
        }

        var puzzle = puzzleGo.GetComponent<MazePuzzle>();
        var builderA = mazeAGo.GetComponent<MazeBuilder>();
        var builderB = mazeBGo.GetComponent<MazeBuilder>();
        if (puzzle == null || builderA == null || builderB == null)
        {
            Debug.LogError("[Puzzle3Builder] Puzzle3_Laberinto necesita MazePuzzle, y cada Laberinto un MazeBuilder.", this);
            return;
        }

        if (!ReadLayout(builderA, out MazeInfo a) || !ReadLayout(builderB, out MazeInfo b)) return;

        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        // ── Medidas (todo sale del dibujo y del tamaño de casilla) ──
        float c = cellSize, h = wallHeight, t = wallThickness;
        float bHalfX = b.w * c * 0.5f, bHalfZ = b.h * c * 0.5f;
        float aHalfX = a.w * c * 0.5f, aHalfZ = a.h * c * 0.5f;

        float bCx = -(bHalfX + gap * 0.5f), aCx = aHalfX + gap * 0.5f;   // centros en X
        float bCz = front + bHalfZ, aCz = front + aHalfZ;               // centros en Z
        float bBack = front + 2f * bHalfZ, aBack = front + 2f * aHalfZ; // caras de atrás

        float bEntranceX = bCx + ColX(b.entranceCol, b.w), bExitX = bCx + ColX(b.exitCol, b.w);
        float aDoorX = aCx + ColX(a.entranceCol, a.w), aExitX = aCx + ColX(a.exitCol, a.w);

        float L = exitCorridorLength;
        float depth = Mathf.Max(bBack + boothDepth, aBack + L);
        float mapSize = Mathf.Clamp(h - 0.5f, 1f, 2f * c);

        // ── Laberintos ──
        Place(puzzleGo.transform, Vector3.zero, Vector3.one);
        Place(mazeBGo.transform, new Vector3(bCx, 0f, bCz), Vector3.one);
        Place(mazeAGo.transform, new Vector3(aCx, 0f, aCz), Vector3.one);
        Configure(builderB, puzzle);
        Configure(builderA, puzzle);
        RunGenerate(builderB);
        RunGenerate(builderA);

        // ── Piso y divisoria ──
        float minX = bCx - bHalfX - 2f, maxX = aCx + aHalfX + 2f;
        Box("PisoPuzzle3", new Vector3((minX + maxX) * 0.5f, -0.07f, (depth - 2f) * 0.5f),
            new Vector3(maxX - minX, 0.1f, depth + 2f), floorMaterial);
        Box("ParedDivisoria", new Vector3(0f, h * 0.5f, depth * 0.5f), new Vector3(t, h, depth), wallMaterial);

        // ── Cabina de B (detrás de la salida del laberinto B) ──
        float boothWidth = 3f * c;
        float bz0 = bBack, bz1 = bBack + boothDepth, bMid = (bz0 + bz1) * 0.5f;
        float piece = Mathf.Max(0.1f, (boothDepth - c) * 0.5f);
        float boothRight = bExitX + boothWidth * 0.5f;

        Box("ParedCabinaB_Izq", new Vector3(bExitX - boothWidth * 0.5f, h * 0.5f, bMid), new Vector3(t, h, boothDepth), wallMaterial);
        Box("ParedCabinaB_Fondo", new Vector3(bExitX, h * 0.5f, bz1 + t * 0.5f), new Vector3(boothWidth + t, h, t), wallMaterial);
        Box("ParedCabinaB_Der1", new Vector3(boothRight, h * 0.5f, bz0 + piece * 0.5f), new Vector3(t, h, piece), wallMaterial);
        Box("ParedCabinaB_Der2", new Vector3(boothRight, h * 0.5f, bz1 - piece * 0.5f), new Vector3(t, h, piece), wallMaterial);
        GameObject salidaB = Door("SalidaB", new Vector3(boothRight, h * 0.5f, bMid), new Vector3(t * 0.75f, h, c));

        PlaceMap(builderA, new Vector3(bExitX, 0.2f + mapSize * 0.5f, bz1 - 0.05f), mapSize);
        Button("BotonTrampasA", new Vector3(bExitX + c, 0.55f, bz1 - Mathf.Min(2f, boothDepth * 0.4f)), builderA);

        // ── Antesala de A (frente a PuertaA) ──
        PlaceMap(builderB, new Vector3(aDoorX - c * 0.5f - mapSize * 0.5f - 0.3f, 0.2f + mapSize * 0.5f, front - 0.05f), mapSize);
        Button("BotonTrampasB", new Vector3(aDoorX - c, 0.55f, front - Mathf.Min(1.5f, front * 0.5f)), builderB);

        // ── Pasillo de salida de A ──
        Box("PasilloA_Izq", new Vector3(aExitX - c * 0.5f - t * 0.5f, h * 0.5f, aBack + L * 0.5f), new Vector3(t, h, L), wallMaterial);
        Box("PasilloA_Der", new Vector3(aExitX + c * 0.5f + t * 0.5f, h * 0.5f, aBack + L * 0.5f), new Vector3(t, h, L), wallMaterial);
        GameObject salidaA = Door("SalidaA", new Vector3(aExitX, h * 0.5f, aBack + L - t * 0.5f), new Vector3(c, h, t));

        // ── Salidas finales del puzzle ──
        SetProperty(puzzle, "doors", arr =>
        {
            arr.arraySize = 2;
            arr.GetArrayElementAtIndex(0).objectReferenceValue = salidaA;
            arr.GetArrayElementAtIndex(1).objectReferenceValue = salidaB;
        });

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);

        Debug.Log($"[Puzzle3Builder] Listo: ocupa {maxX - minX:0.#} x {depth + 2f:0.#} m. " +
                  "Conectá los pasillos a estos puntos (mundo):\n" +
                  $"  Entrada de B: {transform.TransformPoint(new Vector3(bEntranceX, 0f, front))}\n" +
                  $"  PuertaA (antesala de A): {transform.TransformPoint(new Vector3(aDoorX, 0f, front))}\n" +
                  $"  Detrás de SalidaA: {transform.TransformPoint(new Vector3(aExitX, 0f, aBack + L))}\n" +
                  $"  Detrás de SalidaB: {transform.TransformPoint(new Vector3(boothRight, 0f, bMid))}", this);
    }

    float ColX(int col, int w) => (col - (w - 1) * 0.5f) * cellSize;

    // ───────────── Lectura del dibujo ─────────────
    bool ReadLayout(MazeBuilder builder, out MazeInfo info)
    {
        info = default;
        string layout = new SerializedObject(builder).FindProperty("layout").stringValue;

        var rows = new List<string>();
        foreach (var raw in layout.Split('\n'))
        {
            string l = raw.Trim();
            if (l.Length > 0) rows.Add(l);
        }

        if (rows.Count < 3)
        {
            Debug.LogError($"[Puzzle3Builder] El Layout de '{builder.name}' está vacío o es muy chico.", builder);
            return false;
        }

        info.w = rows[0].Length;
        info.h = rows.Count;
        info.entranceCol = rows[rows.Count - 1].IndexOfAny(new[] { '.', 'D' });
        info.exitCol = rows[0].IndexOfAny(new[] { '.', 'D' });

        if (info.entranceCol < 0 || info.exitCol < 0)
        {
            Debug.LogError($"[Puzzle3Builder] El Layout de '{builder.name}' necesita una abertura ('.' o 'D') en la fila de abajo y otra en la de arriba.", builder);
            return false;
        }
        return true;
    }

    // ───────────── Laberintos ─────────────
    void Configure(MazeBuilder builder, MazePuzzle puzzle)
    {
        var so = new SerializedObject(builder);
        so.FindProperty("cellSize").floatValue = cellSize;
        so.FindProperty("wallHeight").floatValue = wallHeight;
        so.FindProperty("respawnHeight").floatValue = respawnHeight;
        so.FindProperty("puzzle").objectReferenceValue = puzzle;
        if (wallMaterial != null) so.FindProperty("wallMaterial").objectReferenceValue = wallMaterial;
        if (floorMaterial != null) so.FindProperty("floorMaterial").objectReferenceValue = floorMaterial;
        so.FindProperty("wallPrefab").objectReferenceValue = wallPrefab;
        so.FindProperty("floorPrefab").objectReferenceValue = floorPrefab;
        so.FindProperty("flipWallFacing").boolValue = flipWallFacing;
        so.ApplyModifiedProperties();
    }

    static void RunGenerate(MazeBuilder builder)
    {
        typeof(MazeBuilder)
            .GetMethod("Generate", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(builder, null);
    }

    static string SuffixOf(MazeBuilder builder) => new SerializedObject(builder).FindProperty("suffix").stringValue;

    // ───────────── Mapas y botones ─────────────
    void PlaceMap(MazeBuilder builder, Vector3 localPos, float mapSize)
    {
        var display = new SerializedObject(builder).FindProperty("mapDisplay").objectReferenceValue as Renderer;
        if (display == null)
        {
            Debug.LogError($"[Puzzle3Builder] '{builder.name}' no tiene Map Display.", builder);
            return;
        }

        if (display.transform.parent != transform)
            Undo.SetTransformParent(display.transform, transform, UndoName);

        Place(display.transform, localPos, new Vector3(mapSize, mapSize, 1f));
        Undo.RecordObject(display, UndoName);
        display.shadowCastingMode = ShadowCastingMode.Off;
    }

    void Button(string name, Vector3 localPos, MazeBuilder trapsOf)
    {
        GameObject go = FindOrCreate(name);
        Place(go.transform, localPos, new Vector3(0.6f, 1.1f, 0.6f));

        var col = go.GetComponent<Collider>();
        if (col != null) { Undo.RecordObject(col, UndoName); col.isTrigger = false; }

        var button = go.GetComponent<TrapButton>();
        if (button == null) button = Undo.AddComponent<TrapButton>(go);

        Transform traps = trapsOf.transform.Find("_Generado/Trampas" + SuffixOf(trapsOf));
        var group = traps != null ? traps.GetComponent<MazeTrapGroup>() : null;
        if (group == null) Debug.LogError($"[Puzzle3Builder] No encontré las trampas de '{trapsOf.name}'.", trapsOf);
        SetProperty(button, "traps", p => p.objectReferenceValue = group);
    }

    // ───────────── Paredes y puertas ─────────────
    void Box(string name, Vector3 localPos, Vector3 scale, Material material)
    {
        GameObject go = FindOrCreate(name);
        Place(go.transform, localPos, scale);
        go.isStatic = true;
        SetMaterial(go, material);
    }

    GameObject Door(string name, Vector3 localPos, Vector3 scale)
    {
        GameObject go = FindOrCreate(name);
        Place(go.transform, localPos, scale);
        go.isStatic = false;   // se mueve
        SetMaterial(go, wallMaterial);

        var door = go.GetComponent<SlidingDoor>();
        if (door == null) door = Undo.AddComponent<SlidingDoor>(go);
        SetProperty(door, "openOffset", p => p.vector3Value = new Vector3(0f, wallHeight + 0.1f, 0f));
        return go;
    }

    // ───────────── Util ─────────────
    // Busca un hijo con ese nombre; si no, lo busca suelto en la escena y lo trae adentro; si no, crea un cubo.
    GameObject FindOrCreate(string name)
    {
        GameObject go = Adopt(name);
        if (go != null) return go;

        go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        go.name = name;
        go.transform.SetParent(transform, false);
        return go;
    }

    GameObject Adopt(string name)
    {
        Transform child = transform.Find(name);
        if (child != null) return child.gameObject;

        GameObject found = GameObject.Find(name);
        if (found == null) return null;

        if (found.transform != transform && !found.transform.IsChildOf(transform))
            Undo.SetTransformParent(found.transform, transform, UndoName);
        return found;
    }

    static void Place(Transform t, Vector3 localPos, Vector3 scale)
    {
        Undo.RecordObject(t, UndoName);
        t.localPosition = localPos;
        t.localRotation = Quaternion.identity;
        t.localScale = scale;
    }

    static void SetMaterial(GameObject go, Material material)
    {
        if (material == null) return;
        var r = go.GetComponent<Renderer>();
        if (r == null) return;
        Undo.RecordObject(r, UndoName);
        r.sharedMaterial = material;
    }

    static void SetProperty(Object target, string property, System.Action<SerializedProperty> set)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(property);
        if (p == null) { Debug.LogError($"[Puzzle3Builder] '{target.GetType().Name}' no tiene el campo '{property}'."); return; }
        set(p);
        so.ApplyModifiedProperties();
    }
#endif
}