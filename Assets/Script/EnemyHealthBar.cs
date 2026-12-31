using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth))]
public class EnemyHealthBar : MonoBehaviour
{
    [SerializeField] private Vector2 size = new Vector2(1.2f, 0.18f);   // world units
    [SerializeField] private float gapAboveEnemy = 0.25f;
    [SerializeField] private float border = 0.04f;
    [SerializeField] private Color backColor = new Color(0.08f, 0.08f, 0.08f, 0.9f);
    [SerializeField] private Color fillColor = new Color(0.9f, 0.15f, 0.15f, 1f);
    [SerializeField] private int sortingOrder = 100;

    private EnemyHealth health;
    private Collider2D body;
    private Transform root;
    private Transform fill;

    void Start()
    {
        health = GetComponent<EnemyHealth>();
        body = GetComponent<Collider2D>();

        root = new GameObject("HealthBar").transform;
        root.SetParent(transform, false);

        CreateQuad("Back", new Vector2(0.5f, 0.5f), backColor, sortingOrder)
            .localScale = new Vector3(size.x + border * 2f, size.y + border * 2f, 1f);

        fill = CreateQuad("Fill", new Vector2(0f, 0.5f), fillColor, sortingOrder + 1);
        fill.localPosition = new Vector3(-size.x * 0.5f, 0f, 0f);

        health.HealthChanged += Refresh;
        Refresh(health.Health, health.MaxHealth);
        LateUpdate();
    }

    void OnDestroy()
    {
        if (health != null)
            health.HealthChanged -= Refresh;
    }

    void LateUpdate()
    {
        if (root == null)
            return;

        // Follow the top of the body, ignoring the enemy's flip, rotation and scale
        Vector3 top = body != null
            ? new Vector3(body.bounds.center.x, body.bounds.max.y, transform.position.z)
            : transform.position + Vector3.up;

        root.position = top + Vector3.up * gapAboveEnemy;
        root.rotation = Quaternion.identity;

        Vector3 s = transform.lossyScale;
        root.localScale = new Vector3(1f / Mathf.Abs(s.x), 1f / Mathf.Abs(s.y), 1f);
    }

    private void Refresh(int current, int max)
    {
        float ratio = Mathf.Clamp01((float)current / max);
        fill.localScale = new Vector3(size.x * ratio, size.y, 1f);
        root.gameObject.SetActive(current > 0);
    }

    private Transform CreateQuad(string name, Vector2 pivot, Color color, int order)
    {
        Texture2D tex = Texture2D.whiteTexture;
        var quad = new GameObject(name).AddComponent<SpriteRenderer>();
        quad.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, tex.width);
        quad.color = color;
        quad.sortingOrder = order;
        quad.transform.SetParent(root, false);
        return quad.transform;
    }
}
