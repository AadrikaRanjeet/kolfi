using UnityEngine;
using UnityEngine.Tilemaps;

// Visual only: animated torches, lit/dark windows and side lighting over the generated room.
[ExecuteAlways]
public class RoomAtmosphere : MonoBehaviour
{
    public LevelGenerator level;
    public RuntimeAnimatorController fireController;
    public Sprite firstFireFrame;

    [Header("Torch spots, in cells from the room's bottom left")]
    public Vector2Int[] torchSpots =
    {
        new Vector2Int(2, 7), new Vector2Int(8, 8), new Vector2Int(13, 6),
        new Vector2Int(18, 8), new Vector2Int(23, 6)
    };

    [Header("Torch light")]
    public Material torchMaterial;
    public Material flameMaterial;
    public Material glowMaterial;
    public Color torchLight = new Color(1f, 0.62f, 0.28f, 1f);
    public float torchRadius = 2.4f;

    [Header("Lighting")]
    public Color warmLight = new Color(1f, 0.6f, 0.25f, 0.1f);
    public Color shadow = new Color(0f, 0f, 0.03f, 0.6f);

    [Header("Pillar groups, placed once each")]
    public Sprite litPillar;
    public Sprite darkPillar;

    // Arched windows in dungeon_tileset -2, top row first: lit, dim, dark.
    private static readonly int[][] LitWindow = { new[] { 145, 146 }, new[] { 163, 164 }, new[] { 178, 179 } };
    private static readonly int[][] DimWindow = { new[] { 149, 150 }, new[] { 167, 168 }, new[] { 182, 183 } };
    private static readonly int[][] DarkWindow = { new[] { 147, 148 }, new[] { 165, 166 }, new[] { 180, 181 } };

    private readonly System.Collections.Generic.List<RectInt> pillarAreas =
        new System.Collections.Generic.List<RectInt>();

    private Transform holder;
    private Texture2D lightTexture, glowTexture;
    private Sprite glowSprite;
    private Sprite lightSprite;
    private string appliedKey;
    private Vector3Int litCell;

    private void OnDisable()
    {
        Remove();
        appliedKey = null;
    }

    private void LateUpdate()
    {
        if (!level || !level.environment || !level.boundary) return;
        var env = level.environment;
        if (!env.background || !env.decor || env.tiles == null || env.tiles.Length < 243) return;

        string key = level.seed + "|" + level.LastSignature;
        if (key == appliedKey && env.decor.GetTile(litCell) == env.tiles[LitWindow[2][0]]) return;
        appliedKey = key;
        Apply();
    }

    [ContextMenu("Refresh")]
    public void Refresh() => appliedKey = null;

    private void Apply()
    {
        Remove();
        holder = new GameObject("atmosphere_visuals").transform;
        holder.gameObject.hideFlags = HideFlags.DontSave;
        holder.SetParent(transform, false);

        var b = level.boundary.cellBounds;
        var room = new RectInt(b.xMin + 1, b.yMin + 1, b.size.x - 2, b.size.y - 2);
        var decor = level.environment.decor;

        ClearWindows(room);
        RemoveColumns(room);
        pillarAreas.Clear();
        RemoveStillTorches(room);
        // The gold-edged group is mirrored so its highlights face the light on the left.
        AddPillar(litPillar, true, room, room.xMin);
        AddPillar(darkPillar, false, room, room.xMax - 3);
        litCell = PaintWindow(LitWindow, room, room.xMin + room.width / 6, 1);
        PaintWindow(DimWindow, room, room.xMin + room.width / 2 - 1, 1);
        PaintWindow(DarkWindow, room, room.xMax - room.width / 6, -1);

        for (int i = 0; i < torchSpots.Length; i++) PlaceTorch(torchSpots[i], room, i);

        ShowTorchTiles(false);
        AddLighting(room);
    }

