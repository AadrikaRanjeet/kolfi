using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Tilemaps;

public class LevelGenerator : MonoBehaviour
{
    [Header("Tilemaps")]
    public Tilemap boundary;   // walls, floor, ceiling (read only, defines the room)
    public Tilemap platforms;  // one-way, cleared on every generation
    public Tilemap obstacles;  // solid, cleared on every generation
    public TileBase platformTile;
    public TileBase obstacleTile;

    public EnvironmentGenerator environment; // optional background and decoration

    [Header("Seed")]
    public int seed = 12345;
    public bool useRandomSeed = false;
    public bool generateOnPlay = true;

    [Header("Player limits, in tiles")]
    public int maxRise = 2;
    public int maxReach = 3;

    [Header("Obstacles")]
    public int minObstacles = 2;
    public int maxObstacles = 5;

    public LayoutStyle LastStyle { get; private set; }
    public string LastSignature { get; private set; }

    private void Start()
    {
        if (generateOnPlay) Generate();
    }

    [ContextMenu("Generate")]
    public void Generate()
    {
        if (!boundary || !platforms || !obstacles || !platformTile || !obstacleTile)
        {
            Debug.LogError("[LevelGenerator] Assign all tilemaps and tiles.", this);
            return;
        }
        if (useRandomSeed) seed = System.Guid.NewGuid().GetHashCode();
        Clear();

        boundary.CompressBounds();
        BoundsInt b = boundary.cellBounds;
        var rng = new System.Random(seed);
        LastStyle = (LayoutStyle)rng.Next(4);

        for (int attempt = 0; attempt < 30; attempt++)
        {
            var grid = new LevelGrid(b.size.x - 2, b.size.y - 2);
            var layout = new LayoutGenerator(grid, rng);
            layout.Build(LastStyle);
            Prune(grid, layout.Platforms);
            if (layout.Platforms.Count < 6 ||
                !ObstacleGenerator.IsPlayable(grid, layout.Platforms, maxRise, maxReach)) continue;

            new ObstacleGenerator(grid, rng).Build(rng.Next(minObstacles, maxObstacles + 1),
                layout.Platforms, layout.Solids, maxRise, maxReach);

            var origin = new Vector3Int(b.xMin + 1, b.yMin + 1, 0);
            Paint(platforms, platformTile, layout.Platforms, origin);
            Paint(obstacles, obstacleTile, layout.Solids, origin);
            LastSignature = Signature(grid);
            if (environment)
                environment.Generate(seed, new RectInt(origin.x, origin.y, grid.Width, grid.Height), platforms, obstacles);
            Debug.Log($"[LevelGenerator] seed {seed}, style {LastStyle}, " +
                      $"platforms {layout.Platforms.Count}, obstacles {layout.Solids.Count}");
            return;
        }
        Debug.LogError($"[LevelGenerator] No playable layout for seed {seed}.", this);
    }

    [ContextMenu("Generate New Random Seed")]
    public void GenerateRandom()
    {
        seed = System.Guid.NewGuid().GetHashCode();
        bool previous = useRandomSeed;
        useRandomSeed = false;
        Generate();
        useRandomSeed = previous;
    }

    [ContextMenu("Clear")]
    public void Clear()
    {
        LastSignature = "";
        if (platforms) platforms.ClearAllTiles();
        if (obstacles) obstacles.ClearAllTiles();
        if (environment) environment.Clear();
    }

    private void Prune(LevelGrid grid, List<RectInt> list)
    {
        bool removed = true;
        while (removed)
        {
            var seen = grid.Reachable(maxRise, maxReach);
            removed = false;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (ObstacleGenerator.IsReached(seen, list[i])) continue;
                grid.Fill(list[i], Cell.Empty);
                list.RemoveAt(i);
                removed = true;
            }
        }
    }

    private static void Paint(Tilemap map, TileBase tile, List<RectInt> rects, Vector3Int origin)
    {
        foreach (var r in rects)
            foreach (var c in r.allPositionsWithin)
                map.SetTile(origin + new Vector3Int(c.x, c.y, 0), tile);
    }

    private static string Signature(LevelGrid grid)
    {
        var sb = new StringBuilder();
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
                sb.Append((int)grid[x, y]);
        return sb.ToString();
    }
}
