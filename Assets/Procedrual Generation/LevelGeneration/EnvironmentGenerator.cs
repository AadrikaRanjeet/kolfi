using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Visual-only background and decoration from dungeon_tileset -2. No colliders.
public class EnvironmentGenerator : MonoBehaviour
{
    public Tilemap background;
    public Tilemap decor;
    [Tooltip("Index = sprite number in dungeon_tileset -2.")]
    public TileBase[] tiles;

    // Each piece is listed top row first.
    private static readonly int[][] Wall =
    {
        new[] { 175, 176, 177 }, new[] { 197, 198, 199 },
        new[] { 208, 209, 210 }, new[] { 218, 219, 220 }
    };
    private static readonly int[][][] Arches =
    {
        new[] { new[] { 145, 146 }, new[] { 163, 164 }, new[] { 178, 179 } },
        new[] { new[] { 147, 148 }, new[] { 165, 166 }, new[] { 180, 181 } },
        new[] { new[] { 149, 150 }, new[] { 167, 168 }, new[] { 182, 183 } }
    };
    private static readonly int[][] Window =
    {
        new[] { 8, 9, 10 }, new[] { 16, 17, 18 }, new[] { 22, 23, 24 }
    };
    private static readonly int[][][] Garlands =
    {
        new[] { new[] { 190, 191 } }, new[] { new[] { 192, 193 } }, new[] { new[] { 194, 195, 196 } }
    };

    private System.Random rng;
    private RectInt room;
    private Tilemap platforms, obstacles;

    public void Clear()
    {
        if (background) background.ClearAllTiles();
        if (decor) decor.ClearAllTiles();
    }

    public void Generate(int seed, RectInt interior, Tilemap platformMap, Tilemap obstacleMap)
    {
        if (!background || !decor || tiles == null || tiles.Length < 243)
        {
            Debug.LogError("[EnvironmentGenerator] Assign both tilemaps and all 243 tiles.", this);
            return;
        }
        Clear();
        // Separate stream, so decoration never changes the platform layout.
        rng = new System.Random(unchecked(seed * 397 ^ 0x5EED));
        room = interior;
        platforms = platformMap;
        obstacles = obstacleMap;

        PaintWall();
        PaintPillars();
        Scatter(Window, rng.Next(0, 3), 4, room.height - 4);
        for (int i = rng.Next(1, 4); i > 0; i--)
            Scatter(Arches[rng.Next(Arches.Length)], 1, 1, room.height - 4);
        for (int i = rng.Next(2, 5); i > 0; i--)
            Scatter(Garlands[rng.Next(Garlands.Length)], 1, room.height - 1, room.height - 1);
        for (int i = rng.Next(4, 8); i > 0; i--)
        {
            int frame = rng.Next(7);
            Scatter(new[] { new[] { 229 + frame }, new[] { 236 + frame } }, 1, 1, room.height - 3);
        }
        Scatter(new[] { new[] { 207 } }, rng.Next(0, 4), 0, 0); // barrels on the floor
    }

    private void PaintWall()
    {
        int offsetX = rng.Next(3), offsetY = rng.Next(4);
        // A few holes of plain darkness give the wall some depth.
        var holes = new List<RectInt>();
        for (int i = rng.Next(3, 7); i > 0; i--)
            holes.Add(new RectInt(room.xMin + rng.Next(room.width - 3), room.yMin + rng.Next(room.height - 3),
                                  rng.Next(2, 6), rng.Next(2, 5)));

        for (int x = room.xMin; x < room.xMax; x++)
            for (int y = room.yMin; y < room.yMax; y++)
            {
                var p = new Vector2Int(x, y);
                if (holes.Exists(h => h.Contains(p))) continue;
                int row = ((y + offsetY) % 4 + 4) % 4;
                int col = ((x + offsetX) % 3 + 3) % 3;
                background.SetTile(new Vector3Int(x, y, 0), tiles[Wall[3 - row][col]]);
            }
    }

    // Full-height pillars, drawn on the background so other decoration sits in front.
    private void PaintPillars()
    {
        int first = rng.Next(2) == 0 ? 0 : 1;
        int top = first == 0 ? 169 : 172, shaft = first == 0 ? 184 : 187, foot = first == 0 ? 211 : 214;
        for (int x = room.xMin + rng.Next(2, 5); x < room.xMax - 2; x += rng.Next(6, 11))
            for (int y = room.yMin; y < room.yMax; y++)
            {
                int id = y == room.yMin ? foot : y == room.yMax - 1 ? top : shaft;
                background.SetTile(new Vector3Int(x, y, 0), tiles[id]);
            }
    }

    // Tries to place a piece in free space, with its bottom row between minY and maxY.
    private void Scatter(int[][] piece, int count, int minY, int maxY)
    {
        int w = piece[0].Length, h = piece.Length;
        for (int attempt = 0; attempt < 40 && count > 0; attempt++)
        {
            int x = room.xMin + rng.Next(room.width - w + 1);
            int y = room.yMin + rng.Next(minY, maxY + 1);
            if (!IsFree(x, y, w, h)) continue;
            for (int r = 0; r < h; r++)
                for (int c = 0; c < w; c++)
                    decor.SetTile(new Vector3Int(x + c, y + h - 1 - r, 0), tiles[piece[r][c]]);
            count--;
        }
    }

    private bool IsFree(int x, int y, int w, int h)
    {
        for (int i = x; i < x + w; i++)
            for (int j = y; j < y + h; j++)
            {
                var c = new Vector3Int(i, j, 0);
                if (decor.HasTile(c) || platforms.HasTile(c) || obstacles.HasTile(c)) return false;
            }
        return true;
    }
}
