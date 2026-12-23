using System.Collections.Generic;
using UnityEngine;

public class RoomGenerator : MonoBehaviour
{
    [Header("Room Settings")]
    [SerializeField] private int roomWidth = 26;
    [SerializeField] private int roomHeight = 14;
    [SerializeField] private float cellSize = 1f;

    [Header("Platform Settings")]
    [SerializeField] private GameObject platformPrefab;

    [Header("Generation")]
    [SerializeField] private int seed = 0;

    [Header("RoomLayout Generator")]
    [SerializeField] private RoomLayoutGenerator layoutGenerator;

    private Transform generatedRoot;

    private void Start()
    {
        GenerateRoom();
    }

    public void GenerateRoom()
    {
        if (platformPrefab == null)
        {
            Debug.LogError("Platform Prefab is missing!");
            return;
        }

        if (layoutGenerator == null)
        {
            Debug.LogError("Layout Generator is missing!");
            return;
        }

        ClearRoom();

        int currentSeed = seed == 0
            ? UnityEngine.Random.Range(1, int.MaxValue)
            : seed;

        layoutGenerator.SetSeed(currentSeed);
        layoutGenerator.SetRoomSize(roomWidth, roomHeight);

        // Generate ground platform.
        var ground = layoutGenerator.GenerateGroundPlatform();
        PlacePlatform(ground.x, ground.y, ground.width);

        // Generate floating platforms using the selected combat layout style.
        List<RoomLayoutGenerator.PlatformData> platforms =
            layoutGenerator.GenerateFloatingPlatforms(ground);

        foreach (var platformData in platforms)
        {
            PlacePlatform(
                platformData.x,
                platformData.y,
                platformData.width
            );
        }

        Debug.Log(
            $"Room generated! Seed: {currentSeed}, " +
            $"Style: {layoutGenerator.GetLayoutStyleName()}, " +
            $"Floating Platforms: {platforms.Count}"
        );
    }

    private void PlacePlatform(int x, int y, int width)
    {
        // Validate before creating the GameObject.
        if (x < 0 || x + width > roomWidth ||
            y < 0 || y >= roomHeight)
        {
            Debug.LogError(
                $"Platform outside grid! x: {x}, y: {y}, width: {width}"
            );
            return;
        }

        // Center the platform on its tile span. With cellSize = 1 this matches
        // Tilemap cell coordinates exactly: a platform covering tiles
        // [x, x + width) has world centre (x + width / 2, y).
        Vector3 position = transform.position +
            new Vector3(
                (x + width / 2f) * cellSize,
                y * cellSize,
                0f
            );

        GameObject platform = Instantiate(
            platformPrefab,
            position,
            Quaternion.identity,
            generatedRoot
        );

        platform.name = $"Platform_{x}_{y}";

        platform.transform.localScale = new Vector3(
            width * cellSize,
            cellSize,
            1f
        );
    }

    private void ClearRoom()
    {
        if (generatedRoot == null)
        {
            GameObject root = new GameObject("GeneratedRoom");
            root.transform.SetParent(transform);
            generatedRoot = root.transform;
        }

        foreach (Transform child in generatedRoot)
        {
            Destroy(child.gameObject);
        }
    }
}
