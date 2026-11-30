using System;
using System.Collections.Generic;

public static class AlphaBetaSolver
{
    public struct MoveEvaluation
    {
        public Move BestMove;
        public int Score;
    }

    // Finds the best move using Minimax with Alpha-Beta Pruning.
    public static MoveEvaluation GetBestMove(IBoardState state, int maxDepth, bool isMaximizing, SiegaPlayer activePlayer)
    {
        Move bestMove = new Move(-1, -1);
        int alpha = int.MinValue;
        int beta = int.MaxValue;

        List<Move> validMoves = state.GetLegalMoves(activePlayer);
        if (validMoves.Count == 0) return new MoveEvaluation { BestMove = new Move(-1, -1), Score = 0 };

        int bestValue = isMaximizing ? int.MinValue : int.MaxValue;

        foreach (Move move in validMoves)
        {
            IBoardState nextState = state.Clone();
            nextState.ApplyMove(move);

            // If move grants another turn to same player, do NOT decrease depth or flip maximizer
            int nextDepth = nextState.KeepMoving ? maxDepth : maxDepth - 1;
            bool nextMaximizer = nextState.KeepMoving ? isMaximizing : !isMaximizing;

            int value = Minimax(nextState, nextDepth, alpha, beta, nextMaximizer, activePlayer);

            if (isMaximizing && value > bestValue)
            {
                bestValue = value;
                bestMove = move;
                alpha = Math.Max(alpha, bestValue);
            }
            else if (!isMaximizing && value < bestValue)
            {
                bestValue = value;
                bestMove = move;
                beta = Math.Min(beta, bestValue);
            }

            if (beta <= alpha) break; // Prune
        }

        return new MoveEvaluation { BestMove = bestMove, Score = bestValue };
    }

    private static int Minimax(IBoardState state, int depth, int alpha, int beta, bool isMaximizing, SiegaPlayer activePlayer)
    {
        if (depth == 0 || state.IsTerminal())
        {
            return state.EvaluateHeuristic();
        }

        List<Move> legalMoves = state.GetLegalMoves(activePlayer);

        if (isMaximizing)
        {
            int maxEval = int.MinValue;
            foreach (Move move in legalMoves)
            {
                IBoardState nextState = state.Clone();
                nextState.ApplyMove(move);

                int nextDepth = nextState.KeepMoving ? depth : depth - 1;
                bool nextMax = nextState.KeepMoving ? true : false;

                int eval = Minimax(nextState, nextDepth, alpha, beta, nextMax, activePlayer);
                maxEval = Math.Max(maxEval, eval);
                alpha = Math.Max(alpha, maxEval);
                if (beta <= alpha) break;
            }
            return maxEval;
        }
        else
        {
            int minEval = int.MaxValue;
            foreach (Move move in legalMoves)
            {
                IBoardState nextState = state.Clone();
                nextState.ApplyMove(move);

                int nextDepth = nextState.KeepMoving ? depth : depth - 1;
                bool nextMax = nextState.KeepMoving ? false : true;

                int eval = Minimax(nextState, nextDepth, alpha, beta, nextMax, activePlayer);
                minEval = Math.Min(minEval, eval);
                beta = Math.Min(beta, minEval);
                if (beta <= alpha) break;
            }
            return minEval;
        }
    }
}