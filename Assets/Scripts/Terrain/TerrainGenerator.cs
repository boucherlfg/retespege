using System;
using Pathfinding;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Fills a Tilemap with terrain tiles chosen by multi-octave (fractal) Perlin noise.
/// Each <see cref="TerrainType"/> gets a share of the map given by its <c>proportion</c> (normalised, so the
/// numbers only matter relative to each other). The lowest noise values get the first terrain in the list,
/// the highest the last, so order the list from low to high (e.g. water, sand, ..., rock).
/// Generates on Start; use the "Generate" context menu to regenerate while playing.
/// </summary>
public class TerrainGenerator : MonoBehaviour
{
    [Serializable]
    public class TerrainType
    {
        public TerrainTypeData type;
        [Min(0f)] [Tooltip("Share of the map this terrain covers, relative to the other terrains (they are normalised).")]
        public float proportion = 1f;
    }

    [Header("Size (in tiles, centred on this object)")]
    [SerializeField] private Vector2Int size = new(48, 48);

    [Header("Noise")]
    [SerializeField] private int seed = 12345;
    [Tooltip("Randomise the seed every time the terrain is generated.")]
    [SerializeField] private bool randomSeed = false;
    [Tooltip("Size of the features in tiles. Bigger = broader patches.")]
    [SerializeField] private float scale = 12f;
    [SerializeField, Range(1, 8)] private int octaves = 4;
    [SerializeField, Range(0f, 1f)] [Tooltip("How much each octave contributes relative to the previous one.")]
    private float persistence = 0.5f;
    [SerializeField, Min(1f)] [Tooltip("How much finer each octave is than the previous one.")]
    private float lacunarity = 2f;

    [Header("Terrain (order = lowest to highest noise)")]
    [SerializeField] private TerrainType[] terrains = System.Array.Empty<TerrainType>();

    [Header("Output")]
    [SerializeField] private int sortingOrder = -100;
    [Tooltip("Layer of the collision tilemap (picked up by the A* obstacle mask).")]
    [SerializeField] private string collisionLayer = "AstarObstacle";

    private const string GridName = "TerrainGrid";

    // Not serialized: the generated map is rebuilt on demand, never saved in the scene.
    [NonSerialized] private Tilemap tilemap;
    [NonSerialized] private Tile[] tiles;
    [NonSerialized] private Tilemap collisionTilemap;
    [NonSerialized] private Tile collisionTile;
    [NonSerialized] private Coroutine rescanRoutine;
    [NonSerialized] private TerrainTypeData[] map;
    [NonSerialized] private Vector3Int mapOrigin;

    private void Start() => Generate();

    /// <summary>Picks a new random seed, then generates.</summary>
    [Button("New Random Seed + Generate")]
    public void GenerateWithNewSeed()
    {
        seed = UnityEngine.Random.Range(0, 1000000);
        Generate();
    }

    [Button(ButtonSizes.Large)]
    public void Generate()
    {
        if (terrains == null || terrains.Length == 0) return;
        ClearMap();
        CreateTilemap();
        BuildTiles();

        if (randomSeed) seed = UnityEngine.Random.Range(0, 1000000);

        // Per-octave offsets so different seeds give different maps (and octaves aren't aligned).
        var rng = new System.Random(seed);
        var offsets = new Vector2[octaves];
        for (var i = 0; i < octaves; i++)
            offsets[i] = new Vector2(rng.Next(-100000, 100000), rng.Next(-100000, 100000));

        var origin = new Vector3Int(-size.x / 2, -size.y / 2, 0);
        var heights = new float[size.x * size.y];
        for (var x = 0; x < size.x; x++)
            for (var y = 0; y < size.y; y++)
                heights[x * size.y + y] = SampleHeight(origin.x + x, origin.y + y, offsets);

        var limits = ComputeLimits(heights);
        map = new TerrainTypeData[size.x * size.y];
        mapOrigin = origin;
        for (var x = 0; x < size.x; x++)
            for (var y = 0; y < size.y; y++)
            {
                var index = PickTerrain(heights[x * size.y + y], limits);
                map[x * size.y + y] = terrains[index].type;
                tilemap.SetTile(origin + new Vector3Int(x, y, 0), tiles[index]);
                if (terrains[index].type != null && terrains[index].type.Collidable)
                    collisionTilemap.SetTile(origin + new Vector3Int(x, y, 0), collisionTile);
            }

        // Population phase (trees, rocks, grass...) if a spawner sits on the same object.
        var spawner = GetComponent<TerrainSpawner>();
        if (spawner != null) spawner.Populate(this);

        RescanPathfinding();
    }

