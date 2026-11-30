using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;

public class AIBotController : NetworkBehaviour
{
    public enum AIDifficulty { Easy, Medium, Hard }

    [Header("AI Settings")]
    [SerializeField] private AIDifficulty difficulty = AIDifficulty.Hard;
    [SerializeField] private float minHumanDelaySeconds = 1.2f;
    [SerializeField] private float maxHumanDelaySeconds = 3.0f;

    [Header("Difficulty Configs")]
    [Range(0f, 1f)] [SerializeField] private float blunderChanceEasy = 0.35f;
    [Range(0f, 1f)] [SerializeField] private float blunderChanceMedium = 0.10f;

    private bool isAiActive = false;
    private MultiplayerSiegaGameController controller;

    public void ActivateBot()
    {
        isAiActive = true;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        controller.OnTurnChanged += HandleTurnChanged;
        Debug.Log("Bot is Active");
    }

    public void DeactivateBot()
    {
        if (!IsServer) return;

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
        controller.OnTurnChanged -= HandleTurnChanged;
    }

    public void SetDependency(MultiplayerSiegaGameController oController)
    {
        Debug.Log("Set Bot Dependency");
        controller = oController;
    }

    private void OnClientDisconnected(ulong clientId)
    {

    }

    // Turn Lifecycle

    private void HandleTurnChanged(object sender, EventArgs e)
    {
        Debug.Log($"Handling Turn Change, Player {controller.GetActivePlayer().team} Turn");
        if (!isAiActive) return;

        if (controller.GetActivePlayer().team == TeamColor.White)
        {
            TriggerAITurn();
        }
    }

    private void TriggerAITurn()
    {
        if(controller.IsGameInDistribution())
        {
            RunDistributionInSequence();
        }
        else
        {
            StartCoroutine(ExecuteAITurnRoutine());
        }
    }

    private async void RunDistributionInSequence()
    {
        // First coroutine runs and finishes completely
        await ExecuteAIDistributionTurn();

        // Second coroutine starts only after the first one completes
        await ExecuteAIDistributionTurn();
    }

    private async Task ExecuteAIDistributionTurn()
    {
        Debug.Log("Handling Bot Turn From Distributing");
        // Get The Empty Squares On Board
        float thinkDelay = UnityEngine.Random.Range(minHumanDelaySeconds, maxHumanDelaySeconds);
        await Task.Delay((int)(thinkDelay * 1000));
        List<Vector2Int> availableTiles = new List<Vector2Int>();
        for (int i = 0; i < controller.board.GetBoardSize(); i++)
        {
            for (int j = 0; j < controller.board.GetBoardSize(); j++)
            {
                if (controller.board.GetPieceOnSquare(new Vector2Int(i, j)) == null)
                {
                    if (i == controller.board.GetBoardSize() / 2 && j == controller.board.GetBoardSize() / 2 && i == j)
                        continue;
                    else
                        availableTiles.Add(new Vector2Int(i, j));
                }
            }
        }
        // Select Random One Of Them
        // Get The Vector3 Position of it 
        if(availableTiles.Count > 0)
        {
            Vector3 inputPosition = controller.board.CalculatePositionOnBoardFromCoords(availableTiles[UnityEngine.Random.Range(0, availableTiles.Count - 1)]);
            // Call OnSquareSelected(Vector3 inputPosition)
            controller.board.SetSquareSelected(inputPosition);
            await Task.Delay(500);
            controller.board.SetSquareSelected(inputPosition);
        }
    }

    private IEnumerator ExecuteAITurnRoutine()
    {
        bool keepMoving = true;
        while (keepMoving)
        {
            Debug.Log("Handling Bot Turn From Moving");
            // 1. Simulate human delay
            float thinkDelay = UnityEngine.Random.Range(minHumanDelaySeconds, maxHumanDelaySeconds);
            float startTime = Time.time;

            // 2. Offload Minimax computation to a background thread to prevent frame drops
            IBoardState currentBoard = controller.ExtractStateFromLiveGame(isAiTurn: true);
            (int searchDepth, float blunderProbability) = GetDifficultyParameters();

            Task<AlphaBetaSolver.MoveEvaluation> searchTask = Task.Run(() =>
                AlphaBetaSolver.GetBestMove(currentBoard, searchDepth, isMaximizing: true, controller.GetActivePlayer())
            );

            while (!searchTask.IsCompleted)
            {
                yield return null;
            }

            AlphaBetaSolver.MoveEvaluation result = searchTask.Result;
            Move move = result.BestMove;

            // 3. Difficulty Scaling: Check if AI should intentionally make a suboptimal move (blunder)
            if (UnityEngine.Random.value < blunderProbability)
            {
                List<Move> legalMoves = currentBoard.GetLegalMoves(controller.GetActivePlayer());
                if (legalMoves.Count > 1)
                {
                    legalMoves.Remove(move); // Pick a non-optimal move
                    move = legalMoves[UnityEngine.Random.Range(0, legalMoves.Count)];
                }
            }

            // 4. Ensure total delay matches natural human latency
            float elapsedTime = Time.time - startTime;
            if (elapsedTime < thinkDelay)
            {
                yield return new WaitForSeconds(thinkDelay - elapsedTime);
            }

            // 5. Submit move via server state pipeline
            keepMoving = controller.ExecuteMoveOnRealBoard(move);
        }
    }

    // Difficulty Controls

    private (int depth, float blunderChance) GetDifficultyParameters()
    {
        return difficulty switch
        {
            AIDifficulty.Easy => (depth: 2, blunderChance: blunderChanceEasy),
            AIDifficulty.Medium => (depth: 4, blunderChance: blunderChanceMedium),
            AIDifficulty.Hard => (depth: 6, blunderChance: 0f),
            _ => (depth: 3, blunderChance: 0.1f)
        };
    }
}