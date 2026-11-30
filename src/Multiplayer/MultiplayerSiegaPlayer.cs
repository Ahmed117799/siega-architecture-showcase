using Unity.Netcode;
using UnityEngine;

public class MultiplayerSiegaPlayer : SiegaPlayer
{
    public override void AddPiece(Piece piece)
    {
        AddPieceOnNetwork(piece);
    }

    public void AddPieceOnNetwork(Piece piece)
    {
        if (!IsServer) return;
        // Convert the C# object into a serializable NetworkObjectReference
        NetworkObjectReference pieceRef = piece.GetComponent<NetworkObject>();
        // Send it to all clients (including the host client)
        AddPieceClientRpc(pieceRef);
    }

    [ClientRpc]
    private void AddPieceClientRpc(NetworkObjectReference pieceRef)
    {
        // On every client, resolve the reference back into the C# object
        if (pieceRef.TryGet(out NetworkObject netObj))
        {
            if(!activePieces.Contains(netObj.GetComponent<Piece>()))
                activePieces.Add(netObj.GetComponent<Piece>());
            Debug.Log("[Client] Successfully linked Piece");
        }
        else
        {
            Debug.LogError("[Client] Failed to resolve NetworkObjectReference of Piece!");
        }
    }

    public override void RemovePiece(Piece piece)
    {
        RemovePieceOnNetwork(piece);
    }

    public void RemovePieceOnNetwork(Piece piece)
    {
        if (!IsServer) return;
        // Convert the C# object into a serializable NetworkObjectReference
        NetworkObjectReference pieceRef = piece.GetComponent<NetworkObject>();
        // Send it to all clients (including the host client)
        RemovePieceClientRpc(pieceRef);
    }

    [ClientRpc]
    private void RemovePieceClientRpc(NetworkObjectReference pieceRef)
    {
        // On every client, resolve the reference back into the C# object
        if (pieceRef.TryGet(out NetworkObject netObj))
        {
            if(activePieces.Contains(netObj.GetComponent<Piece>()))
                activePieces.Remove(netObj.GetComponent<Piece>());
            Debug.Log("[Client] Successfully Removed Piece");
        }
        else
        {
            Debug.LogError("[Client] Failed to resolve NetworkObjectReference of Piece!");
        }
    }
}
