using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuNavigation : MonoBehaviour
{
    // Load the game selected from the main menu.
    public void PlayTafl()
    {
        SceneManager.LoadScene("Ballinderry_Prototype");
    }

    public void PlayLiubo()
    {
        SceneManager.LoadScene("Liubo");
    }

    // Return to the main menu from either game.
    public void MainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    // Restart the current game.
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Link to the Liubo reconstruction that inspired our prototype.
    public void OpenLiuboReference()
    {
        Application.OpenURL("https://liubolab.itch.io/liubo");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}