    private void AddFire(Vector3Int bottomCell, int index)
    {
        var grid = level.environment.decor.layoutGrid;
        Vector3 centre = grid.CellToWorld(bottomCell) + new Vector3(0.5f, 1f, 0f);

        // The wall backing sits under the room lighting; the flame is redrawn above it.
        AddFireLayer("fire", centre + new Vector3(0, 0, -0.2f), -1, torchMaterial, index);
        AddFireLayer("flame", centre + new Vector3(0, 0, -0.3f), 3, flameMaterial, index);
        AddGlow(centre + new Vector3(0, 0, -0.25f));
    }

    private void AddFireLayer(string name, Vector3 position, int order, Material material, int index)
    {
        var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(holder, false);
        go.transform.position = position;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = firstFireFrame;
        sr.sortingOrder = order;
        if (material) sr.sharedMaterial = material;

        var animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = fireController;
        // Offset each torch so they do not flicker in step.
        if (Application.isPlaying) animator.Play(0, 0, index * 0.37f % 1f);
    }

    // A soft light centred on the flame, weaker towards the dark side.
    private void AddGlow(Vector3 position)
    {
        if (!glowMaterial) return;
        if (!glowSprite) CreateGlowSprite();

        var b = level.boundary.cellBounds;
        float across = Mathf.InverseLerp(b.xMin, b.xMax, position.x);

        var go = new GameObject("glow") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(holder, false);
        go.transform.position = position;
        go.transform.localScale = Vector3.one * torchRadius; // the glow sprite is 2 units wide
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = glowSprite;
        sr.sharedMaterial = glowMaterial;
        sr.color = new Color(torchLight.r, torchLight.g, torchLight.b, Mathf.Lerp(0.85f, 0.55f, across));
        sr.sortingOrder = 3;
    }

    private void CreateGlowSprite()
    {
        const int size = 64;
        glowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
            {
                var d = new Vector2((x + 0.5f) / size, (y + 0.5f) / size) * 2f - Vector2.one;
                float falloff = Mathf.Clamp01(1f - d.magnitude);
                glowTexture.SetPixel(x, y, new Color(1f, 1f, 1f, falloff * falloff * (3f - 2f * falloff)));
            }
        glowTexture.Apply();
        glowSprite = Sprite.Create(glowTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 2f);
        glowSprite.hideFlags = HideFlags.DontSave;
    }

    // The generator's still torch tiles would show through the faded edges, so hide them.
    private void ShowTorchTiles(bool show)
    {
        if (!level || !level.environment || !level.environment.decor) return;
        var decor = level.environment.decor;
        foreach (var p in decor.cellBounds.allPositionsWithin)
        {
            int id = Number(decor.GetTile(p));
            if (id < 229 || id > 242) continue;
            decor.SetTileFlags(p, TileFlags.None);
            decor.SetColor(p, show ? Color.white : Color.clear);
        }
    }

    // Keeps exactly one window of each kind, so reloading never stacks copies.
    private void ClearWindows(RectInt room)
    {
        var decor = level.environment.decor;
        for (int x = room.xMin; x < room.xMax; x++)
            for (int y = room.yMin; y < room.yMax; y++)
            {
                var p = new Vector3Int(x, y, 0);
                int id = Number(decor.GetTile(p));
                if ((id >= 145 && id <= 150) || (id >= 163 && id <= 168) || (id >= 178 && id <= 183))
                    decor.SetTile(p, null);
            }
    }

    // Fills gaps and the repeated floor-to-ceiling columns with the matching wall tile.
    private void RemoveColumns(RectInt room)
    {
        var background = level.environment.background;
        for (int x = room.xMin; x < room.xMax; x++)
            for (int y = room.yMin; y < room.yMax; y++)
            {
                var p = new Vector3Int(x, y, 0);
                var current = background.GetTile(p);
                if (current && !IsColumn(Number(current))) continue; // fill gaps and old columns
                background.SetTile(p, WallTileAt(x, y, room));
            }
    }

