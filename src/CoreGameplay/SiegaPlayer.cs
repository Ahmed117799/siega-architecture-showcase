using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public abstract class SiegaPlayer : NetworkBehaviour
{
    public TeamColor team{get; set;}
    public Board board{get; set;}
    public List<Piece> activePieces {get; private set;}

    public abstract void AddPiece(Piece piece);
    public abstract void RemovePiece(Piece piece);
    
    public void SetPlayer(TeamColor team, Board board)
    {
        this.team = team;
        this.board = board;
        activePieces = new List<Piece>();
    }

    public void GenerateAllPossibleMoves()
    {
        foreach(var piece in activePieces)
        { 
            piece.SelectAvaliableSquares();
        }
    }

    public bool CanMove()
    {
        foreach(var piece in activePieces)
        {
            if(piece.availableMoves.Count > 0)
                return true;
        }
        return false;
    }

    public void OnGameRestarted()
    {
        activePieces.Clear();
    }
}
