//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.Tilemaps;

//public class RoomGenerator : MonoBehaviour
//{
//    [Header("Room Settings")]
//    [SerializeField] private int roomWidth = 26;
//    [SerializeField] private int roomHeight = 14;
//    [SerializeField] private float cellSize = 1f;
//    [Tooltip("When a Tilemap is assigned, derive room width/height from its interior cells " +
//             "(Tilemap bounds minus the 1-tile border).")]
//    [SerializeField] private bool syncRoomSizeToTilemap = true;

//    [Header("Tilemap Boundary")]
//    [Tooltip("Existing Tilemap that paints the room floor, ceiling and walls. " +
//             "In test.unity this is the 'room boundary' child of 'Grid'.")]
//    [SerializeField] private Tilemap roomTilemap;
//    [Tooltip("If the Tilemap is missing or incomplete, generate only the missing walls, " +
//             "floor or ceiling pieces so the room stays enclosed.")]
//    [SerializeField] private bool generateMissingBoundary = true;

//    [Header("Platform Settings")]
//    [SerializeField] private GameObject platformPrefab;
//    [Tooltip("Optional prefab for generated boundary pieces. Uses platformPrefab if unset.")]
//    [SerializeField] private GameObject boundaryPrefab;

//    [Header("Generation")]
//    [SerializeField] private int seed = 0;
//    [SerializeField] private RoomLayoutGenerator layoutGenerator;

//    private Transform generatedRoot;
//    private Vector3Int interiorMinCell;
//    private Vector2 gridCellSize;
//    private Vector3 interiorWorldMin;
//    private bool tilemapProvidesBoundary;

//    private void Start()
//    {
//        GenerateRoom();
//    }

//    public void GenerateRoom()
//    {
//        if (platformPrefab == null)
//        {
//            Debug.LogError("Platform Prefab is missing!");
//            return;
//        }

//        if (layoutGenerator == null)
//        {
//            Debug.LogError("Layout Generator is missing!");
//            return;
//        }

//        ClearRoom();
//        ResolveRoomFromTilemap();

//        int currentSeed = seed == 0
//            ? UnityEngine.Random.Range(1, int.MaxValue)
//            : seed;

//        layoutGenerator.SetSeed(currentSeed);
//        layoutGenerator.SetRoomSize(roomWidth, roomHeight);

//        // Use the existing Tilemap border where possible; never duplicate its floor.
//        GenerateMissingBoundary();

//        // The floor (Tilemap or generated) is the walking surface at interior y = -1.
//        // Pass it as a virtual ground so the layout generator can build reachable chains.
//        var virtualGround = new RoomLayoutGenerator.PlatformData(0, -1, roomWidth);
//        List<RoomLayoutGenerator.PlatformData> platforms =
//            layoutGenerator.GenerateFloatingPlatforms(virtualGround);

//        foreach (var platformData in platforms)
//        {
//            PlacePlatform(platformData.x, platformData.y, platformData.width);
//        }

//        Debug.Log(
//            $"Room generated! Seed: {currentSeed}, " +
//            $"Style: {layoutGenerator.GetLayoutStyleName()}, " +
//            $"Interior: {roomWidth}x{roomHeight}, " +
//            $"TilemapBoundary: {tilemapProvidesBoundary}, " +
//            $"Floating Platforms: {platforms.Count}"
//        );
//    }

//    //----------------------------------------------------------------------------
//    // Coordinate mapping: reads the real Tilemap/Grid rather than assuming (0,0).
//    //----------------------------------------------------------------------------
//    private void ResolveRoomFromTilemap()
//    {
//        gridCellSize = new Vector2(cellSize, cellSize);
//        interiorMinCell = new Vector3Int(-1, -1, 0);
//        tilemapProvidesBoundary = false;

//        if (roomTilemap != null)
//        {
//            BoundsInt bounds = roomTilemap.cellBounds;
//            if (bounds.size.x > 2 && bounds.size.y > 2)
//            {
//                interiorMinCell = new Vector3Int(bounds.min.x + 1, bounds.min.y + 1, 0);

//                if (roomTilemap.layoutGrid != null)
//                {
//                    Vector3 gridCell = roomTilemap.layoutGrid.cellSize;
//                    gridCellSize = new Vector2(
//                        Mathf.Abs(gridCell.x) > 0f ? gridCell.x : cellSize,
//                        Mathf.Abs(gridCell.y) > 0f ? gridCell.y : cellSize
//                    );
//                }

//                int interiorWidth = bounds.size.x - 2;
//                int interiorHeight = bounds.size.y - 2;

