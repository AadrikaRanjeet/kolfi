using UnityEngine;

// Four background layers with two options for the nearest one. Press B to switch.
[ExecuteAlways]
[DefaultExecutionOrder(100)]
public class CavernParallax : MonoBehaviour
{
    public enum Option { A_Rocks, B_Water }

    public Option background = Option.A_Rocks;
    public Camera view;
    public float levelMidY = 16f;

    [Tooltip("One root per layer, far to near. Each holds three side-by-side copies.")]
    public Transform[] layers;
    [Tooltip("1 = moves with the camera (very far), 0 = fixed in the world.")]
    public float[] depth = { 1f, 0.85f, 0.65f, 0.45f, 0.45f };
    [Tooltip("Extra height per layer, so the water in option B shows above the floor.")]
    public float[] raise = { 0f, 0f, 0f, 0f, 4.5f };
    public GameObject optionA;
    public GameObject optionB;

    private const float Width = 60f, Height = 30f; // 960x480 px at 16 px per unit

    private void LateUpdate()
    {
        if (Application.isPlaying && Input.GetKeyDown(KeyCode.B))
            background = background == Option.A_Rocks ? Option.B_Water : Option.A_Rocks;

        if (!view || layers == null) return;
        if (optionA) optionA.SetActive(background == Option.A_Rocks);
        if (optionB) optionB.SetActive(background == Option.B_Water);

        Vector3 cam = view.transform.position;
        float spare = Mathf.Max(0f, Height * 0.5f - view.orthographicSize);

        for (int i = 0; i < layers.Length && i < depth.Length; i++)
        {
            // Horizontal: scroll slower with distance and wrap so the edges never show.
            float scroll = Mathf.Repeat(cam.x * (1f - depth[i]) + Width * 0.5f, Width) - Width * 0.5f;
            float extra = i < raise.Length ? raise[i] : 0f;
            float lift = Mathf.Clamp((levelMidY - cam.y) * (1f - depth[i]) * 0.5f + extra, -spare, spare);
            layers[i].position = new Vector3(cam.x - scroll, cam.y + lift, 0f);
        }
    }
}
