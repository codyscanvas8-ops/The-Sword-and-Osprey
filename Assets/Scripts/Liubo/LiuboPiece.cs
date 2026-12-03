using UnityEngine;
using System.Collections.Generic;

public class LiuboPiece : MonoBehaviour
{
    // Keep track of which player owns this piece.
    [SerializeField] private int playerID = 1;

    // A node ID of -1 means the piece hasn't entered the board yet.
    [SerializeField] private int currentNodeID = -1;

    // Keep track of whether the osprey has caught a fish.
    [SerializeField] private bool hasFish = false;

    [SerializeField] private LiuboBoard board;
    [SerializeField] private float heightOffset = 0f;

    // Temporary node ID for testing movement in the editor.
    [SerializeField] private int testNodeID = 0;

    // Keep the original appearance of the piece so we can restore it.
    private Dictionary<Renderer, MaterialPropertyBlock> originalColors = new();

    private static readonly int baseColor =
        Shader.PropertyToID("_BaseColor");

    public int PlayerID => playerID;
    public int CurrentNodeID => currentNodeID;
    public bool HasFish => hasFish;

    // Find the requested board anchor and move the piece to it.
    public bool MoveToNode(int nodeID)
    {
        if (board == null)
        {
            Debug.LogWarning("No board assigned to " + gameObject.name);
            return false;
        }

        if (!board.TryGetAnchor(nodeID, out Transform anchor))
        {
            Debug.LogWarning($"Node {nodeID} doesn't exist.");
            return false;
        }

        // Adjust the height if the piece clips into the board.
        transform.position = anchor.position + Vector3.up * heightOffset;

        currentNodeID = nodeID;

        Debug.Log($"{gameObject.name} moved to node {nodeID}.");

        return true;
    }

    // We'll use this when the piece catches or delivers a fish.
    public void SetFishState(bool carryingFish)
    {
        hasFish = carryingFish;
    }

    // Test placement before we start working on the movement rules.
    [ContextMenu("Test Move To Node")]
    private void TestMove()
    {
        if (!Application.isPlaying)
            return;

        MoveToNode(testNodeID);
    }

    // Highlight the piece when selected and restore it when deselected.
    public void SetSelected(bool selected)
    {
        if (selected)
        {
            foreach (Renderer pieceRenderer in GetComponentsInChildren<Renderer>())
            {
                if (originalColors.ContainsKey(pieceRenderer))
                    continue;

                MaterialPropertyBlock original = new();
                pieceRenderer.GetPropertyBlock(original);

                originalColors.Add(pieceRenderer, original);

                MaterialPropertyBlock highlight = new();
                pieceRenderer.GetPropertyBlock(highlight);

                highlight.SetColor(baseColor, Color.green);
                pieceRenderer.SetPropertyBlock(highlight);
            }
        }
        else
        {
            foreach (var entry in originalColors)
            {
                entry.Key.SetPropertyBlock(entry.Value);
            }

            originalColors.Clear();
        }
    }
}