
using UnityEngine;

public class arrowSpawnpoint : MonoBehaviour
{
    public Transform spawnPoint;
    public GameObject arrow;

    private Camera mainCamera;

    void Start()
    {
        mainCamera = Camera.main;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Shoot();
        }
    }

    void Shoot()
    {
        Vector3 mousePosition =
            mainCamera.ScreenToWorldPoint(Input.mousePosition);

        mousePosition.z = 0f;

        Vector2 shootDirection =
            (mousePosition - spawnPoint.position).normalized;

        GameObject projectile = Instantiate(
            arrow,
            spawnPoint.position,
            Quaternion.identity
        );

        projectile.GetComponent<arrow>().SetDirection(shootDirection);
    }
}