    private static bool IsColumn(int id)
    {
        return id == 169 || id == 172 || id == 184 || id == 187 || id == 211 || id == 214;
    }

    // The wall repeats every 3 cells across and 4 up, so copy a matching cell.
    private TileBase WallTileAt(int x, int y, RectInt room)
    {
        var background = level.environment.background;
        for (int i = room.xMin; i < room.xMax; i++)
            for (int j = room.yMin; j < room.yMax; j++)
            {
                if ((i - x) % 3 != 0 || (j - y) % 4 != 0) continue;
                var tile = background.GetTile(new Vector3Int(i, j, 0));
                if (tile && !IsColumn(Number(tile))) return tile;
            }
        return null;
    }

    // Stands a 3x4 pillar group on the floor, as clear of platforms as the room allows.
    private void AddPillar(Sprite sprite, bool flip, RectInt room, float preferredX)
    {
        if (!sprite) return;
        float best = preferredX, bestScore = float.MinValue;
        // The end positions tuck the brick margin slightly into the side walls.
        for (int step = 0; step <= (room.width - 3) * 10 + 4; step++)
        {
            float x = room.xMin + (step - 2) / 10f;
            if (pillarAreas.Exists(area => x < area.xMax + 2 && x + 3 > area.xMin - 2)) continue;
            float gap = 0.5f;
            for (int i = room.xMin; i < room.xMax; i++)
                for (int j = room.yMin; j <= room.yMin + 4; j++)
                {
                    if (!level.platforms.HasTile(new Vector3Int(i, j, 0))) continue;
                    gap = Mathf.Min(gap, Mathf.Max(i - (x + 3), x - (i + 1)));
                }
            float score = Mathf.Round(gap * 10f) * 100f - Mathf.Abs(x - preferredX);
            if (score <= bestScore) continue;
            best = x;
            bestScore = score;
        }
        int left = Mathf.FloorToInt(best);
        pillarAreas.Add(new RectInt(left, room.yMin, Mathf.CeilToInt(best + 3) - left, 4));

        var go = new GameObject("pillars") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(holder, false);
        var grid = level.environment.decor.layoutGrid;
        go.transform.position = grid.CellToWorld(new Vector3Int(0, room.yMin, 0))
                                + new Vector3(best + 1.5f, sprite.bounds.extents.y, 0.1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.flipX = flip;
        sr.sortingOrder = -1; // behind platforms, in front of the wall
    }

    // Torches are placed by this component, so drop the generator's randomly placed ones.
    private void RemoveStillTorches(RectInt room)
    {
        var decor = level.environment.decor;
        for (int x = room.xMin; x < room.xMax; x++)
            for (int y = room.yMin; y < room.yMax; y++)
            {
                var p = new Vector3Int(x, y, 0);
                int id = Number(decor.GetTile(p));
                if (id >= 229 && id <= 242) decor.SetTile(p, null);
            }
    }

    // Uses the wanted spot, or the nearest one with a clear cell around it.
    private void PlaceTorch(Vector2Int spot, RectInt room, int index)
    {
        // Stay within one cell sideways so torches keep their spacing; search up and down instead.
        foreach (int dx in new[] { 0, -1, 1 })
            for (int reach = 0; reach < room.height; reach++)
                foreach (int dy in new[] { reach, -reach })
                {
                    int x = room.xMin + spot.x + dx, y = room.yMin + spot.y + dy;
                    if (y < room.yMin + 3 || !IsFree(x, y, 1, 2, room) || NearPlatform(x, y)) continue;
                    AddFire(new Vector3Int(x, y, 0), index);
                    return;
                }
    }

    private bool NearPlatform(int x, int y)
    {
        for (int i = x - 1; i <= x + 1; i++)
            for (int j = y - 1; j <= y + 2; j++)
                if (level.platforms.HasTile(new Vector3Int(i, j, 0))) return true;
        return false;
    }

    // Paints the piece in the free spot nearest to the wanted column, high on the wall.
    private Vector3Int PaintWindow(int[][] piece, RectInt room, int wantedX, int step)
    {
        int w = piece[0].Length, h = piece.Length;
        for (int y = room.yMax - h - 1; y >= room.yMin + 2; y--)
            for (int i = 0; i < room.width / 3; i++)
            {
                int x = wantedX + i * step;
                if (!IsFree(x, y, w, h, room)) continue;
                for (int r = 0; r < h; r++)
                    for (int c = 0; c < w; c++)
                        level.environment.decor.SetTile(new Vector3Int(x + c, y + h - 1 - r, 0),
                            level.environment.tiles[piece[r][c]]);
                return new Vector3Int(x, y, 0);
            }
        Debug.LogWarning("[RoomAtmosphere] No free space for a window with this seed.", this);
        return new Vector3Int(room.xMin, room.yMin, 0);
    }

    private bool IsFree(int x, int y, int w, int h, RectInt room)
    {
        if (x < room.xMin || y < room.yMin || x + w > room.xMax || y + h > room.yMax) return false;
        for (int i = x; i < x + w; i++)
            for (int j = y; j < y + h; j++)
            {
                var p = new Vector3Int(i, j, 0);
                if (pillarAreas.Exists(area => area.Contains(new Vector2Int(i, j))) ||
                    level.environment.decor.HasTile(p) ||
                    level.platforms.HasTile(p) || level.obstacles.HasTile(p)) return false;
            }
        return true;
    }

    private int Number(TileBase tile)
    {
        return tile ? System.Array.IndexOf(level.environment.tiles, tile) : -1;
    }

    // A soft overlay: warm on the left, shadow on the right, one light shaft from the lit window.
    private void AddLighting(RectInt room)
    {
        const int res = 8;
        int w = room.width * res, h = room.height * res;
        lightTexture = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };

        var start = new Vector2(litCell.x + 1 - room.xMin, litCell.y + 1.5f - room.yMin);
        var direction = new Vector2(1f, -0.8f).normalized;
        var beamColor = new Color(1f, 0.72f, 0.4f);

        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.95f, u + (0.5f - v) * 0.25f));
                Color color = Color.Lerp(warmLight, shadow, t);

                Vector2 d = new Vector2((x + 0.5f) / res, (y + 0.5f) / res) - start;
                float along = Vector2.Dot(d, direction);
                if (along > 0f)
                {
                    float across = Mathf.Abs(d.x * direction.y - d.y * direction.x);
                    float beam = Mathf.Clamp01(1f - across / (0.8f + along * 0.2f)) * Mathf.Clamp01(1f - along / 14f);
                    float alpha = color.a;
                    color = Color.Lerp(color, beamColor, beam * 0.6f);
                    color.a = Mathf.Lerp(alpha, 0.2f, beam);
                }
                lightTexture.SetPixel(x, y, color);
            }
        lightTexture.Apply();

        lightSprite = Sprite.Create(lightTexture, new Rect(0, 0, w, h), Vector2.zero, res);
        lightSprite.hideFlags = HideFlags.DontSave;

        var go = new GameObject("lighting") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(holder, false);
        var grid = level.environment.decor.layoutGrid;
        go.transform.position = grid.CellToWorld(new Vector3Int(room.xMin, room.yMin, 0)) + new Vector3(0, 0, -0.1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = lightSprite;
        sr.sortingOrder = 3; // over the room, under the player
    }

    private void Remove()
    {
        ShowTorchTiles(true);
        if (glowSprite) DestroyImmediate(glowSprite);
        if (glowTexture) DestroyImmediate(glowTexture);
        if (holder) DestroyImmediate(holder.gameObject);
        if (lightSprite) DestroyImmediate(lightSprite);
        if (lightTexture) DestroyImmediate(lightTexture);
    }
}
