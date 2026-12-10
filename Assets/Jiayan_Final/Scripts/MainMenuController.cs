using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    // Open the Liubo scene from the main menu.
    public void PlayLiubo()
    {
        SceneManager.LoadScene("Liubo");
    }

    // Open Tafl from the shared main menu.
    public void PlayTafl()
    {
        SceneManager.LoadScene("Ballinderry_Prototype");
    }

    // Stop Play Mode in the editor or close the desktop game.
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}