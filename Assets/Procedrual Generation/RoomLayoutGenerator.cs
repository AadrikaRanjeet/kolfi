using System;
using System.Collections.Generic;
using UnityEngine;

public class RoomLayoutGenerator : MonoBehaviour
{
    [Header("Room Size (set by RoomGenerator)")]
    [SerializeField] private int roomWidth = 26;
    [SerializeField] private int roomHeight = 14;

    [Header("Player Jump Config (for reachability)")]
    [Tooltip("Maximum vertical tiles the player can jump up from a standing platform.")]
    [SerializeField] private float maxJumpHeightTiles = 3.5f;
    [Tooltip("Maximum horizontal tiles the player can cover while airborne during a jump.")]
    [SerializeField] private float maxJumpHorizontalTiles = 3f;
    [Tooltip("Maximum safe fall distance in tiles before the player needs a platform below.")]
    [SerializeField] private float maxSafeFallTiles = 5f;

    [Header("Platform Size")]
    [SerializeField] private int minPlatformWidth = 2;
    [SerializeField] private int maxPlatformWidth = 5;

    [Header("Layout Selection (for individual testing)")]
    [Tooltip("When enabled, forces a single layout style for testing instead of random selection.")]
    [SerializeField] private bool forceLayoutStyle = false;
    [SerializeField] private LayoutStyle testStyle = LayoutStyle.MobileCombatArena;

    private System.Random random;

