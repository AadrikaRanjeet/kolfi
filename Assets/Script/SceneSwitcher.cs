using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneSwitcher : MonoBehaviour
{
    public enum SceneName
    {
        MainMenu,
        CharacterSelection,
        CavernLevel_Prototype,
        CavernLevel_Prototype_02
    }

    public void SwitchScene(SceneName sceneName)
    {
        SceneManager.LoadScene(sceneName.ToString());
    }

    public void OnApplicationQuit()
    {
        Application.Quit();
    }
}