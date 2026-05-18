using System.Collections.Generic;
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
    private Vector2Int hoveredCell;
    private bool hasHoveredCell;
    private int selectedTrapGroupIndex = -1;
    private int selectedTrapElementIndex = -1;
    private GameObject selectedWallPrefab;
    private bool rotateWoodBrushY90;
    private readonly List<bool> trapGroupFoldouts = new List<bool>();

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
        TryAssignLevelDataFromScene();
        SyncTrapEditorState();
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        Selection.selectionChanged -= OnSelectionChanged;
    }

    private void OnSelectionChanged()
    {
        TryAssignChunkFromSelection();
        TryAssignLevelDataFromScene();
        SyncTrapEditorState();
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
            DrawChunkSettings();

            EditorGUILayout.Space(12f);
            DrawRotatingTrapEditor();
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
        DrawRotatingTrapPreview();
        DrawSelectedTrapHandles();

        hasHoveredCell = TryGetHoveredCell(Event.current.mousePosition, out hoveredCell);

        if (!editMode)
            return;

        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

        Event currentEvent = Event.current;
        if (!hasHoveredCell)
            return;

        DrawHoverCell(hoveredCell);

        if (GUIUtility.hotControl != 0)
            return;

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

    private void DrawChunkSettings()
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
        if (activeBrush == ChunkBrush.Wood)
            rotateWoodBrushY90 = EditorGUILayout.Toggle("Rotate Wood 90 Y", rotateWoodBrushY90);

        if (activeBrush == ChunkBrush.Wall)
        {
            selectedWallPrefab = (GameObject)EditorGUILayout.ObjectField("Wall Prefab", selectedWallPrefab, typeof(GameObject), false);
            if (selectedWallPrefab == null)
                EditorGUILayout.HelpBox("Assign a prefab before painting wall cells.", MessageType.Warning);
        }

        editMode = EditorGUILayout.Toggle("Edit Mode", editMode);
        showLegend = EditorGUILayout.Toggle("Show Legend", showLegend);

        EditorGUILayout.Space(8f);
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Clear All"))
        {
            if (EditorUtility.DisplayDialog("Clear Chunk", "Remove all tiles, objects and traps from this chunk?", "Clear", "Cancel"))
            {
                Undo.RecordObject(activeChunk, "Clear Chunk");
                activeChunk.ClearAll();
                SyncTrapEditorState();
                MarkChunkDirty();
            }
        }

        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("Preview"))
            ExportToLevelData();
    }

    private void DrawRotatingTrapEditor()
    {
        if (activeChunk == null)
            return;

        SyncTrapEditorState();

        EditorGUILayout.LabelField("Trap Groups", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Each group is a parent pivot with child elements. Then add ordered actions. Action type can be Rotate or Move. Rotate uses signed delta angle. Move sends the whole parent group to a target position. Pause can be made with Rotate 0 or Move to the current position.",
            MessageType.Info);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Add Trap At Hovered Cell"))
            AddTrapGroup(hasHoveredCell ? new Vector3(hoveredCell.x, 0f, hoveredCell.y) : Vector3.zero);

        if (GUILayout.Button("Add Trap At Origin"))
            AddTrapGroup(Vector3.zero);

        EditorGUILayout.EndHorizontal();

        if (activeChunk.RotatingTrapGroups.Count == 0)
        {
            EditorGUILayout.LabelField("No rotating trap groups in this chunk.");
            return;
        }

        int groupToRemove = -1;

        for (int i = 0; i < activeChunk.RotatingTrapGroups.Count; i++)
        {
            RotatingTrapGroupChunkData trapGroup = activeChunk.RotatingTrapGroups[i];
            if (trapGroup == null)
                continue;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();

            trapGroupFoldouts[i] = EditorGUILayout.Foldout(
                trapGroupFoldouts[i],
                string.IsNullOrWhiteSpace(trapGroup.name) ? $"Trap Group {i + 1}" : trapGroup.name,
                true);

            if (GUILayout.Button("Duplicate", GUILayout.Width(75f)))
            {
                DuplicateTrapGroup(i);
                GUIUtility.ExitGUI();
            }

            if (GUILayout.Button("Pivot Handle", GUILayout.Width(95f)))
            {
                selectedTrapGroupIndex = i;
                selectedTrapElementIndex = -1;
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("Delete", GUILayout.Width(65f)))
                groupToRemove = i;

            EditorGUILayout.EndHorizontal();

            if (trapGroupFoldouts[i])
                DrawTrapGroupFields(i, trapGroup);

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4f);
        }

        if (groupToRemove >= 0)
            RemoveTrapGroup(groupToRemove);
    }

    private void DrawTrapGroupFields(int groupIndex, RotatingTrapGroupChunkData trapGroup)
    {
        EditorGUI.BeginChangeCheck();
        string name = EditorGUILayout.TextField("Name", trapGroup.name);
        GameObject prefab = (GameObject)EditorGUILayout.ObjectField("Group Prefab", trapGroup.prefab, typeof(GameObject), false);
        Vector3 pivotPosition = EditorGUILayout.Vector3Field("Pivot Position", trapGroup.pivotPosition);
        float startAngle = EditorGUILayout.FloatField("Start Y Angle", trapGroup.startAngle);
        bool loop = EditorGUILayout.Toggle("Loop", trapGroup.loop);

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(activeChunk, "Edit Trap Group");
            trapGroup.name = name;
            trapGroup.prefab = prefab;
            trapGroup.pivotPosition = pivotPosition;
            trapGroup.startAngle = startAngle;
            trapGroup.loop = loop;
            MarkChunkDirty();
        }

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Child Elements", EditorStyles.boldLabel);

        if (GUILayout.Button("Add Child Element"))
            AddTrapElement(groupIndex);

        int elementToRemove = -1;

        for (int i = 0; i < trapGroup.elements.Count; i++)
        {
            RotatingTrapElementData element = trapGroup.elements[i];
            if (element == null)
                continue;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(string.IsNullOrWhiteSpace(element.name) ? $"Element {i + 1}" : element.name, EditorStyles.miniBoldLabel);

            if (GUILayout.Button("Element Handle", GUILayout.Width(105f)))
            {
                selectedTrapGroupIndex = groupIndex;
                selectedTrapElementIndex = i;
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("Delete", GUILayout.Width(65f)))
                elementToRemove = i;

            EditorGUILayout.EndHorizontal();

            EditorGUI.BeginChangeCheck();
            string elementName = EditorGUILayout.TextField("Name", element.name);
            Vector3 localPosition = EditorGUILayout.Vector3Field("Local Position", element.localPosition);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(activeChunk, "Edit Trap Element");
                element.name = elementName;
                element.localPosition = localPosition;
                MarkChunkDirty();
            }

            EditorGUILayout.EndVertical();
        }

        if (elementToRemove >= 0)
            RemoveTrapElement(groupIndex, elementToRemove);

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Add Rotate Action"))
            AddTrapStep(groupIndex, TrapGroupActionType.Rotate);

        if (GUILayout.Button("Add Move Action"))
            AddTrapStep(groupIndex, TrapGroupActionType.Move);

        EditorGUILayout.EndHorizontal();

        int stepToRemove = -1;

        for (int i = 0; i < trapGroup.steps.Count; i++)
        {
            RotatingTrapStepData step = trapGroup.steps[i];
            if (step == null)
                continue;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUI.BeginChangeCheck();
            float duration = EditorGUILayout.FloatField("Duration", step.duration);
            TrapGroupActionType actionType = (TrapGroupActionType)EditorGUILayout.EnumPopup($"Action {i + 1}", step.actionType);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(activeChunk, "Edit Trap Step");
                step.actionType = actionType;
                step.duration = Mathf.Max(0.01f, duration);
                MarkChunkDirty();
            }

            if (step.actionType == TrapGroupActionType.Rotate)
            {
                EditorGUI.BeginChangeCheck();
                float deltaAngle = EditorGUILayout.FloatField("Delta Angle", step.deltaAngle);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(activeChunk, "Edit Rotate Action");
                    step.deltaAngle = deltaAngle;
                    MarkChunkDirty();
                }
            }
            else
            {
                EditorGUI.BeginChangeCheck();
                Vector3 targetPosition = EditorGUILayout.Vector3Field("Target Position", step.targetPosition);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(activeChunk, "Edit Move Action");
                    step.targetPosition = targetPosition;
                    MarkChunkDirty();
                }
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Delete", GUILayout.Width(65f)))
                stepToRemove = i;
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        if (stepToRemove >= 0)
            RemoveTrapStep(groupIndex, stepToRemove);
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
                {
                    DrawFilledCell(cell, GetTileColor(tile));

                    if (tile == TileType.Wood && activeChunk.GetTileRotationY90(cell))
                        DrawSpecialMarker(cell, "90", new Color(1f, 0.95f, 0.35f, 1f));
                }

                if (activeChunk.TryGetObject(cell, out WorldObjectType objectType) && objectType != WorldObjectType.None)
                    DrawObjectMarker(cell, objectType);
            }
        }

        DrawSpecialMarker(activeChunk.EntryCell, "IN", new Color(0.2f, 0.95f, 0.2f, 1f));
        DrawSpecialMarker(activeChunk.ExitCell, "OUT", new Color(1f, 0.3f, 0.3f, 1f));
    }

    private void DrawRotatingTrapPreview()
    {
        if (activeChunk == null)
            return;

        for (int i = 0; i < activeChunk.RotatingTrapGroups.Count; i++)
        {
            RotatingTrapGroupChunkData trapGroup = activeChunk.RotatingTrapGroups[i];
            if (trapGroup == null)
                continue;

            Vector3 pivot = trapGroup.pivotPosition;
            Handles.color = i == selectedTrapGroupIndex ? Color.yellow : new Color(1f, 0.45f, 0.1f, 1f);
            Handles.DrawWireDisc(pivot + Vector3.up * 0.03f, Vector3.up, 0.22f);
            Handles.Label(pivot + Vector3.up * 0.03f, string.IsNullOrWhiteSpace(trapGroup.name) ? $"Trap {i + 1}" : trapGroup.name);

            Quaternion startRotation = Quaternion.Euler(0f, trapGroup.startAngle, 0f);
            for (int j = 0; j < trapGroup.elements.Count; j++)
            {
                RotatingTrapElementData element = trapGroup.elements[j];
                if (element == null)
                    continue;

                Vector3 elementPosition = pivot + startRotation * element.localPosition;
                Handles.color = new Color(1f, 0.2f, 0.2f, 0.9f);
                Handles.DrawDottedLine(pivot + Vector3.up * 0.03f, elementPosition + Vector3.up * 0.03f, 4f);
                Handles.DrawSolidDisc(elementPosition + Vector3.up * 0.03f, Vector3.up, 0.11f);

                if (selectedTrapGroupIndex == i && selectedTrapElementIndex == j)
                    Handles.DrawWireDisc(elementPosition + Vector3.up * 0.05f, Vector3.up, 0.18f);
            }

            Vector3 currentPivot = pivot;
            for (int j = 0; j < trapGroup.steps.Count; j++)
            {
                RotatingTrapStepData step = trapGroup.steps[j];
                if (step == null || step.actionType != TrapGroupActionType.Move)
                    continue;

                Handles.color = new Color(0.35f, 1f, 0.45f, 0.85f);
                Handles.DrawDottedLine(currentPivot + Vector3.up * 0.06f, step.targetPosition + Vector3.up * 0.06f, 5f);
                Handles.DrawWireDisc(step.targetPosition + Vector3.up * 0.06f, Vector3.up, 0.14f);
                Handles.Label(step.targetPosition + Vector3.up * 0.06f, $"M{j + 1}");
                currentPivot = step.targetPosition;
            }
        }
    }

    private void DrawSelectedTrapHandles()
    {
        if (activeChunk == null || selectedTrapGroupIndex < 0 || selectedTrapGroupIndex >= activeChunk.RotatingTrapGroups.Count)
            return;

        RotatingTrapGroupChunkData trapGroup = activeChunk.RotatingTrapGroups[selectedTrapGroupIndex];
        if (trapGroup == null)
            return;

        EditorGUI.BeginChangeCheck();
        Vector3 newPivot = Handles.PositionHandle(trapGroup.pivotPosition, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(activeChunk, "Move Trap Pivot");
            trapGroup.pivotPosition = newPivot;
            MarkChunkDirty();
        }

        if (selectedTrapElementIndex < 0 || selectedTrapElementIndex >= trapGroup.elements.Count)
            return;

        RotatingTrapElementData element = trapGroup.elements[selectedTrapElementIndex];
        if (element == null)
            return;

        Quaternion startRotation = Quaternion.Euler(0f, trapGroup.startAngle, 0f);
        Vector3 worldElementPosition = trapGroup.pivotPosition + startRotation * element.localPosition;

        EditorGUI.BeginChangeCheck();
        Vector3 newWorldElementPosition = Handles.PositionHandle(worldElementPosition, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(activeChunk, "Move Trap Element");
            element.localPosition = Quaternion.Inverse(startRotation) * (newWorldElementPosition - trapGroup.pivotPosition);
            MarkChunkDirty();
        }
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

        if (activeBrush == ChunkBrush.Wall && selectedWallPrefab == null)
            return;

        Undo.RecordObject(activeChunk, $"Paint Chunk Cell {cell.x},{cell.y}");

        if (activeBrush == ChunkBrush.Wall)
        {
            activeChunk.EnsureWalkableTile(cell);
            activeChunk.SetObject(cell, WorldObjectType.Wall, selectedWallPrefab);
        }
        else
        {
            activeChunk.ApplyBrush(cell, activeBrush, rotateWoodBrushY90);
        }

        MarkChunkDirty();
        Repaint();
        SceneView.RepaintAll();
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
            "5. Trap groups are authored as parent pivots with child elements and ordered actions.\n" +
            "6. Preview sends the chunk into the scene LevelData for manual runtime preview, including moving platforms and trap groups.",
            MessageType.Info);

        if (!showLegend)
            return;

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Legend", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Floor: gray, Wood: brown, Ice: cyan, Fragile: dark gray");
        EditorGUILayout.LabelField("Vases: white label V / Cracked vase: VC / Wall: W");
        EditorGUILayout.LabelField("Trap elements: red markers");
        EditorGUILayout.LabelField("Entry: green IN, Exit: red OUT");
    }

    private void TryAssignLevelDataFromScene()
    {
        if (exportTarget != null)
            return;

        LevelData[] levelDataObjects = FindObjectsByType<LevelData>(FindObjectsSortMode.None);
        if (levelDataObjects.Length == 1)
            exportTarget = levelDataObjects[0];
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
        Color color = Color.white;
        string label = "V";

        if (objectType == WorldObjectType.CrackedVase)
        {
            color = new Color(1f, 0.7f, 0.2f, 1f);
            label = "VC";
        }
        else if (objectType == WorldObjectType.Wall)
        {
            color = new Color(0.75f, 0.75f, 0.75f, 1f);
            label = "W";
        }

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
            case TileType.Wood:
                return new Color(0.52f, 0.32f, 0.16f, 0.78f);
            case TileType.Ice:
                return new Color(0.2f, 0.85f, 1f, 0.45f);
            case TileType.Fragile:
                return new Color(0.18f, 0.18f, 0.18f, 0.7f);
            default:
                return new Color(0f, 0f, 0f, 0f);
        }
    }

    private void AddTrapGroup(Vector3 pivotPosition)
    {
        if (activeChunk == null)
            return;

        Undo.RecordObject(activeChunk, "Add Trap Group");
        activeChunk.RotatingTrapGroups.Add(new RotatingTrapGroupChunkData
        {
            name = $"Trap Group {activeChunk.RotatingTrapGroups.Count + 1}",
            pivotPosition = pivotPosition,
            elements = new List<RotatingTrapElementData>
            {
                new RotatingTrapElementData()
            },
            steps = new List<RotatingTrapStepData>
            {
                new RotatingTrapStepData()
            }
        });

        SyncTrapEditorState();
        selectedTrapGroupIndex = activeChunk.RotatingTrapGroups.Count - 1;
        selectedTrapElementIndex = -1;
        trapGroupFoldouts[selectedTrapGroupIndex] = true;
        MarkChunkDirty();
        SceneView.RepaintAll();
    }

    private void RemoveTrapGroup(int groupIndex)
    {
        if (activeChunk == null || groupIndex < 0 || groupIndex >= activeChunk.RotatingTrapGroups.Count)
            return;

        Undo.RecordObject(activeChunk, "Remove Trap Group");
        activeChunk.RotatingTrapGroups.RemoveAt(groupIndex);
        SyncTrapEditorState();
        MarkChunkDirty();
        SceneView.RepaintAll();
    }

    private void AddTrapElement(int groupIndex)
    {
        if (activeChunk == null || groupIndex < 0 || groupIndex >= activeChunk.RotatingTrapGroups.Count)
            return;

        Undo.RecordObject(activeChunk, "Add Trap Element");
        activeChunk.RotatingTrapGroups[groupIndex].elements.Add(new RotatingTrapElementData
        {
            name = $"Element {activeChunk.RotatingTrapGroups[groupIndex].elements.Count + 1}"
        });
        selectedTrapGroupIndex = groupIndex;
        selectedTrapElementIndex = activeChunk.RotatingTrapGroups[groupIndex].elements.Count - 1;
        MarkChunkDirty();
        SceneView.RepaintAll();
    }

    private void DuplicateTrapGroup(int groupIndex)
    {
        if (activeChunk == null || groupIndex < 0 || groupIndex >= activeChunk.RotatingTrapGroups.Count)
            return;

        RotatingTrapGroupChunkData source = activeChunk.RotatingTrapGroups[groupIndex];
        if (source == null)
            return;

        Undo.RecordObject(activeChunk, "Duplicate Trap Group");

        RotatingTrapGroupChunkData clone = new RotatingTrapGroupChunkData
        {
            name = $"{source.name} Copy",
            prefab = source.prefab,
            pivotPosition = source.pivotPosition,
            startAngle = source.startAngle,
            loop = source.loop,
            elements = new List<RotatingTrapElementData>(),
            steps = new List<RotatingTrapStepData>()
        };

        for (int i = 0; i < source.elements.Count; i++)
        {
            RotatingTrapElementData element = source.elements[i];
            if (element == null)
                continue;

            clone.elements.Add(new RotatingTrapElementData
            {
                name = element.name,
                localPosition = element.localPosition
            });
        }

        for (int i = 0; i < source.steps.Count; i++)
        {
            RotatingTrapStepData step = source.steps[i];
            if (step == null)
                continue;

            clone.steps.Add(new RotatingTrapStepData
            {
                actionType = step.actionType,
                deltaAngle = step.deltaAngle,
                duration = step.duration,
                targetPosition = step.targetPosition
            });
        }

        activeChunk.RotatingTrapGroups.Add(clone);
        SyncTrapEditorState();
        selectedTrapGroupIndex = activeChunk.RotatingTrapGroups.Count - 1;
        selectedTrapElementIndex = -1;
        trapGroupFoldouts[selectedTrapGroupIndex] = true;
        MarkChunkDirty();
        SceneView.RepaintAll();
    }

    private void RemoveTrapElement(int groupIndex, int elementIndex)
    {
        if (activeChunk == null || groupIndex < 0 || groupIndex >= activeChunk.RotatingTrapGroups.Count)
            return;

        List<RotatingTrapElementData> elements = activeChunk.RotatingTrapGroups[groupIndex].elements;
        if (elementIndex < 0 || elementIndex >= elements.Count)
            return;

        Undo.RecordObject(activeChunk, "Remove Trap Element");
        elements.RemoveAt(elementIndex);

        if (selectedTrapGroupIndex == groupIndex && selectedTrapElementIndex == elementIndex)
            selectedTrapElementIndex = -1;

        MarkChunkDirty();
        SceneView.RepaintAll();
    }

    private void AddTrapStep(int groupIndex, TrapGroupActionType actionType)
    {
        if (activeChunk == null || groupIndex < 0 || groupIndex >= activeChunk.RotatingTrapGroups.Count)
            return;

        Undo.RecordObject(activeChunk, "Add Trap Step");
        activeChunk.RotatingTrapGroups[groupIndex].steps.Add(new RotatingTrapStepData
        {
            actionType = actionType,
            targetPosition = activeChunk.RotatingTrapGroups[groupIndex].pivotPosition
        });
        MarkChunkDirty();
    }

    private void RemoveTrapStep(int groupIndex, int stepIndex)
    {
        if (activeChunk == null || groupIndex < 0 || groupIndex >= activeChunk.RotatingTrapGroups.Count)
            return;

        List<RotatingTrapStepData> steps = activeChunk.RotatingTrapGroups[groupIndex].steps;
        if (stepIndex < 0 || stepIndex >= steps.Count || steps.Count == 1)
            return;

        Undo.RecordObject(activeChunk, "Remove Trap Step");
        steps.RemoveAt(stepIndex);
        MarkChunkDirty();
    }

    private void TryAssignChunkFromSelection()
    {
        if (Selection.activeObject is ChunkData chunk)
            activeChunk = chunk;
    }

    private void SyncTrapEditorState()
    {
        int groupCount = activeChunk != null ? activeChunk.RotatingTrapGroups.Count : 0;

        while (trapGroupFoldouts.Count < groupCount)
            trapGroupFoldouts.Add(true);

        while (trapGroupFoldouts.Count > groupCount)
            trapGroupFoldouts.RemoveAt(trapGroupFoldouts.Count - 1);

        if (groupCount == 0)
        {
            selectedTrapGroupIndex = -1;
            selectedTrapElementIndex = -1;
            return;
        }

        selectedTrapGroupIndex = Mathf.Clamp(selectedTrapGroupIndex, -1, groupCount - 1);

        if (selectedTrapGroupIndex < 0)
        {
            selectedTrapElementIndex = -1;
            return;
        }

        List<RotatingTrapElementData> elements = activeChunk.RotatingTrapGroups[selectedTrapGroupIndex].elements;
        if (elements == null || elements.Count == 0)
            selectedTrapElementIndex = -1;
        else
            selectedTrapElementIndex = Mathf.Clamp(selectedTrapElementIndex, -1, elements.Count - 1);
    }

    private void MarkChunkDirty()
    {
        EditorUtility.SetDirty(activeChunk);
        AssetDatabase.SaveAssets();
        Repaint();
    }
}
