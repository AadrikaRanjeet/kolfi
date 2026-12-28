using System.Collections.Generic;
using UnityEngine;

// Tries solid obstacles and keeps only those that leave every route intact.
public class ObstacleGenerator
{
    private readonly System.Random rng;
    private readonly LevelGrid grid;

    public ObstacleGenerator(LevelGrid grid, System.Random rng)
    {
        this.grid = grid;
        this.rng = rng;
    }

    public void Build(int count, List<RectInt> platforms, List<RectInt> solids, int maxRise, int maxReach)
    {
        int placed = 0;
        for (int attempt = 0; attempt < 80 && placed < count; attempt++)
        {
            int kind = rng.Next(3); // floor pillar, hanging column, floating block
            int w = rng.Next(1, 3);
            int h = kind == 0 ? rng.Next(1, 3) : kind == 1 ? rng.Next(2, 5) : rng.Next(1, 3);
            int x = rng.Next(2, grid.Width - w - 1);
            int y = kind == 0 ? 0 : kind == 1 ? grid.Height - h : rng.Next(3, grid.Height - 4);

            var rect = new RectInt(x, y, w, h);
            if (!grid.IsAreaEmpty(new RectInt(x - 1, y - 1, w + 2, h + 2))) continue;

            grid.Fill(rect, Cell.Solid);
            if (IsPlayable(grid, platforms, maxRise, maxReach))
            {
                solids.Add(rect);
                placed++;
            }
            else grid.Fill(rect, Cell.Empty);
        }
    }

    // Every platform and every standable floor cell must be reachable.
    public static bool IsPlayable(LevelGrid grid, List<RectInt> platforms, int maxRise, int maxReach)
    {
        var seen = grid.Reachable(maxRise, maxReach);
        for (int x = 0; x < grid.Width; x++)
            if (grid.Standable(x, 0) && !seen[x, 0]) return false;
        foreach (var p in platforms)
            if (!IsReached(seen, p)) return false;
        return true;
    }

    public static bool IsReached(bool[,] seen, RectInt p)
    {
        for (int x = p.xMin; x < p.xMax; x++)
            if (seen[x, p.y + 1]) return true;
        return false;
    }
}
