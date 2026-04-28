using UnityEngine;
using UnityEngine.SceneManagement;

public class SplashSceneAutoLoader : MonoBehaviour
{
    private const string MenuSceneName = "1_MenuScene";

    private void LoadMenuAfterSplash()
    {
        SceneManager.LoadScene(MenuSceneName);
    }

    private void Start()
    {
        LoadMenuAfterSplash();
    }
}