    /// <summary>Rebuilds the A* graphs so they see the new colliders (water, trees, rocks...).</summary>
    public void RescanPathfinding()
    {
        if (AstarPath.active == null) return;

        // New colliders only become visible to physics queries after a physics step, so scanning right away
        // would miss them. In play mode wait for it; in the editor there is no physics loop, so sync and scan.
        if (Application.isPlaying)
        {
            if (rescanRoutine != null) StopCoroutine(rescanRoutine);
            rescanRoutine = StartCoroutine(RescanAfterPhysics());
            return;
        }

        ScanNow();
    }

    private System.Collections.IEnumerator RescanAfterPhysics()
    {
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        rescanRoutine = null;
        ScanNow();
    }

    /// <summary>Resizes and centres the A* grid graph so it covers exactly the generated terrain.</summary>
    private void FitGraphToTerrain()
    {
        var graph = AstarPath.active.data.gridGraph;
        if (graph == null) return;

        var nodeSize = graph.nodeSize;
        var width = Mathf.Max(1, Mathf.CeilToInt(size.x / nodeSize));
        var depth = Mathf.Max(1, Mathf.CeilToInt(size.y / nodeSize));
        graph.SetDimensions(width, depth, nodeSize);

        // Keep the graph's own Z (2D graphs are rotated into the XY plane, the centre's Z is the depth).
        var mapCenter = transform.position + new Vector3(mapOrigin.x + size.x * 0.5f, mapOrigin.y + size.y * 0.5f, 0f);
        graph.center = new Vector3(mapCenter.x, mapCenter.y, graph.center.z);
        graph.UpdateTransform();
    }

    private void ScanNow()
    {
        if (AstarPath.active == null) return;
        FitGraphToTerrain();
        if (collisionTilemap != null)
        {
            var composite = collisionTilemap.GetComponent<CompositeCollider2D>();
            if (composite != null) composite.GenerateGeometry();
        }
        Physics2D.SyncTransforms();
        AstarPath.active.Scan();
    }

    public int Seed => seed;
    public Vector2Int Size => size;
    public Vector3Int Origin => mapOrigin;

    /// <summary>Terrain type of a cell of the last generated map (null outside the map).</summary>
    public TerrainTypeData TypeAt(Vector3Int cell)
    {
        if (map == null) return null;
        var x = cell.x - mapOrigin.x;
        var y = cell.y - mapOrigin.y;
        if (x < 0 || y < 0 || x >= size.x || y >= size.y) return null;
        return map[x * size.y + y];
    }

    /// <summary>Terrain type under a world position (null outside the map or before generation).</summary>
    public TerrainTypeData TypeAtWorld(Vector3 worldPosition)
    {
        if (tilemap == null) return null;
        return TypeAt(tilemap.WorldToCell(worldPosition));
    }

    public Vector3 CellCenter(Vector3Int cell) => tilemap.GetCellCenterWorld(cell);

