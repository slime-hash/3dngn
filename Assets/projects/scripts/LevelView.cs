using UnityEngine;
using System.Collections.Generic;

public class LevelView : MonoBehaviour
{
    [SerializeField] private LevelData data;
    [SerializeField] private GameObject floorPrefab;
    [SerializeField] private GameObject woodPrefab;
    [SerializeField] private GameObject icePrefab;
    [SerializeField] private GameObject fragileTilePrefab;
    [SerializeField] private MovingPlatformGroup movingPlatformPrefab;
    [SerializeField] private GameObject intactVasePrefab;
    [SerializeField] private GameObject crackedVasePrefab;
    [SerializeField] private float cellSize = 1f;

    private readonly Dictionary<int, GameObject> chunkRoots = new Dictionary<int, GameObject>();

    public LevelData Data => data;

    private void OnEnable()
    {
        if (data != null)
        {
            data.LayoutChanged += Rebuild;
            data.ChunkRemoved += RemoveChunkView;
            data.ChunkAdded += AddChunkView;
        }
    }

    private void OnDisable()
    {
        if (data != null)
        {
            data.LayoutChanged -= Rebuild;
            data.ChunkRemoved -= RemoveChunkView;
            data.ChunkAdded -= AddChunkView;
        }
    }

    private void Start()
    {
        Rebuild();
    }

    [ContextMenu("Rebuild")]
    public void Rebuild()
    {
        if (data == null)
            return;

        data.ClearRuntimeState();
        ClearChildren();
        chunkRoots.Clear();

        List<RuntimeChunkSnapshot> snapshots = data.GetActiveChunkSnapshots();
        for (int i = 0; i < snapshots.Count; i++)
            AddChunkView(snapshots[i]);
    }

    private void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;

            if (Application.isPlaying)
                Destroy(child);
            else
                DestroyImmediate(child);
        }
    }

    private void AddChunkView(RuntimeChunkSnapshot snapshot)
    {
        if (snapshot == null)
            return;

        RemoveChunkView(snapshot.id);

        GameObject root = new GameObject($"Chunk_{snapshot.id}");
        root.transform.SetParent(transform, false);
        chunkRoots[snapshot.id] = root;

        for (int i = 0; i < snapshot.tiles.Count; i++)
        {
            TileEntry tile = snapshot.tiles[i];
            GameObject prefab = GetTilePrefab(tile.type);
            if (prefab == null)
                continue;

            Vector3 pos = new Vector3(tile.position.x * cellSize, 0f, tile.position.y * cellSize);
            Quaternion rotation = tile.rotateY90 ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            GameObject go = Instantiate(prefab, pos, rotation, root.transform);

            if (tile.type == TileType.Fragile)
            {
                FragileTile fragileTile = go.GetComponent<FragileTile>();
                if (fragileTile != null)
                    fragileTile.Initialize(tile.position, data);
            }
        }

        for (int i = 0; i < snapshot.objects.Count; i++)
        {
            WorldObjectEntry obj = snapshot.objects[i];
            GameObject prefab = GetObjectPrefab(obj);
            if (prefab == null)
                continue;

            Vector3 pos = new Vector3(obj.position.x * cellSize, 0f, obj.position.y * cellSize);

            GameObject go = Instantiate(prefab, pos, Quaternion.identity, root.transform);
            if (obj.type == WorldObjectType.IntactVase || obj.type == WorldObjectType.CrackedVase)
            {
                VaseObstacle vase = go.GetComponent<VaseObstacle>();
                if (vase != null)
                    vase.Initialize(obj.position, obj.type == WorldObjectType.CrackedVase, data);
            }
        }

        for (int i = 0; i < snapshot.movingPlatforms.Count; i++)
            AddMovingPlatformView(snapshot.movingPlatforms[i], root.transform);

        for (int i = 0; i < snapshot.rotatingTrapGroups.Count; i++)
            AddRotatingTrapView(snapshot.rotatingTrapGroups[i], root.transform);
    }

    private void RemoveChunkView(int chunkId)
    {
        if (!chunkRoots.TryGetValue(chunkId, out GameObject root))
            return;

        chunkRoots.Remove(chunkId);

        if (Application.isPlaying)
            Destroy(root);
        else
            DestroyImmediate(root);
    }

    private GameObject GetTilePrefab(TileType tileType)
    {
        if (tileType == TileType.Floor)
            return floorPrefab;
        if (tileType == TileType.Wood)
            return woodPrefab;
        if (tileType == TileType.Ice)
            return icePrefab;
        if (tileType == TileType.Fragile)
            return fragileTilePrefab;

        return null;
    }

    private GameObject GetObjectPrefab(WorldObjectEntry obj)
    {
        if (obj == null)
            return null;
        if (obj.type == WorldObjectType.IntactVase)
            return intactVasePrefab;
        if (obj.type == WorldObjectType.CrackedVase)
            return crackedVasePrefab;
        if (obj.type == WorldObjectType.Wall)
            return obj.prefab;

        return null;
    }

    private void AddMovingPlatformView(RuntimeMovingPlatformSnapshot snapshot, Transform parent)
    {
        if (movingPlatformPrefab == null || snapshot == null)
            return;

        MovingPlatformGroup group = Instantiate(movingPlatformPrefab, parent);
        group.name = $"MovingPlatform_{snapshot.id}";
        group.Initialize(snapshot, cellSize);
    }

    private void AddRotatingTrapView(RuntimeRotatingTrapGroupSnapshot snapshot, Transform parent)
    {
        if (snapshot == null)
            return;

        GameObject root = new GameObject(string.IsNullOrWhiteSpace(snapshot.name)
            ? $"TrapGroup_{snapshot.id}"
            : snapshot.name);
        root.transform.SetParent(parent, false);

        RotatingTrapGroup trapGroup = root.AddComponent<RotatingTrapGroup>();
        trapGroup.Initialize(snapshot, cellSize);
    }
}
