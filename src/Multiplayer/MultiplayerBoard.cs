using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

public class MultiplayerBoard : Board
{
    public void SetDependenciesOnNetwork(SiegaGameController siegaGameController)
    {
        if (!IsServer) return;

        // Convert the C# object into a serializable NetworkObjectReference
        NetworkObjectReference nodeRef = siegaGameController.GetComponent<NetworkObject>();

        // Send it to all clients (including the host client)
        SetDependencyClientRpc(nodeRef);
    }

    [ClientRpc]
    private void SetDependencyClientRpc(NetworkObjectReference nodeRef)
    {
        // On every client, resolve the reference back into the C# object
        if (nodeRef.TryGet(out NetworkObject netObj))
        {
            siegaGameController = netObj.GetComponent<SiegaGameController>();
            OnDependenciesSetProcessed();
            SiegaUIManager.Instance.SetTimerListener(siegaGameController.GetComponent<MultiplayerSiegaGameController>());
            Debug.Log($"[Client] Successfully linked dependency: {siegaGameController.name}");
        }
        else
        {
            Debug.LogError("[Client] Failed to resolve NetworkObjectReference!");
        }
    }

    public override void SelectedPieceMoved(Vector2Int coords)
    {
        //Call RPC
        SelectedPieceMovedServerRpc(coords.x, coords.y);
    }

    [ServerRpc(RequireOwnership = false)]
    private void SelectedPieceMovedServerRpc(int x, int y)
    {
        OnSelectedPieceMoved(new Vector2Int(x, y));
    }

    public override void SetSelectedPiece(Vector2Int coords)
    {
        //Call RPC 
        SetSelectedPieceServerRpc(coords.x, coords.y);
    }

    [ServerRpc(RequireOwnership = false)]
    private void SetSelectedPieceServerRpc(int x, int y)
    {
        OnSetSelectedPiece(new Vector2Int(x, y));
    }

    public override void SetSquareSelected(Vector3 inputPosition)
    {
        //Call RPC 
        SetSquareSelectedServerRpc(inputPosition.x, inputPosition.y, inputPosition.z);
    } 

    [ServerRpc(RequireOwnership = false)]
    private void SetSquareSelectedServerRpc(float x, float y, float z)
    {
        OnSquareSelected(new Vector3(x, y, z));
    }

    public override void HighlightSquare(Vector2Int coords)
    {
        HighlightSquareServerRpc(coords.x, coords.y);
    }

    [ServerRpc(RequireOwnership = false)]
    private void HighlightSquareServerRpc(int x, int y)
    {
        HighlightSquareClientRpc(x, y);
    }

    [ClientRpc]
    private void HighlightSquareClientRpc(int x, int y)
    {
        OnHighlightSquare(new Vector2Int(x, y));
    }

    public override void ShowSelectionSquares(List<Vector2Int> selections, TeamColor team)
    {
        ShowSelectionSquaresServerRpc(selections.ToArray(), team);
    }

    [ServerRpc(RequireOwnership = false)]
    private void ShowSelectionSquaresServerRpc(Vector2Int[] selections, TeamColor team)
    {
        ShowSelectionSquaresClientRpc(selections, team);
    }

    [ClientRpc]
    private void ShowSelectionSquaresClientRpc(Vector2Int[] selections, TeamColor team)
    {
        OnShowSelectionSquares(selections.ToList(), team);
    }

    public override void ClearSelection()
    {
        ClearSelectionServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void ClearSelectionServerRpc()
    {
        ClearSelectionClientRpc();
    }

    [ClientRpc]
    private void ClearSelectionClientRpc()
    {
        OnClearSelection();
    }
}