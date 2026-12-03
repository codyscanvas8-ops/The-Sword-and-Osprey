using UnityEngine;
using System.Collections.Generic;

public class LiuboBoard : MonoBehaviour
{
    // Store the board anchors using their numbered IDs.
    private Dictionary<int, Transform> nodes = new();

    // Allow the other scripts to look through our registered board positions.
    public IEnumerable<KeyValuePair<int, Transform>> Nodes => nodes;

    // Register the board as soon as the scene loads.
    private void Awake()
    {
        RegisterNodes();
    }

    // Find all the board positions from Jiayan's Board_Anchors prefab.
    private void RegisterNodes()
    {
        nodes.Clear();

        foreach (Transform anchor in transform)
        {
            // Split the name so we can grab the node number.
            // For example, Node_09_Pond gives us an ID of 9.
            string[] parts = anchor.name.Split('_');

            if (parts.Length != 3 || parts[0] != "Node")
                continue;

            // Make sure we aren't registering the same position twice.
            if (int.TryParse(parts[1], out int id))
            {
                if (!nodes.TryAdd(id, anchor))
                    Debug.LogWarning($"Duplicate node: {id}");
            }
        }

        // Check that all our board positions have been registered.
        Debug.Log($"Liubo Board: {nodes.Count} nodes registered.");
    }

    // Get a board position by its ID so we can move pieces to it later.
    public bool TryGetAnchor(int id, out Transform anchor)
    {
        return nodes.TryGetValue(id, out anchor);
    }

    // Visualize the board positions in the editor for debugging.
    private void OnDrawGizmos()
    {
        foreach (Transform anchor in transform)
        {
            if (!anchor.name.StartsWith("Node_"))
                continue;

            // Cyan for the pond, yellow for nests, green for normal spaces.
            Gizmos.color = anchor.name.Contains("Pond")
                ? Color.cyan
                : anchor.name.Contains("Nest")
                    ? Color.yellow
                    : Color.green;

            // Raise the markers a little so they don't clip into the board.
            Vector3 position = anchor.position + Vector3.up * 0.15f;

            Gizmos.DrawSphere(position, 0.08f);

            // Show the node names in the editor, not the actual game.
#if UNITY_EDITOR
            UnityEditor.Handles.Label(position, anchor.name);
#endif
        }
    }
}
