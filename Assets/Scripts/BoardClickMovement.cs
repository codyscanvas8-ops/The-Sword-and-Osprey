using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class BoardClickMovement : MonoBehaviour
{
    // References to objects already built in Unity.
    public Transform gameBoard;
    public Transform gamePieces;
    public Camera mainCamera;

    // Lists of the existing scene objects.
    List<Transform> pegs = new List<Transform>();
    List<Transform> pieces = new List<Transform>();

    Transform selectedPiece;
    Color originalColor;

    // Whose turn is it?
    bool playerTurn = true;
    bool gameOver = false;
    string gameMessage = "Your turn - white attackers.";

    // Remember every piece and its original position.
    List<Transform> startingPieces = new List<Transform>();
    Dictionary<Transform, Vector3> startingPositions =
        new Dictionary<Transform, Vector3>();

    void Start()
    {
        // Find our existing pegs and pieces by name.
        foreach (Transform obj in
                 gameBoard.GetComponentsInChildren<Transform>())
        {
            if (obj.name.StartsWith("Peg "))
                pegs.Add(obj);
        }

        foreach (Transform obj in
                 gamePieces.GetComponentsInChildren<Transform>())
        {
            if (obj.name.StartsWith("Attackers ") ||
                obj.name.StartsWith("Defenders ") ||
                obj.name == "KING")
                pieces.Add(obj);
        }

        Debug.Log("Found " + pegs.Count +
                  " pegs and " + pieces.Count + " pieces.");

        // Save all original scene pieces so ResetGame can restore them.
        startingPieces.AddRange(pieces);

        foreach (Transform piece in startingPieces)
            startingPositions[piece] = piece.position;
    }

    void Update()
    {
        // Do not accept player moves during the AI turn.
        if (!playerTurn || gameOver)
            return;

        // Only react when the left mouse button is clicked.
        if (Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame ||
            pegs.Count == 0)
            return;

        // Project the mouse position onto the board.
        Ray ray = mainCamera.ScreenPointToRay(
            Mouse.current.position.ReadValue());

        Plane plane = new Plane(Vector3.up, pegs[0].position);

        if (!plane.Raycast(ray, out float distance))
            return;

        Transform clickedPeg = NearestPeg(ray.GetPoint(distance));

        if (clickedPeg == null)
            return;

        Transform clickedPiece = PieceAt(clickedPeg);

        // Only white attackers can be selected.
        if (clickedPiece != null &&
            clickedPiece.name.StartsWith("Attackers "))
        {
            Deselect();

            selectedPiece = clickedPiece;
            Renderer renderer = selectedPiece.GetComponent<Renderer>();

            originalColor = renderer.material.color;
            renderer.material.color = Color.green;

            return;
        }

        // No selection, occupied destination, or illegal move.
        if (selectedPiece == null ||
            clickedPiece != null ||
            !LegalMove(selectedPiece, clickedPeg))
            return;

        // Move the existing GameObject, preserving its height.
        selectedPiece.position = new Vector3(
            clickedPeg.position.x,
            selectedPiece.position.y,
            clickedPeg.position.z);

        Debug.Log("Attacker moved to " + clickedPeg.name);

        CaptureEnemies(selectedPiece);
        Deselect();

        // Check whether the player has captured the king.
        if (KingCaptured())
        {
            EndGame("King captured! White wins!");
            return;
        }

        // Give the next turn to the computer.
        playerTurn = false;
        gameMessage = "Black is thinking...";
        StartCoroutine(ComputerMove());
    }

    // Find the nearest peg using its real world position.
    Transform NearestPeg(Vector3 point)
    {
        Transform nearest = null;
        float bestDistance = 0.45f * 0.45f;

        foreach (Transform peg in pegs)
        {
            float dx = point.x - peg.position.x;
            float dz = point.z - peg.position.z;
            float distance = dx * dx + dz * dz;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                nearest = peg;
            }
        }

        return nearest;
    }

    // Check whether a piece occupies this peg.
    Transform PieceAt(Transform peg)
    {
        foreach (Transform piece in pieces)
        {
            float dx = piece.position.x - peg.position.x;
            float dz = piece.position.z - peg.position.z;

            if (dx * dx + dz * dz < 0.12f)
                return piece;
        }

        return null;
    }

    // Read grid coordinates from names like "Peg 3,5".
    Vector2Int Coordinates(Transform peg)
    {
        string[] numbers = peg.name.Substring(4).Split(',');

        return new Vector2Int(
            int.Parse(numbers[0]),
            int.Parse(numbers[1]));
    }

    Transform FindPeg(int x, int z)
    {
        foreach (Transform peg in pegs)
        {
            if (Coordinates(peg) == new Vector2Int(x, z))
                return peg;
        }

        return null;
    }

    bool LegalMove(Transform piece, Transform destination)
    {
        Transform origin = NearestPeg(piece.position);

        if (origin == null)
            return false;

        Vector2Int from = Coordinates(origin);
        Vector2Int to = Coordinates(destination);

        // No diagonal moves and no moving to the same square.
        if (from == to ||
            (from.x != to.x && from.y != to.y))
            return false;

        // Ordinary attackers cannot occupy the throne or corners.
        bool isKing = piece.name == "KING";

        // Nobody may occupy the centre after the king leaves.
        // Only the king is allowed to occupy a corner.
        if (to == new Vector2Int(3, 3) ||
            (!isKing && IsCorner(to)))
            return false;

        // Determine the direction of travel.
        int stepX = (int)Mathf.Sign(to.x - from.x);
        int stepZ = (int)Mathf.Sign(to.y - from.y);

        if (to.x == from.x) stepX = 0;
        if (to.y == from.y) stepZ = 0;

        // Check each square between origin and destination.
        int x = from.x + stepX;
        int z = from.y + stepZ;

        while (x != to.x || z != to.y)
        {
            Transform peg = FindPeg(x, z);

            if (peg == null || PieceAt(peg) != null)
                return false;

            x += stepX;
            z += stepZ;
        }

        return true;
    }

    // Helpers for checking whether the king is surrounded.
    bool AttackerAt(Vector2Int position)
{
    Transform peg = FindPeg(position.x, position.y);

    return peg != null &&
           IsAttacker(PieceAt(peg));
}

