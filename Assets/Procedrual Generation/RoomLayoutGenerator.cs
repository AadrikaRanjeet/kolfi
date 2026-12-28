using System;
using System.Collections.Generic;
using UnityEngine;

public class RoomLayoutGenerator : MonoBehaviour
{
    [Header("Room Size (set by RoomGenerator)")]
    [SerializeField] private int roomWidth = 26;
    [SerializeField] private int roomHeight = 14;

    [Header("Player Jump Config (for reachability)")]
    [Tooltip("Maximum vertical tiles the player can jump up from a standing platform. " +
             "Archer.cs applies an upward impulse, so tune this to match that jump's real height.")]
    [SerializeField] private float maxJumpHeightTiles = 3.5f;
    [Tooltip("Maximum horizontal tiles the player can cover while airborne during a jump " +
             "(walkSpeed * time in the air).")]
    [SerializeField] private float maxJumpHorizontalTiles = 3f;

    [Header("Platform Size")]
    [SerializeField] private int minPlatformWidth = 2;
    [SerializeField] private int maxPlatformWidth = 5;

    [Header("Placement Constraints")]
    [Tooltip("Empty rows kept above the floor for player movement.")]
    [SerializeField] private int bottomMargin = 2;
    [Tooltip("Empty rows kept below the ceiling for player headroom.")]
    [SerializeField] private int topMargin = 2;
    [Tooltip("Minimum horizontal gap between platforms on the same row.")]
    [SerializeField] private int minSameRowGap = 2;
    [Tooltip("Minimum horizontal gap between platforms within 2 rows of each other. " +
             "Prevents straight vertical stacking and overlapping platforms.")]
    [SerializeField] private int minNearRowGap = 1;
    [SerializeField] private int placementAttempts = 40;

    [Header("Style Selection")]
    [Tooltip("Force one style for testing. When false, one of the two styles is picked randomly per room.")]
    [SerializeField] private bool forceLayoutStyle = false;
    [SerializeField] private LayoutStyle testStyle = LayoutStyle.TacticalMultiLevelArena;

    private System.Random random;
    private LayoutStyle currentStyle;
    private PlatformData ground;

    public enum LayoutStyle
    {
        TacticalMultiLevelArena,
        HybridCombatArena
    }

    // Integer coordinates relative to the room interior:
    // x in [0, roomWidth - 1], y in [0, roomHeight - 1], width in tiles.
    public struct PlatformData
    {
        public int x;
        public int y;
        public int width;

        public PlatformData(int x, int y, int width)
        {
            this.x = x;
            this.y = y;
            this.width = width;
        }
    }

    public void SetSeed(int seed)
    {
        random = new System.Random(seed);
    }

    public void SetRoomSize(int width, int height)
    {
        roomWidth = width;
        roomHeight = height;
    }

    public string GetLayoutStyleName()
    {
        return currentStyle.ToString();
    }

    private int MinPlatformY { get { return Mathf.Max(0, bottomMargin); } }
    private int MaxPlatformY { get { return Mathf.Max(MinPlatformY, roomHeight - 1 - topMargin); } }

    //----------------------------------------------------------------------------
    // Entry point: chooses a style and builds a reachable, non-stacked platform set.
    // 'ground' is the virtual full-width floor at interior y = -1.
    //----------------------------------------------------------------------------
    public List<PlatformData> GenerateFloatingPlatforms(PlatformData ground)
    {
        if (roomWidth <= 0 || roomHeight <= 0 || random == null)
        {
            Debug.LogError("Room size or seed is not initialized. Call SetRoomSize and SetSeed first.");
            return new List<PlatformData>();
        }

        // 'ground' is the virtual full-width floor at interior y = -1, passed by RoomGenerator.
        this.ground = ground.width > 0 ? ground : new PlatformData(0, -1, roomWidth);
        currentStyle = forceLayoutStyle ? testStyle : (LayoutStyle)random.Next(0, 2);

        List<PlatformData> platforms = currentStyle == LayoutStyle.TacticalMultiLevelArena
            ? GenerateTacticalMultiLevelArena()
            : GenerateHybridCombatArena();

        ValidateReachability(platforms);
        return platforms;
    }

