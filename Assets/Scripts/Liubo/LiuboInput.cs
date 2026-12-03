using UnityEngine;
using UnityEngine.InputSystem;

public class LiuboInput : MonoBehaviour
{
    [SerializeField] private Camera gameCamera;
    [SerializeField] private LiuboBoard board;

    // How close the mouse needs to be to a board position.
    [SerializeField] private float clickRadius = 30f;

    private LiuboPiece selectedPiece;

    private void Update()
    {
        // Check for a left mouse click.
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            HandleClick(Mouse.current.position.ReadValue());
        }
    }

    // Check whether we're clicking a piece or a board position.
    private void HandleClick(Vector2 mousePosition)
    {
        Ray ray = gameCamera.ScreenPointToRay(mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // The collider might be on a child of the piece.
            LiuboPiece piece = hit.collider.GetComponentInParent<LiuboPiece>();

            if (piece != null)
            {
                // Clear the previous selection before selecting another piece.
                if (selectedPiece != null)
                    selectedPiece.SetSelected(false);

                selectedPiece = piece;
                selectedPiece.SetSelected(true);

                Debug.Log($"Selected {piece.gameObject.name}");
                return;
            }
        }

        // We need to select a piece before trying to move it.
        if (selectedPiece == null)
            return;

        int nodeID = FindClosestNode(mousePosition);

        if (nodeID == -1)
            return;

        // Remove the highlight once the piece has moved.
        if (selectedPiece.MoveToNode(nodeID))
        {
            selectedPiece.SetSelected(false);
            selectedPiece = null;
        }
    }

    // Find which board position is closest to where we clicked.
    private int FindClosestNode(Vector2 mousePosition)
    {
        int closestNode = -1;
        float closestDistance = clickRadius;

        foreach (var node in board.Nodes)
        {
            Vector3 screenPosition =
                gameCamera.WorldToScreenPoint(node.Value.position);

            // Ignore positions behind the camera.
            if (screenPosition.z <= 0)
                continue;

            float distance = Vector2.Distance(
                mousePosition,
                (Vector2)screenPosition
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestNode = node.Key;
            }
        }

        return closestNode;
    }
}