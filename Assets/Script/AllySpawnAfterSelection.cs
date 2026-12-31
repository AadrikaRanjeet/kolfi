using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AllySpawnAfterSelection : MonoBehaviour
{
    [SerializeField] private GameObject[] ally;
     [SerializeField] private GameObject waveSpawnerAfterAlly;
     [SerializeField] private GameObject player;
    // Start is called before the first frame update
    void Start()
    {
        if (player == null)
            player = GameObject.FindWithTag("Player");
        LoadAlly();
    }
    private void LoadAlly()
    {
        if (player == null)
        {
            Debug.LogWarning("AllySpawnAfterSelection: No active Player found; skipping ally/wave spawn.");
            return;
        }

        int Allyindex = PlayerPrefs.GetInt("AllyIndex", 0);
        if (ally != null && ally.Length > 0 && Allyindex >= 0 && Allyindex < ally.Length && ally[Allyindex] != null)
        {
            Instantiate(ally[Allyindex], player.transform.position, Quaternion.identity);
        }

        if (waveSpawnerAfterAlly != null)
        {
            Instantiate(waveSpawnerAfterAlly, transform.position, Quaternion.identity);
        }
    }
}
