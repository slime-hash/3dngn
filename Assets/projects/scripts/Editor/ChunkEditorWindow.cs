using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class ChunkEditorWindow : EditorWindow
{
    private const float ScenePlaneY = 0f;

    private ChunkData activeChunk;
    private LevelData exportTarget;
    private ChunkBrush activeBrush = ChunkBrush.Floor;
    private bool editMode;
    private bool showLegend = true;
    private Vector2 scrollPosition;
    private Vector2Int lastPaintedCell = new Vector2Int(int.MinValue, int.MinValue);

    [MenuItem("Tools/Chunk Editor")]
    public static void Open()
    {
        GetWindow<ChunkEditorWindow>("Chunk Editor");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Selection.selectionChanged += OnSelectionChanged;
        TryAssignChunkFromSelection();
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        Selection.selectionChanged -= OnSelectionChanged;
    }

    private void OnSelectionChanged()
    {
        TryAssignChunkFromSelection();
        Repaint();
    }

    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        EditorGUILayout.LabelField("Chunk Asset", EditorStyles.boldLabel);
        activeChunk = (ChunkData)EditorGUILayout.ObjectField("Active Chunk", activeChunk, typeof(ChunkData), false);
        exportTarget = (LevelData)EditorGUILayout.ObjectField("LevelData Target", exportTarget, typeof(LevelData), true);

        using (new EditorGUI.DisabledScope(activeChunk == null))
        {
            EditorGUI.BeginChangeCheck();
            Vector2Int gridSize = EditorGUILayout.Vector2IntField("Grid Size", activeChunk != null ? activeChunk.GridSize : Vector2Int.one);
            Vector2Int entryCell = EditorGUILayout.Vector2IntField("Entry Cell", activeChunk != null ? activeChunk.EntryCell : Vector2Int.zero);
            Vector2Int exitCell = EditorGUILayout.Vector2IntField("Exit Cell", activeChunk != null ? activeChunk.ExitCell : Vector2Int.zero);

            if (EditorGUI.EndChangeCheck() && activeChunk != null)
            {
                Undo.RecordObject(activeChunk, "Edit Chunk Settings");
                activeChunk.GridSize = gridSize;
                activeChunk.EntryCell = entryCell;
                activeChunk.ExitCell = exitCell;
                MarkChunkDirty();
            }

            EditorGUILayout.Space(6f);
            activeBrush = (ChunkBrush)EditorGUILayout.EnumPopup("Brush", activeBrush);
            editMode = EditorGUILayout.Toggle("Edit Mode", editMode);
            showLegend = EditorGUILayout.Toggle("Show Legend", showLegend);

            EditorGUILayout.Space(8f);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Fill Floor"))
                FillChunk(TileType.Floor);

            if (GUILayout.Button("Clear All"))
            {
                if (EditorUtility.DisplayDialog("Clear Chunk", "Remove all tiles and objects from this chunk?", "Clear", "Cancel"))
                {
                    Undo.RecordObject(activeChunk, "Clear Chunk");
                    activeChunk.ClearAll();
                    MarkChunkDirty();
                }
            }

            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Export To LevelData"))
                ExportToLevelData();
        }

        EditorGUILayout.Space(10f);
        DrawHelpBox();
        EditorGUILayout.EndScrollView();
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (activeChunk == null)
            return;

        DrawGrid();
        DrawChunkPreview();

        if (!editMode)
            return;

        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

        Event currentEvent = Event.current;
        if (!TryGetHoveredCell(currentEvent.mousePosition, out Vector2Int hoveredCell))
            return;

        DrawHoverCell(hoveredCell);

        if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && !currentEvent.alt)
        {
            PaintCell(hoveredCell);
            lastPaintedCell = hoveredCell;
            currentEvent.Use();
        }
        else if (currentEvent.type == EventType.MouseDrag && currentEvent.button == 0 && !currentEvent.alt)
        {
            if (hoveredCell != lastPaintedCell)
            {
                PaintCell(hoveredCell);
                lastPaintedCell = hoveredCell;
            }

            currentEvent.Use();
        }
        else if (currentEvent.type == EventType.MouseUp && currentEvent.button == 0)
        {
            lastPaintedCell = new Vector2Int(int.MinValue, int.MinValue);
        }
    }

    private void DrawGrid()
    {
        Handles.color = new Color(1f, 1f, 1f, 0.2f);
        Vector2Int minCell = activeChunk.MinCell;
        Vector2Int maxCell = activeChunk.MaxCell;

        for (float x = minCell.x - 0.5f; x <= maxCell.x + 0.5f; x += 1f)
        {
            Vector3 from = new Vector3(x, ScenePlaneY, minCell.y - 0.5f);
            Vector3 to = new Vector3(x, ScenePlaneY, maxCell.y + 0.5f);
            Handles.DrawLine(from, to);
        }

        for (float y = minCell.y - 0.5f; y <= maxCell.y + 0.5f; y += 1f)
        {
            Vector3 from = new Vector3(minCell.x - 0.5f, ScenePlaneY, y);
            Vector3 to = new Vector3(maxCell.x + 0.5f, ScenePlaneY, y);
            Handles.DrawLine(from, to);
        }
    }

    private void DrawChunkPreview()
    {
        Vector2Int minCell = activeChunk.MinCell;
        Vector2Int maxCell = activeChunk.MaxCell;

        for (int x = minCell.x; x <= maxCell.x; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                TileType tile = activeChunk.GetTile(cell);

                if (tile != TileType.Void)
                    DrawFilledCell(cell, GetTileColor(tile));

                if (activeChunk.TryGetObject(cell, out WorldObjectType objectType) && objectType != WorldObjectType.None)
                    DrawObjectMarker(cell, objectType);
            }
        }

        DrawSpecialMarker(activeChunk.EntryCell, "IN", new Color(0.2f, 0.95f, 0.2f, 1f));
        DrawSpecialMarker(activeChunk.ExitCell, "OUT", new Color(1f, 0.3f, 0.3f, 1f));
    }

    private void DrawHoverCell(Vector2Int cell)
    {
        DrawFilledCell(cell, new Color(1f, 1f, 0f, 0.18f));
        Handles.color = Color.yellow;
        Handles.DrawAAPolyLine(3f, GetCellCorners(cell, 0.03f));
        Handles.Label(GetCellCenter(cell) + Vector3.up * 0.02f, $"({cell.x}, {cell.y})");
    }

    private void PaintCell(Vector2Int cell)
    {
        if (activeChunk == null || !activeChunk.IsWithinBounds(cell))
            return;

        Undo.RecordObject(activeChunk, $"Paint Chunk Cell {cell.x},{cell.y}");
        activeChunk.ApplyBrush(cell, activeBrush);
        MarkChunkDirty();
        Repaint();
        SceneView.RepaintAll();
    }

    private void FillChunk(TileType tileType)
    {
        if (activeChunk == null)
            return;

        Undo.RecordObject(activeChunk, "Fill Chunk");

        Vector2Int minCell = activeChunk.MinCell;
        Vector2Int maxCell = activeChunk.MaxCell;

        for (int x = minCell.x; x <= maxCell.x; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
                activeChunk.SetTile(new Vector2Int(x, y), tileType);
        }

        MarkChunkDirty();
    }

    private void ExportToLevelData()
    {
        if (activeChunk == null || exportTarget == null)
            return;

        Undo.RecordObject(exportTarget, "Export Chunk To LevelData");
        exportTarget.LoadFromChunk(activeChunk);
        EditorUtility.SetDirty(exportTarget);
        if (exportTarget.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(exportTarget.gameObject.scene);

        LevelView[] levelViews = FindObjectsByType<LevelView>(FindObjectsSortMode.None);
        for (int i = 0; i < levelViews.Length; i++)
        {
            if (levelViews[i].Data != exportTarget)
                continue;

            levelViews[i].Rebuild();
            EditorUtility.SetDirty(levelViews[i]);
        }

        AssetDatabase.SaveAssets();
    }

    private void DrawHelpBox()
    {
        EditorGUILayout.HelpBox(
            "1. Create a ChunkData asset via Create/Levels/Chunk Data.\n" +
            "2. Select it or drag it into Active Chunk.\n" +
            "3. Enable Edit Mode and paint in Scene View with left mouse.\n" +
            "4. Chunk coordinates are centered around 0,0.\n" +
            "5. Runtime LevelData now reads ChunkData assets from Assets/projects/level automatically.\n" +
            "6. Export To LevelData is optional and only useful for manual preview.",
            MessageType.Info);

        if (!showLegend)
            return;

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Legend", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Floor: gray, Ice: cyan, Fragile: orange");
        EditorGUILayout.LabelField("Vases: white label V / Cracked vase: VC");
        EditorGUILayout.LabelField("Entry: green IN, Exit: red OUT");
    }

    private bool TryGetHoveredCell(Vector2 guiPosition, out Vector2Int cell)
    {
        Ray ray = HandleUtility.GUIPointToWorldRay(guiPosition);
        Plane plane = new Plane(Vector3.up, new Vector3(0f, ScenePlaneY, 0f));

        if (plane.Raycast(ray, out float enter))
        {
            Vector3 hitPoint = ray.GetPoint(enter);
            cell = new Vector2Int(
                Mathf.FloorToInt(hitPoint.x + 0.5f),
                Mathf.FloorToInt(hitPoint.z + 0.5f));

            if (activeChunk != null && activeChunk.IsWithinBounds(cell))
                return true;
        }

        cell = default;
        return false;
    }

    private void DrawFilledCell(Vector2Int cell, Color color)
    {
        Vector3[] corners = GetCellCorners(cell, 0f);
        Handles.DrawSolidRectangleWithOutline(corners, color, new Color(color.r, color.g, color.b, 0.85f));
    }

    private void DrawObjectMarker(Vector2Int cell, WorldObjectType objectType)
    {
        Color color = objectType == WorldObjectType.CrackedVase ? new Color(1f, 0.7f, 0.2f, 1f) : Color.white;
        string label = objectType == WorldObjectType.CrackedVase ? "VC" : "V";
        DrawSpecialMarker(cell, label, color);
    }

    private void DrawSpecialMarker(Vector2Int cell, string label, Color color)
    {
        Vector3 center = GetCellCenter(cell);
        Handles.color = color;
        Handles.DrawWireDisc(center + Vector3.up * 0.02f, Vector3.up, 0.22f);
        Handles.Label(center + Vector3.up * 0.02f, label);
    }

    private Vector3[] GetCellCorners(Vector2Int cell, float yOffset)
    {
        float y = ScenePlaneY + yOffset;
        return new[]
        {
            new Vector3(cell.x - 0.5f, y, cell.y - 0.5f),
            new Vector3(cell.x + 0.5f, y, cell.y - 0.5f),
            new Vector3(cell.x + 0.5f, y, cell.y + 0.5f),
            new Vector3(cell.x - 0.5f, y, cell.y + 0.5f)
        };
    }

    private Vector3 GetCellCenter(Vector2Int cell)
    {
        return new Vector3(cell.x, ScenePlaneY, cell.y);
    }

    private Color GetTileColor(TileType tileType)
    {
        switch (tileType)
        {
            case TileType.Floor:
                return new Color(0f, 0f, 0f, 0.7f);
            case TileType.Ice:
                return new Color(0.2f, 0.85f, 1f, 0.45f);
            case TileType.Fragile:
                return new Color(0.18f, 0.18f, 0.18f, 0.7f);
            default:
                return new Color(0f, 0f, 0f, 0f);
        }
    }

    private void TryAssignChunkFromSelection()
    {
        if (Selection.activeObject is ChunkData chunk)
            activeChunk = chunk;
    }

    private void MarkChunkDirty()
    {
        EditorUtility.SetDirty(activeChunk);
        AssetDatabase.SaveAssets();
    }
}