    /// <summary>
    /// Noise values cluster around the middle, so fixed height cut-offs would not give the requested shares.
    /// Instead the cut-offs are taken from the sorted heights of this very map: terrain i ends at the height
    /// found at the cumulative (normalised) proportion, so each terrain covers its share of the tiles.
    /// </summary>
    private float[] ComputeLimits(float[] heights)
    {
        var total = 0f;
        foreach (var terrain in terrains) total += Mathf.Max(0f, terrain.proportion);

        var sorted = (float[])heights.Clone();
        Array.Sort(sorted);

        var limits = new float[terrains.Length];
        var cumulative = 0f;
        for (var i = 0; i < terrains.Length; i++)
        {
            cumulative += Mathf.Max(0f, terrains[i].proportion);
            var share = total > 0f ? cumulative / total : (i + 1f) / terrains.Length;
            var index = Mathf.Clamp(Mathf.RoundToInt(share * sorted.Length) - 1, 0, sorted.Length - 1);
            limits[i] = i == terrains.Length - 1 ? float.MaxValue : sorted[index];
        }

        return limits;
    }

    /// <summary>Fractal Perlin noise at a tile position, normalised to 0..1.</summary>
    public float SampleHeight(int tileX, int tileY, Vector2[] offsets)
    {
        var amplitude = 1f;
        var frequency = 1f;
        var total = 0f;
        var max = 0f;

        for (var i = 0; i < octaves; i++)
        {
            var sx = (tileX + 0.5f) / scale * frequency + offsets[i].x;
            var sy = (tileY + 0.5f) / scale * frequency + offsets[i].y;
            total += Mathf.PerlinNoise(sx, sy) * amplitude;
            max += amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;
        }

        return total / max;
    }

    private int PickTerrain(float height, float[] limits)
    {
        for (var i = 0; i < limits.Length; i++)
            if (height <= limits[i]) return i;
        return limits.Length - 1;
    }

    private void BuildTiles()
    {
        tiles = new Tile[terrains.Length];
        for (var i = 0; i < terrains.Length; i++)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.hideFlags = HideFlags.HideAndDontSave;
            var type = terrains[i].type;
            tile.sprite = type != null ? type.Sprite : null;
            tile.name = type != null ? type.DisplayName : "Missing";
            tiles[i] = tile;
        }

        // Invisible tile with a full-cell collider, used on the collision tilemap.
        collisionTile = ScriptableObject.CreateInstance<Tile>();
        collisionTile.hideFlags = HideFlags.HideAndDontSave;
        collisionTile.colliderType = Tile.ColliderType.Grid;
        collisionTile.name = "Collision";
    }

    /// <summary>Removes the previously generated map (and its tiles).</summary>
    private void ClearMap()
    {
        if (tiles != null)
        {
            foreach (var tile in tiles)
                if (tile != null) DespawnObject(tile);
            tiles = null;
        }

        if (collisionTile != null) DespawnObject(collisionTile);
        collisionTile = null;
        collisionTilemap = null;

        var existing = transform.Find(GridName);
        if (existing != null) DespawnObject(existing.gameObject);
        tilemap = null;
    }

    private void CreateTilemap()
    {
        var gridObject = new GameObject(GridName);
        gridObject.transform.SetParent(transform, false);
        gridObject.AddComponent<Grid>();
        var mapObject = new GameObject("Terrain");
        mapObject.transform.SetParent(gridObject.transform, false);
        tilemap = mapObject.AddComponent<Tilemap>();
        mapObject.AddComponent<TilemapRenderer>().sortingOrder = sortingOrder;

        // Separate tilemap that only holds colliders (e.g. water), merged into one static collider.
        var collisionObject = new GameObject("Collision");
        collisionObject.transform.SetParent(gridObject.transform, false);
        collisionTilemap = collisionObject.AddComponent<Tilemap>();
        collisionObject.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
        collisionObject.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
        var layer = LayerMask.NameToLayer(collisionLayer);
        if (layer >= 0) collisionObject.layer = layer;
        else Debug.LogWarning($"TerrainGenerator: layer '{collisionLayer}' does not exist.", this);
        collisionObject.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

        // A map generated in the editor is only a preview: never save it into the scene.
        if (!Application.isPlaying) gridObject.hideFlags = HideFlags.DontSave;
    }

    private static void DespawnObject(UnityEngine.Object obj)
    {
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }
}
