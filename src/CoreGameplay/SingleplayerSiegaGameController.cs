using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Unity.Services.Matchmaker.Models;

public class SingleplayerSiegaGameController : SiegaGameController
{
    [SerializeField] private GameObject singleplayerPiecePrefab;
    protected override void SetGameState(GameState state)
    {
        this.state = state;
    }

    public override void TryToStartCurrentGame()
    {
        // Path format: "ChildName/GrandchildName"
        Transform grandchildTransform = board.transform.Find("Renderer/Border");

        if (grandchildTransform != null)
        {
            SpriteRenderer border = grandchildTransform.GetComponent<SpriteRenderer>();
            SiegaUIManager.Instance.SetSingleplayerBordBoarder(ref border);
        }
        
        OnTryToStartCurrentGame();
    }

    public override void EndTurn()
    {
        OnEndTurn();
    }

    public override void CreatePieceAndInitialize(Vector2Int squareCoords, TeamColor teamColor)
    {
        SingleplayerPiece newPiece = pieceCreator.CreatePiece(singleplayerPiecePrefab, board.GetBoardSize()).GetComponent<SingleplayerPiece>();
        newPiece.SetData(squareCoords, teamColor, board);

        Material teamMaterial = pieceCreator.GetTeamMaterial(teamColor);
        newPiece.SetMaterial(teamMaterial);
        
        SiegaPlayer currentPlayer = teamColor == TeamColor.Red ? redPlayer : whitePlayer;
        currentPlayer.AddPiece(newPiece);
    }

    public override bool IsLocalPlayerTurn()
    {
        return true;
    }

    public override void EndGame()
    {
        uiManager.OnGameFinished(activePlayer.team.ToString()); 
        SetGameState(GameState.Finished);
        Debug.Log("Game is ended");
    }

    protected override void ChangeActiveTeam()
    {
        activePlayer = activePlayer == whitePlayer ? redPlayer : whitePlayer;
    }
}
