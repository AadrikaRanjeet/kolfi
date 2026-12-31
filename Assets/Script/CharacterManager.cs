using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CharacterManager : MonoBehaviour
{
    public CharacterDatabase characterDatabase;
    public Text CharName;
    public SpriteRenderer sprite;
    public Image previewImage;
    public Button playButton;   // stays disabled until a character has been chosen
    private int SelectedOption=0;// will keep track of which character is selected

    public const string SelectedOptionKey = "SelectedOption";
    public const string GameplaySceneName = "Scene";

    public int CurrentOption
    {
        get { return SelectedOption; }
    }

    // Raised only when the user explicitly changes selection (click, Next, Back), not on initial load or hover.
    public event System.Action SelectionChanged;

    void Start()
    {
        Load();
        UpdatedCharacter(SelectedOption);
        SyncGameplaySelection();
        if (playButton != null) playButton.interactable = HasChosen();
    }

    public void NextOption()
    {
        if (!HasValidDatabase()) return;
        SelectedOption++;
        if(SelectedOption >=characterDatabase.CharacterCount)
        {
            SelectedOption=0;
        }
        UpdatedCharacter(SelectedOption);
        Save();
        NotifySelectionChanged();
    }

    public void BackOption()
    {
        if (!HasValidDatabase()) return;
        SelectedOption--;
        if(SelectedOption<0)
        {
            SelectedOption=characterDatabase.CharacterCount-1;
        }
        UpdatedCharacter(SelectedOption);
        Save();
        NotifySelectionChanged();
    }

    // Selects a specific character by CharacterDatabase index (called when clicking a character).
    public void SelectOption(int optionIndex)
    {
        if (!HasValidDatabase()) return;
        SelectedOption = Mathf.Clamp(optionIndex, 0, characterDatabase.CharacterCount - 1);
        Save();
        UpdatedCharacter(SelectedOption);
        if (playButton != null) playButton.interactable = true;
        NotifySelectionChanged();
    }

    private bool HasValidDatabase()
    {
        return characterDatabase != null && characterDatabase.CharacterCount > 0;
    }

    private void UpdatedCharacter(int selectedOption)
    {
        if (!HasValidDatabase()) return;
        selectedOption = Mathf.Clamp(selectedOption, 0, characterDatabase.CharacterCount - 1);
        CharacterSelection character=characterDatabase.GetCharacter(selectedOption);
        if (character == null) return;
        if (sprite != null) sprite.sprite=character.characterSprite;
        if (previewImage != null) previewImage.sprite=character.characterSprite;
        if (CharName != null) CharName.text = HasChosen() ? character.characterName : "";
    }

    private void Load()
    {
        SelectedOption=PlayerPrefs.GetInt(SelectedOptionKey,0);
        if (HasValidDatabase())
            SelectedOption = Mathf.Clamp(SelectedOption, 0, characterDatabase.CharacterCount - 1);
        else
            SelectedOption = Mathf.Max(0, SelectedOption);
    }

    private bool HasChosen()
    {
        return PlayerPrefs.HasKey(SelectedOptionKey);
    }

    private void Save()
    {
        PlayerPrefs.SetInt(SelectedOptionKey,SelectedOption);
        PlayerPrefs.Save();
        SyncGameplaySelection();
    }

    private void NotifySelectionChanged()
    {
        if (SelectionChanged != null) SelectionChanged();
    }

    // Bridges CharacterDatabase selection to the existing GameManager -> PalyerSpawner flow.
    private void SyncGameplaySelection()
    {
        if (!HasValidDatabase()) return;
        CharacterSelection entry = characterDatabase.GetCharacter(SelectedOption);
        if (entry == null) return;

        GameManager gm = EnsureGameManager();
        if (gm == null) return;

        Character2 resolved = null;
        if (gm.characters != null)
        {
            // Match by gameplay prefab first because GameManager.characters order differs from database order.
            if (entry.characterPrefab != null)
            {
                for (int i = 0; i < gm.characters.Length; i++)
                {
                    if (gm.characters[i] != null && gm.characters[i].Character == entry.characterPrefab)
                    {
                        resolved = gm.characters[i];
                        break;
                    }
                }
            }
            if (resolved == null)
            {
                for (int i = 0; i < gm.characters.Length; i++)
                {
                    if (gm.characters[i] != null && !string.IsNullOrEmpty(gm.characters[i].name) &&
                        string.Equals(gm.characters[i].name, entry.characterName, System.StringComparison.OrdinalIgnoreCase))
                    {
                        resolved = gm.characters[i];
                        break;
                    }
                }
            }
        }

        if (resolved == null)
        {
            resolved = new Character2
            {
                Character = entry.characterPrefab,
                name = entry.characterName,
                icon = entry.characterSprite
            };
        }

        gm.SetCharacter(resolved);
    }

    private GameManager EnsureGameManager()
    {
        GameManager gm = GameManager.instance != null ? GameManager.instance : FindObjectOfType<GameManager>();
        if (gm == null)
        {
            GameObject go = new GameObject("GameManager");
            gm = go.AddComponent<GameManager>();
        }

        if (gm.characters == null || gm.characters.Length == 0)
        {
            CharacterSelection[] entries = characterDatabase.character;
            Character2[] chars = new Character2[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                chars[i] = new Character2
                {
                    Character = entries[i] != null ? entries[i].characterPrefab : null,
                    name = entries[i] != null ? entries[i].characterName : "",
                    icon = entries[i] != null ? entries[i].characterSprite : null
                };
            }
            gm.characters = chars;
        }
        return gm;
    }

    public void ChangeScene(int scene)
    {
        Save();
        SceneManager.LoadScene(scene);
    }

    // Wired to the Play button: saves selection and opens the gameplay scene used by PalyerSpawner.
    public void LoadGameplay()
    {
        if (!HasChosen()) return;
        Save();
        SceneManager.LoadScene(GameplaySceneName);
    }
}
