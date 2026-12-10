using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OspreyMovement : MonoBehaviour
{
    // Connect the first normal pieces.
    public Transform playerPiece;
    public Transform[] route = new Transform[7];

    public Transform computerPiece;
    public Transform[] computerRoute = new Transform[7];

    // Connect the remaining five pieces on each side.
    public Transform[] playerReservePieces = new Transform[5];
    public Transform[] computerReservePieces = new Transform[5];

    // Connect the upgraded pieces.
    public Transform playerUpgradePiece;
    public Transform computerUpgradePiece;

    // Connect the routes from the pond to the nests.
    public Transform[] playerLeftRoute = new Transform[9];
    public Transform[] playerRightRoute = new Transform[9];

    public Transform[] computerNest16Route = new Transform[9];
    public Transform[] computerNest17Route = new Transform[9];

    public float moveSpeed = 5f;
    public float heightOffset = 0f;

    Transform activePlayerPiece;
    Transform activeComputerPiece;

    int playerIndex;
    int computerIndex;

    int playerNestIndex;
    int computerNestIndex;

    bool playerUpgraded;
    bool computerUpgraded;

    bool ready;
    bool roundActive;

    Transform[] playerSelectedRoute;
    Transform[] computerSelectedRoute;

    public bool Initialize()
    {
        ready = false;
        roundActive = false;

        // Check all piece references.
        if (!CheckPieces() || moveSpeed <= 0)
        {
            Debug.LogError("Check all piece references.", this);
            return false;
        }

        // Check all six movement routes.
        if (!CheckRoute(route, 7) ||
            !CheckRoute(computerRoute, 7) ||
            !CheckRoute(playerLeftRoute, 9) ||
            !CheckRoute(playerRightRoute, 9) ||
            !CheckRoute(computerNest16Route, 9) ||
            !CheckRoute(computerNest17Route, 9))
        {
            Debug.LogError("Check all six movement routes.", this);
            return false;
        }

        // Check the pond slots.
        if (playerLeftRoute[0] != route[6] ||
            playerRightRoute[0] != route[6] ||
            computerNest16Route[0] != computerRoute[6] ||
            computerNest17Route[0] != computerRoute[6] ||
            route[6] == computerRoute[6])
        {
            Debug.LogError("Check the pond slots.", this);
            return false;
        }

        // Keep the reserve pieces visible.
        playerPiece.gameObject.SetActive(true);
        computerPiece.gameObject.SetActive(true);

        foreach (Transform piece in playerReservePieces)
            piece.gameObject.SetActive(true);

        foreach (Transform piece in computerReservePieces)
            piece.gameObject.SetActive(true);

        playerUpgradePiece.gameObject.SetActive(false);
        computerUpgradePiece.gameObject.SetActive(false);

        ready = true;

        return true;
    }

    bool CheckPieces()
    {
        if (playerReservePieces == null ||
            playerReservePieces.Length != 5 ||
            computerReservePieces == null ||
            computerReservePieces.Length != 5)
        {
            return false;
        }

        // Make sure every piece reference is unique.
        HashSet<Transform> pieces = new HashSet<Transform>();

        if (playerPiece == null ||
            computerPiece == null ||
            playerUpgradePiece == null ||
            computerUpgradePiece == null)
        {
            return false;
        }

        if (!pieces.Add(playerPiece) ||
            !pieces.Add(computerPiece) ||
            !pieces.Add(playerUpgradePiece) ||
            !pieces.Add(computerUpgradePiece))
        {
            return false;
        }

        foreach (Transform piece in playerReservePieces)
        {
            if (piece == null || !pieces.Add(piece))
                return false;
        }

        foreach (Transform piece in computerReservePieces)
        {
            if (piece == null || !pieces.Add(piece))
                return false;
        }

        return true;
    }

    bool CheckRoute(Transform[] pieceRoute, int length)
    {
        if (pieceRoute == null || pieceRoute.Length != length)
            return false;

        foreach (Transform node in pieceRoute)
        {
            if (node == null)
                return false;
        }

        return true;
    }

    public bool BeginRound(int round)
    {
        if (!ready || roundActive || round < 1 || round > 6)
            return false;

        // Select the pieces for this round.
        if (round == 1)
        {
            activePlayerPiece = playerPiece;
            activeComputerPiece = computerPiece;
        }
        else
        {
            activePlayerPiece = playerReservePieces[round - 2];
            activeComputerPiece = computerReservePieces[round - 2];
        }

        // Reset all movement states.
        playerIndex = 0;
        computerIndex = 0;

        playerNestIndex = 0;
        computerNestIndex = 0;

        playerUpgraded = false;
        computerUpgraded = false;

        playerSelectedRoute = null;
        computerSelectedRoute = null;

        // Hide the upgraded models.
        playerUpgradePiece.gameObject.SetActive(false);
        computerUpgradePiece.gameObject.SetActive(false);

        // Place the selected normal pieces at their starts.
        activePlayerPiece.position = NodePosition(route[0]);
        activeComputerPiece.position = NodePosition(computerRoute[0]);

        activePlayerPiece.gameObject.SetActive(true);
        activeComputerPiece.gameObject.SetActive(true);

        roundActive = true;

        Debug.Log("Player piece: " + activePlayerPiece.name);
        Debug.Log("Computer piece: " + activeComputerPiece.name);

        return true;
    }

    public void FinishRound()
    {
        if (!roundActive)
            return;

        // Remove both pieces used in this round.
        activePlayerPiece.gameObject.SetActive(false);
        activeComputerPiece.gameObject.SetActive(false);

        playerUpgradePiece.gameObject.SetActive(false);
        computerUpgradePiece.gameObject.SetActive(false);

        roundActive = false;

        Debug.Log("Both round pieces removed.");
    }

    public bool CanMove(bool isPlayer)
    {
        if (!ready || !roundActive)
            return false;

        // Check the route before the pond.
        if (!IsUpgraded(isPlayer))
        {
            return isPlayer
                ? playerIndex < route.Length - 1
                : computerIndex < computerRoute.Length - 1;
        }

        // Check the selected route after the pond.
        Transform[] selectedRoute = isPlayer
            ? playerSelectedRoute : computerSelectedRoute;

        if (selectedRoute == null)
            return false;

        int currentIndex = isPlayer
            ? playerNestIndex : computerNestIndex;

        return currentIndex < selectedRoute.Length - 1;
    }

    public IEnumerator MovePiece(bool isPlayer, int steps)
    {
        if (!CanMove(isPlayer) || steps < 1 || steps > 6)
            yield break;

        bool upgraded = IsUpgraded(isPlayer);

        Transform piece;
        Transform[] pieceRoute;
        int currentIndex;

        string pieceName = isPlayer ? "Player" : "Computer";

        // Select the correct piece and active route.
        if (upgraded)
        {
            piece = isPlayer
                ? playerUpgradePiece : computerUpgradePiece;

            pieceRoute = isPlayer
                ? playerSelectedRoute : computerSelectedRoute;

            currentIndex = isPlayer
                ? playerNestIndex : computerNestIndex;
        }
        else
        {
            piece = isPlayer
                ? activePlayerPiece : activeComputerPiece;

            pieceRoute = isPlayer ? route : computerRoute;

            currentIndex = isPlayer
                ? playerIndex : computerIndex;
        }

        int remainingSteps = steps;

        // Move until all steps are used or the route ends.
        while (remainingSteps > 0 &&
               currentIndex < pieceRoute.Length - 1)
        {
            int nextIndex = currentIndex + 1;

            // Skip occupied nodes without using a dice step.
            while (nextIndex < pieceRoute.Length &&
                   IsNodeOccupied(pieceRoute[nextIndex], isPlayer))
            {
                Debug.Log(pieceName + " skipped occupied node: " +
                          pieceRoute[nextIndex].name);

                nextIndex++;
            }

            if (nextIndex >= pieceRoute.Length)
                break;

            Vector3 target = NodePosition(pieceRoute[nextIndex]);

            // Move towards the next available node.
            while (piece.position != target)
            {
                piece.position = Vector3.MoveTowards(
                    piece.position,
                    target,
                    moveSpeed * Time.deltaTime);

                yield return null;
            }

            piece.position = target;
            currentIndex = nextIndex;

            remainingSteps--;

            // Save the current position.
            if (upgraded)
            {
                if (isPlayer)
                    playerNestIndex = currentIndex;
                else
                    computerNestIndex = currentIndex;
            }
            else
            {
                if (isPlayer)
                    playerIndex = currentIndex;
                else
                    computerIndex = currentIndex;
            }

            Debug.Log(pieceName + " reached: " +
                      pieceRoute[currentIndex].name);
        }

        if (!upgraded && HasReachedPond(isPlayer))
            Debug.Log(pieceName + " reached the pond.");

        if (upgraded && HasReachedNest(isPlayer))
            Debug.Log(pieceName + " reached the nest.");
    }

    Transform GetCurrentNode(bool isPlayer)
    {
        if (!ready || !roundActive)
            return null;

        // Find the current node after upgrading.
        if (IsUpgraded(isPlayer))
        {
            Transform[] selectedRoute = isPlayer
                ? playerSelectedRoute : computerSelectedRoute;

            int currentIndex = isPlayer
                ? playerNestIndex : computerNestIndex;

            if (selectedRoute != null)
                return selectedRoute[currentIndex];
        }

        // Find the current node before upgrading.
        return isPlayer
            ? route[playerIndex]
            : computerRoute[computerIndex];
    }

    bool IsNodeOccupied(Transform node, bool isPlayer)
    {
        Transform opponentNode = GetCurrentNode(!isPlayer);

        return opponentNode != null &&
               node == opponentNode;
    }

    public bool HasReachedPond(bool isPlayer)
    {
        if (!ready || !roundActive)
            return false;

        return isPlayer
            ? playerIndex == route.Length - 1
            : computerIndex == computerRoute.Length - 1;
    }

    public bool IsUpgraded(bool isPlayer)
    {
        return isPlayer ? playerUpgraded : computerUpgraded;
    }

    public void UpgradePiece(bool isPlayer)
    {
        if (!HasReachedPond(isPlayer) || IsUpgraded(isPlayer))
            return;

        Transform piece = isPlayer
            ? activePlayerPiece : activeComputerPiece;

        Transform upgradedPiece = isPlayer
            ? playerUpgradePiece : computerUpgradePiece;

        // Replace the normal piece at the pond.
        upgradedPiece.position = piece.position;

        piece.gameObject.SetActive(false);
        upgradedPiece.gameObject.SetActive(true);

        if (isPlayer)
            playerUpgraded = true;
        else
            computerUpgraded = true;

        string pieceName = isPlayer ? "Player" : "Computer";

        Debug.Log(pieceName + " caught a fish and upgraded.");
    }

    public bool SelectNest(bool isPlayer, int nest)
    {
        if (!ready || !roundActive || !IsUpgraded(isPlayer))
            return false;

        // Select the player's nest.
        if (isPlayer)
        {
            if (playerSelectedRoute != null)
                return false;

            if (nest == 18)
                playerSelectedRoute = playerLeftRoute;
            else if (nest == 19)
                playerSelectedRoute = playerRightRoute;
            else
                return false;

            playerNestIndex = 0;
        }
        else
        {
            // Select the computer's nest.
            if (computerSelectedRoute != null)
                return false;

            if (nest == 16)
                computerSelectedRoute = computerNest16Route;
            else if (nest == 17)
                computerSelectedRoute = computerNest17Route;
            else
                return false;

            computerNestIndex = 0;
        }

        string pieceName = isPlayer ? "Player" : "Computer";

        Debug.Log(pieceName + " selected Nest " + nest);

        return true;
    }

    public bool HasReachedNest(bool isPlayer)
    {
        if (!ready || !roundActive || !IsUpgraded(isPlayer))
            return false;

        Transform[] selectedRoute = isPlayer
            ? playerSelectedRoute : computerSelectedRoute;

        if (selectedRoute == null)
            return false;

        int currentIndex = isPlayer
            ? playerNestIndex : computerNestIndex;

        return currentIndex == selectedRoute.Length - 1;
    }

    Vector3 NodePosition(Transform node)
    {
        return node.position + Vector3.up * heightOffset;
    }
}