    //----------------------------------------------------------------------------
    // Layout B – Tactical Multi-Level Arena
    // Platforms at varied heights and horizontal positions across left/center/right
    // lanes. Lanes alternate between tiers and every platform is placed relative to
    // an already-reachable lower platform, avoiding staircases and dead ends.
    //----------------------------------------------------------------------------
    private List<PlatformData> GenerateTacticalMultiLevelArena()
    {
        List<PlatformData> platforms = new List<PlatformData>();

        int targetCount = random.Next(5, 9); // 5–8 platforms
        int maxVerticalStep = Mathf.Max(1, Mathf.FloorToInt(maxJumpHeightTiles));

        // Build distinct tiers spaced within jump height of the one below.
        List<int> tiers = new List<int>();
        int y = MinPlatformY;
        while (y <= MaxPlatformY && tiers.Count < 5)
        {
            tiers.Add(y);
            y += random.Next(2, maxVerticalStep + 1);
        }

        int laneWidth = Mathf.Max(1, roomWidth / 3);
        int[] laneStarts = { 0, laneWidth, laneWidth * 2 };
        int prevLane = -1;

        foreach (int tierY in tiers)
        {
            if (platforms.Count >= targetCount) break;

            // Pick a lane different from the previous tier to break straight stacks.
            int lane;
            int attempts = 0;
            do
            {
                lane = random.Next(0, 3);
                attempts++;
            } while (lane == prevLane && attempts < 4);

            int laneMin = laneStarts[lane];
            int laneMax = (lane == 2) ? roomWidth : laneStarts[lane] + laneWidth;

            PlatformData placed;
            if (TryPlacePlatform(tierY, laneMin, laneMax, platforms, out placed))
            {
                platforms.Add(placed);
                prevLane = lane;
            }

            // Occasionally add a second platform on the same tier in a different lane
            // for extra shooting angles, keeping the center reasonably open.
            if (platforms.Count < targetCount && random.NextDouble() < 0.45)
            {
                int secondLane = (lane + random.Next(1, 3)) % 3;
                int secondMin = laneStarts[secondLane];
                int secondMax = (secondLane == 2) ? roomWidth : laneStarts[secondLane] + laneWidth;

                if (TryPlacePlatform(tierY, secondMin, secondMax, platforms, out placed))
                {
                    platforms.Add(placed);
                }
            }
        }

        return platforms;
    }

    //----------------------------------------------------------------------------
    // Layout C – Hybrid Combat Arena
    // Open central combat lane; platforms only on the left and right flanks at
    // varied heights. Each side forms a reachable, staggered chain so elevated
    // perches are usable without turning the room into a staircase.
    //----------------------------------------------------------------------------
    private List<PlatformData> GenerateHybridCombatArena()
    {
        List<PlatformData> platforms = new List<PlatformData>();

        int targetCount = random.Next(4, 8); // 4–7 platforms
        int maxVerticalStep = Mathf.Max(1, Mathf.FloorToInt(maxJumpHeightTiles));

        // Central 36% of the room stays completely free of floating platforms.
        int leftZoneMax = Mathf.FloorToInt(roomWidth * 0.32f);
        int rightZoneMin = Mathf.CeilToInt(roomWidth * 0.68f);

        // Start one low platform on each side (both reachable from the floor).
        int firstSide = random.Next(0, 2);
        for (int i = 0; i < 2 && platforms.Count < targetCount; i++)
        {
            bool leftSide = ((firstSide + i) % 2 == 0);
            int zoneMin = leftSide ? 0 : rightZoneMin;
            int zoneMax = leftSide ? leftZoneMax : roomWidth;

            PlatformData placed;
            if (TryPlacePlatform(MinPlatformY, zoneMin, zoneMax, platforms, out placed))
            {
                platforms.Add(placed);
            }
        }

        // Add staggered elevated platforms, alternating sides.
        int side = 1 - firstSide;
        int consecutiveFailures = 0;
        while (platforms.Count < targetCount && consecutiveFailures < 2)
        {
            bool leftSide = (side == 0);
            int zoneMin = leftSide ? 0 : rightZoneMin;
            int zoneMax = leftSide ? leftZoneMax : roomWidth;

            // Find the highest platform on this side to climb from.
            int anchorY = MinPlatformY;
            for (int i = 0; i < platforms.Count; i++)
            {
                if (IsInSideZone(platforms[i], zoneMin, zoneMax) && platforms[i].y > anchorY)
                {
                    anchorY = platforms[i].y;
                }
            }

            int nextY = anchorY + random.Next(2, maxVerticalStep + 1);
            PlatformData placed = default;
            bool success = nextY <= MaxPlatformY &&
                           TryPlacePlatform(nextY, zoneMin, zoneMax, platforms, out placed);

            if (!success)
            {
                // Side is too high or crowded; try a lower perch in the same zone.
                int fallbackY = Mathf.Clamp(anchorY - 1, MinPlatformY, MaxPlatformY);
                success = TryPlacePlatform(fallbackY, zoneMin, zoneMax, platforms, out placed);
            }

            if (success)
            {
                platforms.Add(placed);
                consecutiveFailures = 0;
            }
            else
            {
                consecutiveFailures++;
            }

            side = 1 - side;
        }

        return platforms;
    }

    private bool IsInSideZone(PlatformData p, int zoneMin, int zoneMax)
    {
        return p.x >= zoneMin && p.x + p.width <= zoneMax;
    }