    public enum LayoutStyle
    {
        MobileCombatArena,
        TacticalMultiLevelArena,
        HybridCombatArena
    }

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
        return forceLayoutStyle ? testStyle.ToString() : LayoutStyle.MobileCombatArena.ToString();
    }

    // Creates the ground platform at y = 0.
    public PlatformData GenerateGroundPlatform()
    {
        int minWidth = Mathf.Clamp(minPlatformWidth, 1, roomWidth);
        int maxWidth = Mathf.Clamp(maxPlatformWidth, minWidth, roomWidth);

        int width = random.Next(minWidth, maxWidth + 1);
        int x = (roomWidth - width) / 2;

        return new PlatformData(x, 0, width);
    }

    //----------------------------------------------------------------------------
    // Layout entry point – picks the active style.
    //----------------------------------------------------------------------------
    public List<PlatformData> GenerateFloatingPlatforms(PlatformData ground)
    {
        if (roomWidth <= 0 || roomHeight <= 0 || random == null)
        {
            Debug.LogError("Room size or random seed is not initialized. Call SetRoomSize and SetSeed first.");
            return new List<PlatformData>();
        }

        if (forceLayoutStyle)
        {
            return GenerateStyle(ground, testStyle);
        }

        // Random style selection will be added after each layout is tested individually.
        return GenerateStyle(ground, LayoutStyle.MobileCombatArena);
    }

    private List<PlatformData> GenerateStyle(PlatformData ground, LayoutStyle style)
    {
        switch (style)
        {
            case LayoutStyle.MobileCombatArena:
                return GenerateMobileCombatArena(ground);
            case LayoutStyle.TacticalMultiLevelArena:
                return GenerateTacticalMultiLevelArena(ground);
            case LayoutStyle.HybridCombatArena:
                return GenerateHybridCombatArena(ground);
            default:
                return GenerateMobileCombatArena(ground);
        }
    }

    //----------------------------------------------------------------------------
    // Layout A – Mobile Combat Arena
    // Wide open ground, platforms only near left/right sides at low height.
    // Center remains completely open for dodging and ranged combat.
    //----------------------------------------------------------------------------
    private List<PlatformData> GenerateMobileCombatArena(PlatformData ground)
    {
        List<PlatformData> platforms = new List<PlatformData>();

        int platformCount = random.Next(2, 5); // 2–4 floating platforms

        // Define side zones (kept narrow so the center stays open).
        int leftZoneMaxX = roomWidth / 4;           // left quarter
        int rightZoneMinX = roomWidth - roomWidth / 4; // right quarter

        int platformWidth;
        int x;
        int y;

        for (int i = 0; i < platformCount; i++)
        {
            platformWidth = random.Next(
                Mathf.Clamp(minPlatformWidth, 1, roomWidth),
                Mathf.Clamp(maxPlatformWidth, Mathf.Clamp(minPlatformWidth, 1, roomWidth), roomWidth) + 1
            );

            // Alternate between left and right zones to avoid repetition.
            bool leftSide = (i % 2 == 0);

            int zoneMinX = leftSide ? 0 : rightZoneMinX;
            int zoneMaxX = leftSide ? leftZoneMaxX : roomWidth - platformWidth;

            // Clamp zone to valid placement range.
            zoneMinX = Mathf.Max(0, zoneMinX);
            zoneMaxX = Mathf.Min(zoneMaxX, roomWidth - platformWidth);

            if (zoneMaxX < zoneMinX)
            {
                // Zone too narrow for this width; place anywhere valid on that side.
                x = leftSide ? 0 : Mathf.Max(rightZoneMinX, roomWidth - platformWidth);
                x = Mathf.Clamp(x, 0, roomWidth - platformWidth);
            }
            else
            {
                x = random.Next(zoneMinX, zoneMaxX + 1);
            }

            // Low height: first platform reachable from ground, subsequent ones nearby.
            y = (i == 0) ? 2 : random.Next(2, 4);

            // Strict bounds check.
            if (x < 0 || x + platformWidth > roomWidth || y < 0 || y >= roomHeight)
            {
                Debug.LogWarning($"[MobileCombatArena] Skipping out-of-bounds platform x={x}, y={y}, w={platformWidth}");
                continue;
            }

            platforms.Add(new PlatformData(x, y, platformWidth));
        }

        ValidateReachability(ground, platforms);
        return platforms;
    }

    //----------------------------------------------------------------------------
    // Layout B – Tactical Multi-Level Arena
    // Platforms distributed across 3–5 heights using left/center/right lanes.
    // Lanes alternate between consecutive heights to avoid straight staircases.
    //----------------------------------------------------------------------------
    private List<PlatformData> GenerateTacticalMultiLevelArena(PlatformData ground)
    {
        List<PlatformData> platforms = new List<PlatformData>();

        int platformCount = random.Next(5, 9); // 5–8 floating platforms
        int heightCount = random.Next(3, 5);   // 3–5 distinct vertical levels

        // Lane divisions.
        int laneWidth = roomWidth / 3;
        int[] laneStarts = { 0, laneWidth, laneWidth * 2 };

        // Choose distinct heights sorted ascending.
        List<int> heights = new List<int>();
        int availableHeightStart = 3;
        int availableHeightEnd = roomHeight - 2; // leave top margin

        if (availableHeightEnd > availableHeightStart)
        {
            HashSet<int> pickedHeights = new HashSet<int>();
            while (pickedHeights.Count < heightCount && pickedHeights.Count < (availableHeightEnd - availableHeightStart + 1))
            {
                int h = random.Next(availableHeightStart, availableHeightEnd + 1);
                pickedHeights.Add(h);
            }
            heights.AddRange(pickedHeights);
            heights.Sort();
        }

        if (heights.Count == 0)
        {
            ValidateReachability(ground, platforms);
            return platforms;
        }

        int prevLane = -1;
        int platformIndex = 0;

        foreach (int y in heights)
        {
            if (platformIndex >= platformCount) break;

            // Pick a lane different from the previous one to break staircase patterns.
            int lane;
            do
            {
                lane = random.Next(0, 3);
            } while (lane == prevLane && random.Next(0, 2) == 0); // 50% chance to force lane change

            int laneMinX = laneStarts[lane];
            int laneMaxX = (lane == 2) ? roomWidth : laneStarts[lane] + laneWidth;

            int safeMinWidth = Mathf.Clamp(minPlatformWidth, 1, roomWidth);
            int safeMaxWidth = Mathf.Clamp(maxPlatformWidth, safeMinWidth, roomWidth);
            int platformWidth = random.Next(safeMinWidth, safeMaxWidth + 1);

            // Find an x within the lane that fits the width and stays in bounds.
            int placeMinX = Mathf.Max(laneMinX, 0);
            int placeMaxX = Mathf.Min(laneMaxX - platformWidth, roomWidth - platformWidth);
            int x;

            if (placeMaxX < placeMinX)
            {
                // Lane too narrow; clamp to nearest valid spot.
                x = Mathf.Clamp(laneMinX, 0, roomWidth - platformWidth);
            }
            else
            {
                x = random.Next(placeMinX, placeMaxX + 1);
            }

            // Bounds check.
            if (x < 0 || x + platformWidth > roomWidth || y < 0 || y >= roomHeight)
            {
                Debug.LogWarning($"[TacticalMultiLevelArena] Skipping out-of-bounds platform x={x}, y={y}, w={platformWidth}");
                continue;
            }

            platforms.Add(new PlatformData(x, y, platformWidth));

            prevLane = lane;
            platformIndex++;
        }

        ValidateReachability(ground, platforms);
        return platforms;
    }

    //----------------------------------------------------------------------------
    // Layout C – Hybrid Combat Arena
    // Wide open ground center.
    // Low side platforms near edges (y=2–4).
    // Elevated side platforms (y=6–9) connected to lower side platforms.
    // Center remains open horizontally and vertically.
    //----------------------------------------------------------------------------
    private List<PlatformData> GenerateHybridCombatArena(PlatformData ground)
    {
        List<PlatformData> platforms = new List<PlatformData>();

        int lowPlatformCount = random.Next(2, 4);    // 2–3 low side platforms
        int highPlatformCount = random.Next(2, 4);   // 2–3 elevated side platforms

        int centerMinX = roomWidth / 4;
        int centerMaxX = roomWidth - roomWidth / 4;

        int lowYMin = 2;
        int lowYMax = 4;
        int highYMin = 6;
        int highYMax = Mathf.Max(highYMin, Mathf.Min(9, roomHeight - 2));

        // ---- Low side platforms ----
        for (int i = 0; i < lowPlatformCount; i++)
        {
            int safeMinWidth = Mathf.Clamp(minPlatformWidth, 1, roomWidth);
            int safeMaxWidth = Mathf.Clamp(maxPlatformWidth, safeMinWidth, roomWidth);
            int platformWidth = random.Next(safeMinWidth, safeMaxWidth + 1);

            bool leftSide = (i % 2 == 0);
            int zoneMinX = leftSide ? 0 : centerMaxX;
            int zoneMaxX = leftSide ? centerMinX : roomWidth - platformWidth;

            zoneMinX = Mathf.Max(0, zoneMinX);
            zoneMaxX = Mathf.Min(zoneMaxX, roomWidth - platformWidth);

            int x;
            if (zoneMaxX < zoneMinX)
            {
                x = Mathf.Clamp(zoneMinX, 0, roomWidth - platformWidth);
            }
            else
            {
                x = random.Next(zoneMinX, zoneMaxX + 1);
            }

            int y = random.Next(lowYMin, lowYMax + 1);

            if (x < 0 || x + platformWidth > roomWidth || y < 0 || y >= roomHeight)
            {
                Debug.LogWarning($"[HybridCombatArena] Skipping out-of-bounds low platform x={x}, y={y}, w={platformWidth}");
                continue;
            }

            platforms.Add(new PlatformData(x, y, platformWidth));
        }

        // ---- Elevated side platforms ----
        // Each elevated platform is placed near a lower side platform so it is reachable.
        for (int i = 0; i < highPlatformCount; i++)
        {
            int safeMinWidth = Mathf.Clamp(minPlatformWidth, 1, roomWidth);
            int safeMaxWidth = Mathf.Clamp(maxPlatformWidth, safeMinWidth, roomWidth);
            int platformWidth = random.Next(safeMinWidth, safeMaxWidth + 1);

            // Pick a random lower platform on a side to anchor reachability.
            PlatformData anchor = default;
            bool hasAnchor = false;
            for (int j = platforms.Count - 1; j >= 0; j--)
            {
                if (platforms[j].y < highYMin && (platforms[j].x < centerMinX || platforms[j].x + platforms[j].width > centerMaxX))
                {
                    anchor = platforms[j];
                    hasAnchor = true;
                    break;
                }
            }

            bool leftSide = hasAnchor ? anchor.x < roomWidth / 2 : (i % 2 == 0);
            int zoneMinX = leftSide ? 0 : centerMaxX;
            int zoneMaxX = leftSide ? centerMinX : roomWidth - platformWidth;

            zoneMinX = Mathf.Max(0, zoneMinX);
            zoneMaxX = Mathf.Min(zoneMaxX, roomWidth - platformWidth);

            int x;
            if (zoneMaxX < zoneMinX)
            {
                x = Mathf.Clamp(zoneMinX, 0, roomWidth - platformWidth);
            }
            else
            {
                x = random.Next(zoneMinX, zoneMaxX + 1);
            }

            int y = random.Next(highYMin, highYMax + 1);

            if (x < 0 || x + platformWidth > roomWidth || y < 0 || y >= roomHeight)
            {
                Debug.LogWarning($"[HybridCombatArena] Skipping out-of-bounds high platform x={x}, y={y}, w={platformWidth}");
                continue;
            }

            platforms.Add(new PlatformData(x, y, platformWidth));
        }

        ValidateReachability(ground, platforms);
        return platforms;
    }

    //----------------------------------------------------------------------------
    // Reachability validation based on actual player jump mechanics.
    //----------------------------------------------------------------------------
    private void ValidateReachability(PlatformData ground, List<PlatformData> platforms)
    {
        if (platforms == null || platforms.Count == 0) return;

        // Sort by height so we check from bottom to top.
        var sorted = new List<PlatformData>(platforms);
        sorted.Sort((a, b) => a.y.CompareTo(b.y));

        // Track the best (highest reachable) platform so far, starting from ground.
        PlatformData previousReachable = ground;

        foreach (var platform in sorted)
        {
            bool reachable = IsReachableFrom(previousReachable, platform);

            if (!reachable)
            {
                Debug.LogWarning(
                    $"[RoomLayoutGenerator] Potentially unreachable platform at " +
                    $"x={platform.x}, y={platform.y}, width={platform.width} " +
                    $"(previous reachable: x={previousReachable.x}, y={previousReachable.y})"
                );
            }
            else
            {
                previousReachable = platform;
            }
        }
    }

    private bool IsReachableFrom(PlatformData from, PlatformData to)
    {
        int verticalDelta = to.y - from.y;

        // Must be above the source platform (jumping up).
        if (verticalDelta <= 0 || verticalDelta > maxJumpHeightTiles)
        {
            return false;
        }

        // Horizontal gap between the closest edges of the two spans.
        int fromRight = from.x + from.width;
        int toRight = to.x + to.width;

        int gap;
        if (to.x >= fromRight)
        {
            gap = to.x - fromRight; // to is to the right of from
        }
        else if (from.x >= toRight)
        {
            gap = from.x - toRight; // from is to the right of to
        }
        else
        {
            gap = 0; // horizontal overlap
        }

        return gap <= maxJumpHorizontalTiles;
    }
}
