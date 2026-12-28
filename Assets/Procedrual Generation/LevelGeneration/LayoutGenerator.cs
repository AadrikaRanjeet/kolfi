using System.Collections.Generic;
using UnityEngine;

public enum LayoutStyle { Tower, Crossing, SplitPaths, CentralSpire }

// Places one-way platforms (and the spire) for one of four layout styles.
public class LayoutGenerator
{
    private readonly System.Random rng;
    private readonly LevelGrid grid;
    public readonly List<RectInt> Platforms = new List<RectInt>();
    public readonly List<RectInt> Solids = new List<RectInt>();

    public LayoutGenerator(LevelGrid grid, System.Random rng)
    {
        this.grid = grid;
        this.rng = rng;
    }

    private int Range(int min, int max) => rng.Next(min, max + 1);

    public void Build(LayoutStyle style)
    {
        switch (style)
        {
            case LayoutStyle.Tower: Tower(); break;
            case LayoutStyle.Crossing: Crossing(); break;
            case LayoutStyle.SplitPaths: SplitPaths(); break;
            default: Spire(); break;
        }
    }

    private void Tower()
    {
        int towers = Range(1, 2);
        for (int t = 0; t < towers; t++)
        {
            int x = towers == 1 ? Range(4, grid.Width - 9) : t * (grid.Width / 2) + Range(1, 6);
            int dir = rng.Next(2) == 0 ? -1 : 1;
            for (int row = 1; row <= 9 && row < grid.Height - 3; row += 2)
            {
                int w = Range(3, 5);
                Add(x, row, w);
                int next = x + dir * (w + Range(0, 1));
                if (next < 0 || next > grid.Width - 4)
                {
                    dir = -dir;
                    next = x + dir * (w + Range(0, 1));
                }
                x = Mathf.Clamp(next, 0, grid.Width - 3);
            }
        }
        // Side ledges as alternative perches.
        for (int i = 0; i < 4; i++)
            Add(rng.Next(2) == 0 ? 0 : grid.Width - 3, 1 + 2 * Range(0, 4), 3);
    }

    private void Crossing()
    {
        // Lower lane zig-zags between two heights above the floor.
        bool high = rng.Next(2) == 0;
        for (int x = Range(0, 2); x < grid.Width - 1; high = !high)
        {
            int w = Mathf.Min(Range(3, 5), grid.Width - x);
            Add(x, high ? 3 : 1, w);
            x += w + 1;
        }
        // Stepping stones off the higher ledges.
        foreach (var p in Platforms.ToArray())
        {
            if (p.y != 3) continue;
            bool right = rng.Next(2) == 0;
            int w = Range(2, 3);
            Add(right ? p.xMax : p.x - w, 5, w);
        }
        // Upper lane with gaps the player can clear.
        int row = 7;
        for (int x = Range(0, 2); x < grid.Width - 1;)
        {
            int w = Mathf.Min(Range(3, 5), grid.Width - x);
            Add(x, row, w);
            int next = rng.Next(4) == 0 ? 9 : 7;
            x += w + (next == row ? Range(1, 2) : 1);
            row = next;
        }
    }

    private void SplitPaths()
    {
        bool inner = rng.Next(2) == 0;
        for (int row = 1; row <= 7; row += 2)
        {
            AddMirrored(inner ? Range(4, 6) : Range(0, 1), row, Range(3, 4));
            inner = !inner;
        }
        int w = 2 * Range(3, 7);
        Add((grid.Width - w) / 2, 9, w);
        if (rng.Next(2) == 0) Add((grid.Width - 6) / 2, 1 + 2 * Range(1, 2), 6);
    }

    private void Spire()
    {
        int half = grid.Width / 2;
        var spire = new RectInt(half - 1, 0, 2, Range(4, 7));
        grid.Fill(spire, Cell.Solid);
        Solids.Add(spire);

        for (int row = 1; row <= 7; row += 2)
        {
            bool nearSpire = (row / 2) % 2 == 0;
            int w = Range(3, 4);
            AddMirrored(nearSpire ? half - 2 - w - Range(0, 1) : Range(1, 4), row, w);
        }
        AddMirrored(Range(0, 2), 9, Range(3, 5));
        Add(half - 4, 9, 8);
    }

    private void AddMirrored(int x, int row, int width)
    {
        Add(x, row, width);
        Add(grid.Width - x - width, row, width);
    }

    private void Add(int x, int row, int width)
    {
        var rect = new RectInt(x, row, width, 1);
        if (x < 0 || x + width > grid.Width || row < 1 || row > grid.Height - 4) return;
        if (!grid.IsAreaEmpty(new RectInt(x - 1, row - 1, width + 2, 3))) return;
        grid.Fill(rect, Cell.Platform);
        Platforms.Add(rect);
    }
}
