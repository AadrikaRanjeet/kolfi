using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;

public class PalyerSpawner : MonoBehaviour
{
    // Optional fallback used only when Scene is started directly without GameManager (indexed by SelectedOption: 0=Outrider, 1=Warrior, 2=Wizard).
    [SerializeField] private GameObject[] characterPrefabs;

    // Spawn in Awake so enemies and allies that cache FindWithTag("Player") in Start find the chosen character.
    void Awake()
    {
        GameObject prefabToSpawn = ResolveCharacterPrefab();
        if (prefabToSpawn == null)
        {
            Debug.LogWarning("PalyerSpawner: No character prefab available to spawn.");
            return;
        }

        GameObject player = Instantiate(prefabToSpawn, transform.position, Quaternion.identity);

        // Warrior and Wizard also set this in Start; Archer needs it set here so all three follow properly.
        GameObject camObj = GameObject.Find("2D camera");
        if (camObj != null)
        {
            CinemachineVirtualCamera vcam = camObj.GetComponent<CinemachineVirtualCamera>();
            if (vcam != null)
                vcam.Follow = player.transform;
        }
    }

    private GameObject ResolveCharacterPrefab()
    {
        if (GameManager.instance != null &&
            GameManager.instance.currentCharacter != null &&
            GameManager.instance.currentCharacter.Character != null)
        {
            return GameManager.instance.currentCharacter.Character;
        }

        if (characterPrefabs != null && characterPrefabs.Length > 0)
        {
            int index = Mathf.Clamp(PlayerPrefs.GetInt(CharacterManager.SelectedOptionKey, 0), 0, characterPrefabs.Length - 1);
            return characterPrefabs[index];
        }

        return null;
    }
}
