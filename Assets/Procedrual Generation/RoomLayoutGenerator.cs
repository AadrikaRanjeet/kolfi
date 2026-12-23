
using System.Collections.Generic;
using UnityEngine;

public class RoomLayoutGenerator : MonoBehaviour
{
    [Header("Platform Settings")]
    [SerializeField] private int minPlatformWidth = 3;
    [SerializeField] private int maxPlatformWidth = 5;

    [SerializeField] private int minPlatforms = 10;
    [SerializeField] private int maxPlatforms = 12;

    private System.Random random;

    private int roomWidth;
    private int roomHeight;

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

    // Creates the ground platform.
    public PlatformData GenerateGroundPlatform()
    {
        int minWidth = Mathf.Clamp(minPlatformWidth, 1, roomWidth);
        int maxWidth = Mathf.Clamp(maxPlatformWidth, minWidth, roomWidth);

        int width = random.Next(minWidth, maxWidth + 1);

        int x = (roomWidth - width) / 2;

        return new PlatformData(x, 0, width);
    }

    public List<PlatformData> GenerateVerticalClimb()
    {
        List<PlatformData> platforms = new List<PlatformData>();

        int currentY = 2;

        int platformCount = random.Next(
            minPlatforms,
            maxPlatforms + 1
        );

        // Limit platforms according to available room height.
        platformCount = Mathf.Min(
            platformCount,
            roomHeight - currentY
        );

        for (int i = 0; i < platformCount; i++)
        {
            int minWidth = Mathf.Clamp(minPlatformWidth, 1, roomWidth);
            int maxWidth = Mathf.Clamp(maxPlatformWidth, minWidth, roomWidth);

            int width = random.Next(minWidth, maxWidth + 1);

            int maxX = roomWidth - width;

            int x = maxX >= 1
                ? random.Next(1, maxX + 1)
                : 0;

            platforms.Add(new PlatformData(x, currentY, width));

            currentY += 1;
        }

        return platforms;
    }
}