//                if (syncRoomSizeToTilemap)
//                {
//                    roomWidth = interiorWidth;
//                    roomHeight = interiorHeight;
//                }
//                else if (roomWidth != interiorWidth || roomHeight != interiorHeight)
//                {
//                    Debug.LogWarning(
//                        $"[RoomGenerator] Tilemap interior is {interiorWidth}x{interiorHeight}, " +
//                        $"but Inspector room size is {roomWidth}x{roomHeight}. " +
//                        "Enable syncRoomSizeToTilemap or match the values."
//                    );
//                }

//                // World position of the lower-left corner of interior cell (0, 0).
//                Vector3 firstInteriorCentre = roomTilemap.GetCellCenterWorld(interiorMinCell);
//                interiorWorldMin = firstInteriorCentre -
//                    new Vector3(gridCellSize.x * 0.5f, gridCellSize.y * 0.5f, 0f);

//                tilemapProvidesBoundary = TilemapHasFullBorder(bounds);
//                return;
//            }

//            Debug.LogWarning(
//                "[RoomGenerator] Assigned Tilemap has no complete border; " +
//                "generating boundary strips instead."
//            );
//        }

//        // No Tilemap: outer wall occupies cell (-1, -1), so interior (0, 0) starts
//        // one cell inside transform.position.
//        interiorWorldMin = transform.position +
//            new Vector3(gridCellSize.x, gridCellSize.y, 0f);
//    }

//    private bool TilemapHasFullBorder(BoundsInt bounds)
//    {
//        for (int x = bounds.min.x; x < bounds.max.x; x++)
//        {
//            if (roomTilemap.GetTile(new Vector3Int(x, bounds.min.y, 0)) == null) return false;
//            if (roomTilemap.GetTile(new Vector3Int(x, bounds.max.y - 1, 0)) == null) return false;
//        }

//        for (int y = bounds.min.y; y < bounds.max.y; y++)
//        {
//            if (roomTilemap.GetTile(new Vector3Int(bounds.min.x, y, 0)) == null) return false;
//            if (roomTilemap.GetTile(new Vector3Int(bounds.max.x - 1, y, 0)) == null) return false;
//        }

//        return true;
//    }

//    private bool TilemapHasRow(int interiorY)
//    {
//        if (roomTilemap == null) return false;
//        int cellY = interiorMinCell.y + interiorY;
//        for (int x = 0; x < roomWidth; x++)
//        {
//            if (roomTilemap.GetTile(new Vector3Int(interiorMinCell.x + x, cellY, 0)) == null)
//            {
//                return false;
//            }
//        }
//        return true;
//    }

//    private bool TilemapHasColumn(int interiorX)
//    {
//        if (roomTilemap == null) return false;
//        int cellX = interiorMinCell.x + interiorX;
//        for (int y = 0; y < roomHeight; y++)
//        {
//            if (roomTilemap.GetTile(new Vector3Int(cellX, interiorMinCell.y + y, 0)) == null)
//            {
//                return false;
//            }
//        }
//        return true;
//    }

//    //----------------------------------------------------------------------------
//    // Enclosed boundary: only adds pieces the Tilemap does not already provide.
//    // Interior cells are [0, roomWidth - 1] x [0, roomHeight - 1];
//    // border sits at x = -1 / roomWidth and y = -1 / roomHeight.
//    //----------------------------------------------------------------------------
//    private void GenerateMissingBoundary()
//    {
//        if (!generateMissingBoundary || tilemapProvidesBoundary)
//        {
//            return;
//        }

//        if (!TilemapHasRow(-1))
//        {
//            PlaceSpan(-1, -1, 1, 1, "Boundary_Corner_BL");
//            PlaceSpan(0, -1, roomWidth, 1, "Boundary_Floor");
//            PlaceSpan(roomWidth, -1, 1, 1, "Boundary_Corner_BR");
//        }

//        if (!TilemapHasRow(roomHeight))
//        {
//            PlaceSpan(-1, roomHeight, 1, 1, "Boundary_Corner_TL");
//            PlaceSpan(0, roomHeight, roomWidth, 1, "Boundary_Ceiling");
//            PlaceSpan(roomWidth, roomHeight, 1, 1, "Boundary_Corner_TR");
//        }

//        if (!TilemapHasColumn(-1))
//        {
//            PlaceSpan(-1, 0, 1, roomHeight, "Boundary_LeftWall");
//        }

//        if (!TilemapHasColumn(roomWidth))
//        {
//            PlaceSpan(roomWidth, 0, 1, roomHeight, "Boundary_RightWall");
//        }
//    }