    //----------------------------------------------------------------------------
    // Constructive placement: choose a reachable anchor first, then pick an x
    // inside that anchor's jump envelope and the desired zone. This guarantees
    // reachability by construction rather than by post-hoc repair.
    //----------------------------------------------------------------------------
    private bool TryPlacePlatform(
        int y,
        int zoneMinX,
        int zoneMaxX,
        List<PlatformData> placed,
        out PlatformData result)
    {
        result = default;

        if (y < MinPlatformY || y > MaxPlatformY)
        {
            return false;
        }

        List<PlatformData> anchors = new List<PlatformData>(placed) { ground };
        int maxHorizontal = Mathf.FloorToInt(maxJumpHorizontalTiles);

        for (int attempt = 0; attempt < placementAttempts; attempt++)
        {
            int width = RandomWidth();

            int zoneLow = Mathf.Max(0, zoneMinX);
            int zoneHigh = Mathf.Min(roomWidth - width, zoneMaxX - width);
            if (zoneHigh < zoneLow) continue;

            PlatformData anchor = anchors[random.Next(anchors.Count)];

            // Land anywhere from maxHorizontal tiles left to maxHorizontal tiles
            // right of the anchor's span.
            int reachLow = anchor.x - width + 1 - maxHorizontal;
            int reachHigh = anchor.x + anchor.width - 1 + maxHorizontal;

            int low = Mathf.Max(zoneLow, reachLow);
            int high = Mathf.Min(zoneHigh, reachHigh);
            if (high < low) continue;

            int x = random.Next(low, high + 1);
            PlatformData candidate = new PlatformData(x, y, width);

            if (!IsInsideInterior(candidate)) continue;
            if (!IsReachableFromAny(candidate, anchors)) continue;
            if (HasUnwantedOverlap(candidate, placed)) continue;

            result = candidate;
            return true;
        }

        return false;
    }

    private int RandomWidth()
    {
        int minWidth = Mathf.Clamp(minPlatformWidth, 1, roomWidth);
        int maxWidth = Mathf.Clamp(maxPlatformWidth, minWidth, roomWidth);
        return random.Next(minWidth, maxWidth + 1);
    }

    private bool IsInsideInterior(PlatformData p)
    {
        return p.x >= 0 && p.x + p.width <= roomWidth &&
               p.y >= 0 && p.y < roomHeight;
    }

    private bool IsReachableFrom(PlatformData from, PlatformData to)
    {
        float verticalDelta = to.y - from.y;
        if (verticalDelta <= 0 || verticalDelta > maxJumpHeightTiles)
        {
            return false;
        }

        return HorizontalGap(from, to) <= maxJumpHorizontalTiles;
    }

    private bool IsReachableFromAny(PlatformData candidate, List<PlatformData> sources)
    {
        for (int i = 0; i < sources.Count; i++)
        {
            if (IsReachableFrom(sources[i], candidate))
            {
                return true;
            }
        }
        return false;
    }

    private static int HorizontalGap(PlatformData a, PlatformData b)
    {
        int aRight = a.x + a.width;
        int bRight = b.x + b.width;

        if (b.x >= aRight) return b.x - aRight;
        if (a.x >= bRight) return a.x - bRight;
        return 0; // overlapping or touching horizontally
    }

    private bool HasUnwantedOverlap(PlatformData candidate, List<PlatformData> placed)
    {
        foreach (var other in placed)
        {
            int dy = Mathf.Abs(candidate.y - other.y);

            if (dy == 0)
            {
                if (HorizontalGap(candidate, other) < minSameRowGap)
                {
                    return true;
                }
            }
            else if (dy <= 2)
            {
                // No overlapping/touching spans on nearby rows and no straight
                // vertical column: the player must shift sideways to climb.
                if (HorizontalGap(candidate, other) < minNearRowGap)
                {
                    return true;
                }

                float centreA = candidate.x + candidate.width * 0.5f;
                float centreB = other.x + other.width * 0.5f;
                if (Mathf.Abs(centreA - centreB) < 1f)
                {
                    return true;
                }
            }
        }
        return false;
    }

    // Safety net: flood-fill from the floor to confirm every platform is reachable.
    private void ValidateReachability(List<PlatformData> platforms)
    {
        if (platforms == null || platforms.Count == 0) return;

        List<PlatformData> reachable = new List<PlatformData> { ground };
        List<PlatformData> remaining = new List<PlatformData>(platforms);

        bool progress = true;
        while (progress && remaining.Count > 0)
        {
            progress = false;
            for (int i = remaining.Count - 1; i >= 0; i--)
            {
                if (IsReachableFromAny(remaining[i], reachable))
                {
                    reachable.Add(remaining[i]);
                    remaining.RemoveAt(i);
                    progress = true;
                }
            }
        }

        foreach (var p in remaining)
        {
            Debug.LogWarning(
                $"[RoomLayoutGenerator] Unreachable platform at x={p.x}, y={p.y}, width={p.width} " +
                $"({currentStyle}). Check maxJumpHeightTiles / maxJumpHorizontalTiles."
            );
        }
    }
}
