using System;
using Unity.Netcode;
using UnityEngine;

public class MultiplayerPiece : Piece
{
    private string discColor;
    public override void SetData(Vector2Int coords, TeamColor team, Board board)
    {
        SetDataOnNetwork(board, coords, team);
    }

    private void SetDataOnNetwork(Board board, Vector2Int coords, TeamColor team)
    {
        if (!IsServer) return;
        // Convert the C# object into a serializable NetworkObjectReference
        NetworkObjectReference boardRef = board.GetComponent<NetworkObject>();
        // Send it to all clients (including the host client)
        SetDataClientRpc(boardRef, coords, team);
    }

    [ClientRpc]
    private void SetDataClientRpc(NetworkObjectReference boardRef, Vector2Int coords, TeamColor team)
    {
        // On every client, resolve the reference back into the C# object
        if (boardRef.TryGet(out NetworkObject netObj))
        {
            this.team = team;
            occupiedSquare = coords;
            board = netObj.GetComponent<Board>();
            transform.position = board.CalculatePositionOutBoardFromCoords(coords);
            if(board.GetController() != null) HandleDeppendenciesSet(this, EventArgs.Empty);
            else board.OnDependenciesSet += HandleDeppendenciesSet;
            SiegaUIManager.Instance.OnDiscColorChanged += HandleDeppendenciesSet;
            Debug.Log("[Client] Successfully linked Piece Data");
        }
        else
        {
            Debug.LogError("[Client] Failed to resolve NetworkObjectReference of Piece Data!");
        }
    }

    private void HandleDeppendenciesSet(object sender, EventArgs e)
    {
        if(NetworkMaster.Instance.IsHost)
        {
            // TeamColor is Red
            discColor = PlayerPrefs.GetString("DiscColor");
            if(team == TeamColor.Red)
            {
                // Player Piece
                if (discColor == LocalizationManager.Instance.GetText("redTxt"))
                {
                    Material teamMaterial = board.GetController().GetPieceCreator().GetTeamMaterial(TeamColor.Red);
                    SetMaterial(teamMaterial);
                }
                else
                {
                    Material teamMaterial = board.GetController().GetPieceCreator().GetTeamMaterial(TeamColor.White);
                    SetMaterial(teamMaterial);
                }
            }
            else
            {
                // Opponent Piece
                if (discColor == LocalizationManager.Instance.GetText("redTxt"))
                {
                    Material teamMaterial = board.GetController().GetPieceCreator().GetTeamMaterial(TeamColor.White);
                    SetMaterial(teamMaterial);
                }
                else
                {
                    Material teamMaterial = board.GetController().GetPieceCreator().GetTeamMaterial(TeamColor.Red);
                    SetMaterial(teamMaterial);
                }
            }
        }
        else
        {
            // TeamColor is White
            discColor = PlayerPrefs.GetString("DiscColor");
            if(team == TeamColor.White)
            {
                // Player Piece
                if (discColor == LocalizationManager.Instance.GetText("redTxt"))
                {
                    Material teamMaterial = board.GetController().GetPieceCreator().GetTeamMaterial(TeamColor.Red);
                    SetMaterial(teamMaterial);
                }
                else
                {
                    Material teamMaterial = board.GetController().GetPieceCreator().GetTeamMaterial(TeamColor.White);
                    SetMaterial(teamMaterial);
                }
            }
            else
            {
                // Opponent Piece
                if (discColor == LocalizationManager.Instance.GetText("redTxt"))
                {
                    Material teamMaterial = board.GetController().GetPieceCreator().GetTeamMaterial(TeamColor.White);
                    SetMaterial(teamMaterial);
                }
                else
                {
                    Material teamMaterial = board.GetController().GetPieceCreator().GetTeamMaterial(TeamColor.Red);
                    SetMaterial(teamMaterial);
                }
            }
        }
    }
}
