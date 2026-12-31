using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public static EnemyHealth Instance;
    public int Health = 100;   // set the starting (maximum) health on each prefab

    public int MaxHealth { get; private set; }
    public event Action<int, int> HealthChanged;   // current, max

    void Awake()
    {
        MaxHealth = Mathf.Max(Health, 1);
        if (GetComponent<EnemyHealthBar>() == null)
            gameObject.AddComponent<EnemyHealthBar>();
    }

    public void TakeDamage(int damage)
    {
        if (Health <= 0)
            return;

        Health = Mathf.Max(Health - damage, 0);
        if (HealthChanged != null)
            HealthChanged(Health, MaxHealth);

        if (Health == 0)
            Destroy(gameObject);
    }
}
