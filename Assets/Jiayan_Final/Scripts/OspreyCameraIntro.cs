using System.Collections;
using UnityEngine;

public class OspreyCameraIntro : MonoBehaviour
{
    // Connect the opening camera view.
    public Transform introView;

    // Connect the gameplay objects.
    public GameObject gameCanvas;
    public GameObject diceControl;

    public float introDuration = 3.5f;

    Vector3 finalPosition;
    Quaternion finalRotation;

    bool ready;

    void Awake()
    {
        if (introView == null ||
            gameCanvas == null ||
            diceControl == null)
        {
            Debug.LogWarning("Check camera intro references.");
            return;
        }

        // Save the original gameplay camera view.
        finalPosition = transform.position;
        finalRotation = transform.rotation;

        // Hide the UI and delay the game start.
        gameCanvas.SetActive(false);
        diceControl.SetActive(false);

        // Move to the opening view.
        transform.position = introView.position;
        transform.rotation = introView.rotation;

        ready = true;
    }

    IEnumerator Start()
    {
        if (!ready)
            yield break;

        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, introDuration);

        // Move and rotate towards the gameplay view.
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.SmoothStep(
                0f, 1f, elapsed / duration);

            transform.position = Vector3.Lerp(
                startPosition, finalPosition, progress);

            transform.rotation = Quaternion.Slerp(
                startRotation, finalRotation, progress);

            yield return null;
        }

        // Restore the exact gameplay camera view.
        transform.position = finalPosition;
        transform.rotation = finalRotation;

        // Show the UI and start the game.
        gameCanvas.SetActive(true);
        diceControl.SetActive(true);

        Debug.Log("Camera intro completed.");
    }
}