//    private void PlacePlatform(int x, int y, int width)
//    {
//        // Strict interior bounds: no platform may touch the floor, ceiling or walls.
//        if (x < 0 || x + width > roomWidth || y < 0 || y >= roomHeight)
//        {
//            Debug.LogError(
//                $"Platform outside interior! x: {x}, y: {y}, width: {width}"
//            );
//            return;
//        }

//        PlaceSpan(x, y, width, 1, $"Platform_{x}_{y}", platformPrefab);
//    }

//    private void PlaceSpan(int x, int y, int width, int height, string name)
//    {
//        PlaceSpan(x, y, width, height, name, boundaryPrefab != null ? boundaryPrefab : platformPrefab);
//    }

//    private void PlaceSpan(int x, int y, int width, int height, string name, GameObject prefab)
//    {
//        // World centre of the tile span [x, x + width) x [y, y + height) in
//        // interior coordinates, derived from the real Tilemap origin / Grid size.
//        Vector3 worldCentre = interiorWorldMin + new Vector3(
//            (x + width * 0.5f) * gridCellSize.x,
//            (y + height * 0.5f) * gridCellSize.y,
//            0f
//        );

//        GameObject obj = Instantiate(prefab, generatedRoot);
//        obj.name = name;
//        obj.transform.position = worldCentre;
//        obj.transform.localScale = new Vector3(
//            width * gridCellSize.x,
//            height * gridCellSize.y,
//            1f
//        );
//    }

//    private void ClearRoom()
//    {
//        if (generatedRoot == null)
//        {
//            GameObject root = new GameObject("GeneratedRoom");
//            root.transform.SetParent(transform);
//            root.transform.localPosition = Vector3.zero;
//            root.transform.localScale = Vector3.one;
//            generatedRoot = root.transform;
//        }

//        foreach (Transform child in generatedRoot)
//        {
//            Destroy(child.gameObject);
//        }
//    }
//}
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class RoomGenerator : MonoBehaviour
{
    public Tilemap room;       // your walls, floor, ceiling
    public Tilemap platforms;  // NEW empty tilemap, same Grid
    public TileBase tile;
    public int wallThickness = 1;
    public int playerHeight = 2, jumpHeight = 4, jumpDistance = 4; // in tiles
    public int piecesPerSide = 4;

    void Start() => Generate();

    [ContextMenu("Generate")]
    public void Generate()
    {
        if (!room || !platforms || !tile || room == platforms)
        {
            Debug.LogError("Assign room, a separate platforms tilemap, and a tile.");
            return;
        }

        platforms.ClearAllTiles();
        room.CompressBounds();
        BoundsInt b = room.cellBounds;
        int left = b.xMin + wallThickness, right = b.xMax - 1 - wallThickness;
        int floor = b.yMin + wallThickness, ceil = b.yMax - 1 - wallThickness;
        int mid = (left + right) / 2;

        // standable surfaces: x = start, y = standing row, width = length
        var surfaces = new List<RectInt> { new RectInt(left, floor, right - left + 1, 1) };
        var placed = new List<RectInt>();

        for (int i = 0; i < 1000 && placed.Count < piecesPerSide; i++)
        {
            int w = Random.Range(3, 7);
            int h = Random.value < 0.25f ? 2 : 1;
            int xMax = mid - 2 - w;
            int yMax = ceil - playerHeight - h + 1;
            if (xMax < left || yMax < floor + playerHeight) continue;

            // either attached to the side wall, or floating with room to pass
            int x = Random.value < 0.3f || xMax < left + 2 ? left : Random.Range(left + 2, xMax + 1);
            int y = Random.Range(floor + playerHeight, yMax + 1);

            var piece = new RectInt(x, y, w, h);
            var padded = new RectInt(x - 2, y - playerHeight, w + 4, h + playerHeight * 2);
            if (placed.Exists(p => p.Overlaps(padded))) continue;

            var top = new RectInt(x, y + h, w, 1);
            bool reachable = surfaces.Exists(s =>
                top.y - s.y <= jumpHeight &&
                Mathf.Max(s.xMin - top.xMax, top.xMin - s.xMax) <= jumpDistance);
            if (!reachable) continue;

            placed.Add(piece);
            surfaces.Add(top);

            foreach (var c in piece.allPositionsWithin)
            {
                platforms.SetTile(new Vector3Int(c.x, c.y), tile);
                platforms.SetTile(new Vector3Int(left + right - c.x, c.y), tile); // mirror
            }
        }

        Debug.Log($"Room {right - left + 1}x{ceil - floor + 1}, pieces per side: {placed.Count}");
    }
}