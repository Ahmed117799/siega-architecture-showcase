using System.Collections.Generic;
using UnityEngine;

public interface IBoardState
{
    bool KeepMoving { get; }
    List<Move> GetLegalMoves(SiegaPlayer player);
    void ApplyMove(Move move);
    bool IsTerminal();
    int EvaluateHeuristic(); // Positive score favours Maximizer, negative favours Minimizer
    IBoardState Clone();
}

public class Move
{
    public int From;
    public int To;
    public bool IsCapture;
    public Move(int f, int t)
    {
        From = f;
        To = t;
    }
}