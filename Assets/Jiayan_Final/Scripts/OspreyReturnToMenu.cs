using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class OspreyReturnToMenu : MonoBehaviour
{
    void Update()
    {
        // Press ESC to return to the main menu.
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
#else
        if (Input.GetKeyDown(KeyCode.Escape))
#endif
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}
