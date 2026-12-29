using UnityEngine;

// Preview camera for the cavern prototype. Follows the player; O shows a wider view.
[DefaultExecutionOrder(50)]
public class CavernCamera : MonoBehaviour
{
    public Transform target;
    public Rect levelBounds = new Rect(0, 0, 90, 32);
    public float playSize = 10f;
    public float overviewSize = 15f;
    public float panSpeed = 18f;

    private Camera cam;
    private bool overview;

    private void Awake() => cam = GetComponent<Camera>();

    private void LateUpdate()
    {
        if (Input.GetKeyDown(KeyCode.O)) overview = !overview;
        cam.orthographicSize = overview ? overviewSize : playSize;

        Vector3 p = transform.position;
        if (overview || !target)
            p += new Vector3(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) * panSpeed * Time.deltaTime;
        else
            p = new Vector3(target.position.x, target.position.y + 2f, p.z);

        float h = cam.orthographicSize, w = h * cam.aspect;
        p.x = Clamp(p.x, levelBounds.xMin + w, levelBounds.xMax - w);
        p.y = Clamp(p.y, levelBounds.yMin + h, levelBounds.yMax - h);
        // Snap to whole screen pixels so tile edges do not show seams.
        float pixel = 2f * h / cam.pixelHeight;
        p.x = Mathf.Round(p.x / pixel) * pixel;
        p.y = Mathf.Round(p.y / pixel) * pixel;
        transform.position = p;
    }

    private static float Clamp(float value, float min, float max)
    {
        return min > max ? (min + max) * 0.5f : Mathf.Clamp(value, min, max);
    }
}