bool AttackSupport(Vector2Int position)
{
    Transform peg = FindPeg(position.x, position.y);

    if (peg == null)
        return false;

    Transform piece = PieceAt(peg);

    if (piece != null)
        return IsAttacker(piece);

    // Empty throne and corners help with captures.
    return IsCorner(position) ||
           position == new Vector2Int(3, 3);
}

bool KingCaptured()
{
    Transform king = pieces.Find(p => p.name == "KING");

    if (king == null)
        return false;

    Vector2Int p = Coordinates(NearestPeg(king.position));
    Vector2Int centre = new Vector2Int(3, 3);

    Vector2Int[] directions =
    {
        Vector2Int.up, Vector2Int.down,
        Vector2Int.left, Vector2Int.right
    };

    // At the centre, four attackers are required.
    if (p == centre)
    {
        foreach (Vector2Int dir in directions)
            if (!AttackerAt(p + dir))
                return false;

        return true;
    }

    // Beside the centre, three attackers are required.
    if (Mathf.Abs(p.x - 3) + Mathf.Abs(p.y - 3) == 1)
    {
        foreach (Vector2Int dir in directions)
        {
            Vector2Int adjacent = p + dir;

            if (adjacent == centre)
                continue;

            if (!AttackerAt(adjacent))
                return false;
        }

        return true;
    }

    // Elsewhere, normal two-sided flanking applies.
    return
        (AttackSupport(p + Vector2Int.left) &&
         AttackSupport(p + Vector2Int.right)) ||
        (AttackSupport(p + Vector2Int.up) &&
         AttackSupport(p + Vector2Int.down));
}


        bool IsAttacker(Transform piece)
        {
            return piece != null &&
                piece.name.StartsWith("Attackers ");
        }

        bool IsDefender(Transform piece)
        {
            return piece != null &&
                (piece.name.StartsWith("Defenders ") ||
                    piece.name == "KING");
        }

        bool IsCorner(Vector2Int p)
        {
            return (p.x == 0 || p.x == 6) &&
                (p.y == 0 || p.y == 6);
        }

        void CaptureEnemies(Transform mover)
        {
            bool whiteMoved = IsAttacker(mover);

            Vector2Int position =
                Coordinates(NearestPeg(mover.position));

            Vector2Int[] directions =
            {
                Vector2Int.up, Vector2Int.down,
                Vector2Int.left, Vector2Int.right
            };

            foreach (Vector2Int direction in directions)
            {
                Vector2Int enemyPos = position + direction;
                Vector2Int supportPos = enemyPos + direction;

                Transform enemyPeg = FindPeg(enemyPos.x, enemyPos.y);
                Transform supportPeg = FindPeg(supportPos.x, supportPos.y);

                if (enemyPeg == null || supportPeg == null)
                    continue;

                Transform enemy = PieceAt(enemyPeg);

                // The king has special capture rules.
                if (enemy == null || enemy.name == "KING")
                    continue;

                bool opponent = whiteMoved
                    ? enemy.name.StartsWith("Defenders ")
                    : IsAttacker(enemy);

                if (!opponent)
                    continue;

                Transform support = PieceAt(supportPeg);

                bool friendly = whiteMoved
                    ? IsAttacker(support)
                    : IsDefender(support);

                bool special = support == null &&
                    (IsCorner(supportPos) ||
                    supportPos == new Vector2Int(3, 3));

                if (friendly || special)
                {
                    pieces.Remove(enemy);

                    // Hide the piece so Reset can restore it.
                    enemy.gameObject.SetActive(false);

                    Debug.Log(enemy.name + " captured!");
                }
            }
        }

    void Deselect()
    {
        if (selectedPiece == null)
            return;

        selectedPiece.GetComponent<Renderer>()
            .material.color = originalColor;

        selectedPiece = null;
    }
    
    int CountCapturableAttackers(Transform destination)
    {
        int captures = 0;
        Vector2Int position = Coordinates(destination);

        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        foreach (Vector2Int direction in directions)
        {
            // Look one square ahead for a white attacker.
            Vector2Int enemyPos = position + direction;

            // Look two squares ahead for a supporting defender.
            Vector2Int supportPos = enemyPos + direction;

            Transform enemyPeg = FindPeg(enemyPos.x, enemyPos.y);
            Transform supportPeg = FindPeg(supportPos.x, supportPos.y);

            if (enemyPeg == null || supportPeg == null)
                continue;

            Transform enemy = PieceAt(enemyPeg);
            Transform support = PieceAt(supportPeg);

            if (!IsAttacker(enemy))
                continue;

            bool friendlySupport = IsDefender(support);

            bool specialSupport = support == null &&
                (IsCorner(supportPos) ||
                supportPos == new Vector2Int(3, 3));

            if (friendlySupport || specialSupport)
                captures++;
        }

        return captures;
    }

    IEnumerator ComputerMove()
    {
        // A short pause makes the turn easier to follow.
        yield return new WaitForSeconds(0.5f);

        Transform bestPiece = null;
        Transform bestPeg = null;
        float bestScore = float.NegativeInfinity;

        // Look at every remaining black piece.
        foreach (Transform piece in pieces)
        {
            if (!IsDefender(piece))
                continue;

            // Try every peg as a possible destination.
            foreach (Transform peg in pegs)
            {
                if (PieceAt(peg) != null ||
                    !LegalMove(piece, peg))
                    continue;

                float score = Random.Range(0f, 0.25f);

                // Reward the AI for taking opposing pieces.
                score += CountCapturableAttackers(peg) * 15f;

                if (piece.name == "KING")
                {
                    Vector2Int target = Coordinates(peg);

                    // Measure distance to the nearest corner.
                    int distance = Mathf.Min(
                        target.x + target.y,
                        target.x + 6 - target.y,
                        6 - target.x + target.y,
                        12 - target.x - target.y
                    );

                    // Prefer moves towards escape.
                    score += (6 - distance) * 0.75f;

                    if (IsCorner(target))
                        score += 100f;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestPiece = piece;
                    bestPeg = peg;
                }
            }
        }

        // No legal black moves.
        if (bestPiece == null)
        {
            EndGame("Defenders cannot move. White wins!");
            yield break;
        }

        // Move the actual black GameObject.
        bestPiece.position = new Vector3(
            bestPeg.position.x,
            bestPiece.position.y,
            bestPeg.position.z
        );

        Debug.Log("AI moved " + bestPiece.name +
                " to " + bestPeg.name);

        // The king wins by reaching any corner.
        if (bestPiece.name == "KING" &&
            IsCorner(Coordinates(bestPeg)))
        {
            EndGame("The king escaped! Black wins!");
            yield break;
        }

        // Black can also capture white pieces.
        CaptureEnemies(bestPiece);

        playerTurn = true;
        gameMessage = "Your turn - white attackers.";
    }
    void EndGame(string result)
    {
        gameOver = true;
        playerTurn = false;
        gameMessage = result;

        Debug.Log(result);
    }

    public void ResetGame()
    {
        StopAllCoroutines();
        Deselect();

        // Restore every original piece.
        pieces.Clear();

        foreach (Transform piece in startingPieces)
        {
            piece.gameObject.SetActive(true);
            piece.position = startingPositions[piece];
            pieces.Add(piece);
        }

        playerTurn = true;
        gameOver = false;
        gameMessage = "Your turn - white attackers.";

        Debug.Log("Board reset!");
    }
}
