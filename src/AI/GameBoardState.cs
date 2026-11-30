using System;
using System.Collections.Generic;
using UnityEngine;

public class GameBoardState : IBoardState
{
    public int[] BoardGrid;
    public bool IsAiTurn;
    public int MustMovePieceIndex = -1; // -1 means any piece, otherwise restricts to capturing piece
    public bool KeepMoving {get; private set;}
    int Board_Size;

    public GameBoardState(int[] grid, bool isAiTurn, int mustMovePieceIndex = -1)
    {
        // Index = Tile ID, Value = (0 = empty, 1 = AI, 2 = Player)
        // 20 21 22 23 24 
        // 15 16 17 18 19 
        // 10 11 12 13 14 
        // 5  6  7  8  9
        // 0  1  2  3  4
        BoardGrid = (int[])grid.Clone();
        IsAiTurn = isAiTurn;

        Board_Size = 5;
        if(grid.Length > 25 && grid.Length < 49)
            Board_Size = 7;
        else if(grid.Length > 49)
            Board_Size = 9;

        MustMovePieceIndex = mustMovePieceIndex;
    }

    public void ApplyMove(Move move)
    {
        UpdateBoardGridOnPieceMove(move);
        TryToTakeOppsitePiece(move);
        // Handle Turn
        bool earnedExtraTurn = false;
        KeepMoving = false;

        if (KeepMoving)
        {
            earnedExtraTurn = true;
            MustMovePieceIndex = move.To; // Lock next move to this piece
        }

        if (!earnedExtraTurn)
        {
            IsAiTurn = !IsAiTurn;
            MustMovePieceIndex = -1;
        }
        
        move.IsCapture = KeepMoving;
    }
    public IBoardState Clone()
    {
        return new GameBoardState(BoardGrid, IsAiTurn);
    }

    public int EvaluateHeuristic()
    {
        int aiPieceCount = 0;
        int playerPieceCount = 0;
        for(int i = 0; i < BoardGrid.Length; i++)
        {
            if(BoardGrid[i] == 1) aiPieceCount++;
            else if(BoardGrid[i] == 2) playerPieceCount++;
        }
        return aiPieceCount - playerPieceCount;
    }

    public List<Move> GetLegalMoves(SiegaPlayer player)
    {
        List<Move> moves = new List<Move>();
        foreach(Piece piece in player.activePieces)
        {
            // If in a chain-capture state, only evaluate the piece that captured
            if (MustMovePieceIndex != -1 && GetIndexFromCoords(piece.occupiedSquare) != MustMovePieceIndex) continue;
            foreach(Vector2Int move in piece.availableMoves)
                moves.Add(new Move(GetIndexFromCoords(piece.occupiedSquare), GetIndexFromCoords(move)));
        }
        return moves;
    }

    private void TryToTakeOppsitePiece(Move move)
    {
        if(IsIndexAreInBoard(move.To + 1) && IsIndexAreInBoard(move.To + 2))
        {
            if(GetPieceInSquare(move.To + 1) != 0 && GetPieceInSquare(move.To + 2) != 0 
            && !IsFromSameTeam(move.To + 1, IsAiTurn ? 1 : 2) && IsFromSameTeam(move.To + 2, IsAiTurn ? 1 : 2))
            {
                TakePieceOut(move.To + 1);
            }
        }
        if(IsIndexAreInBoard(move.To - 1) && IsIndexAreInBoard(move.To - 2))
        {
            if(GetPieceInSquare(move.To - 1) != 0 && GetPieceInSquare(move.To - 2) != 0 
            && !IsFromSameTeam(move.To - 1, IsAiTurn ? 1 : 2) && IsFromSameTeam(move.To - 2, IsAiTurn ? 1 : 2))
            {
                TakePieceOut(move.To - 1);
            }
        }
        if(IsIndexAreInBoard(move.To + Board_Size) && IsIndexAreInBoard(move.To + 2 * Board_Size))
        {
            if(GetPieceInSquare(move.To + Board_Size) != 0 && GetPieceInSquare(move.To + 2 * Board_Size) != 0 
            && !IsFromSameTeam(move.To + Board_Size, IsAiTurn ? 1 : 2) && IsFromSameTeam(move.To + 2 * Board_Size, IsAiTurn ? 1 : 2))
            {
                TakePieceOut(move.To + Board_Size);
            }
        }
        if(IsIndexAreInBoard(move.To - Board_Size) && IsIndexAreInBoard(move.To - 2 * Board_Size))
        {
            if(GetPieceInSquare(move.To - Board_Size) != 0 && GetPieceInSquare(move.To - 2 * Board_Size) != 0 
            && !IsFromSameTeam(move.To - Board_Size, IsAiTurn ? 1 : 2) && IsFromSameTeam(move.To - 2 * Board_Size, IsAiTurn ? 1 : 2))
            {
                TakePieceOut(move.To - Board_Size);
            }
        }
    }

    private int GetIndexFromCoords(Vector2Int coords)
    {
        return coords.x * Board_Size + coords.y;
    }

    private bool IsIndexAreInBoard(int index)
    {
        int x = index / Board_Size;
        int y = index % Board_Size;
        return IsCoordsInBoard(new Vector2Int(x, y));
    }

    private int GetPieceInSquare(int index)
    {
        return BoardGrid[index];
    }

    private bool IsFromSameTeam(int index, int value)
    {
        return BoardGrid[index] == value;
    }

    private void TakePieceOut(int index)
    {
        KeepMoving = true;
        BoardGrid[index] = 0;
    }

    private void UpdateBoardGridOnPieceMove(Move move)
    {
        BoardGrid[move.To] = BoardGrid[move.From];
        BoardGrid[move.From] = 0;
    }
    private bool IsCoordsInBoard(Vector2Int coords)
    {
        if(coords.x < 0 || coords.y < 0 || coords.x >= Board_Size || coords.y >= Board_Size)
           return false;
        return true;
    }

    public bool IsTerminal()
    {
        int aiPieceCount = 0;
        int playerPieceCount = 0;
        for(int i = 0; i < BoardGrid.Length; i++)
        {
            if(BoardGrid[i] == 1) aiPieceCount++;
            else if(BoardGrid[i] == 2) playerPieceCount++;
        }
        return aiPieceCount <= 1 || playerPieceCount <= 1;
    }
}
