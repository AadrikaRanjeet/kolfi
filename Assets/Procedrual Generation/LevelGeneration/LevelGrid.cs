using System.Collections.Generic;
using UnityEngine;

public enum Cell { Empty, Platform, Solid }

// Room interior as data. (0,0) is the bottom-left standable cell, resting on the boundary floor.
public class LevelGrid
{
    public readonly int Width, Height;
    private readonly Cell[,] cells;

    public LevelGrid(int width, int height)
    {
        Width = width;
        Height = height;
        cells = new Cell[width, height];
    }

    public Cell this[int x, int y] => cells[x, y];

    public bool Inside(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    public bool IsAreaEmpty(RectInt r)
    {
        for (int x = r.xMin; x < r.xMax; x++)
            for (int y = r.yMin; y < r.yMax; y++)
                if (Inside(x, y) && cells[x, y] != Cell.Empty) return false;
        return true;
    }

    public void Fill(RectInt r, Cell type)
    {
        for (int x = r.xMin; x < r.xMax; x++)
            for (int y = r.yMin; y < r.yMax; y++)
                if (Inside(x, y)) cells[x, y] = type;
    }

    private bool Open(int x, int y) => Inside(x, y) && cells[x, y] != Cell.Solid;

    // Two free cells for the body and something to stand on.
    public bool Standable(int x, int y) =>
        Open(x, y) && cells[x, y] == Cell.Empty && (y + 1 >= Height || Open(x, y + 1)) &&
        (y == 0 || cells[x, y - 1] != Cell.Empty);

    // Flood fill from the bottom-left floor using conservative jump and fall moves.
    public bool[,] Reachable(int maxRise, int maxReach)
    {
        var seen = new bool[Width, Height];
        var queue = new Queue<Vector2Int>();
        for (int x = 0; x < Width; x++)
            if (Standable(x, 0))
            {
                seen[x, 0] = true;
                queue.Enqueue(new Vector2Int(x, 0));
                break;
            }

        while (queue.Count > 0)
        {
            var from = queue.Dequeue();
            for (int x = from.x - maxReach; x <= from.x + maxReach; x++)
                for (int y = 0; y < Height && y <= from.y + maxRise; y++)
                {
                    if (!Inside(x, y) || seen[x, y] || !Standable(x, y)) continue;
                    if (y - from.y >= maxRise && Mathf.Abs(x - from.x) > maxReach - 1) continue;
                    if (!CanMove(from, new Vector2Int(x, y), maxRise)) continue;
                    seen[x, y] = true;
                    queue.Enqueue(new Vector2Int(x, y));
                }
        }
        return seen;
    }

    // Up from the start, across at some apex height, then down onto the target.
    private bool CanMove(Vector2Int a, Vector2Int b, int maxRise)
    {
        for (int apex = Mathf.Max(a.y, b.y); apex <= a.y + maxRise && apex < Height; apex++)
        {
            bool clear = true;
            for (int y = a.y; y <= apex && clear; y++) clear = Open(a.x, y);
            int step = b.x >= a.x ? 1 : -1;
            for (int x = a.x; clear && x != b.x + step; x += step) clear = Open(x, apex);
            // Falling stops on platforms, so the way down must be completely empty.
            for (int y = apex - 1; clear && y >= b.y; y--) clear = cells[b.x, y] == Cell.Empty;
            if (clear) return true;
        }
        return false;
    }
}
