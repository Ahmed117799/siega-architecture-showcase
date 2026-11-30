using System.Linq;
using Unity.Netcode;
using UnityEngine;
[RequireComponent(typeof(PieceCreator))]
public abstract class SiegaGameController : NetworkBehaviour
{
    public enum GameState { Init, Distribution, Play, Finished }
    [SerializeField] protected BoardLayout startingBoardLayout;
    public Board board;
    protected SiegaUIManager uiManager;

    protected PieceCreator pieceCreator;
    protected SiegaPlayer whitePlayer; 
    protected SiegaPlayer redPlayer;
    protected SiegaPlayer activePlayer;
    protected GameState state;
    protected int redRepeatedMoves;
    protected int whiteRepeatedMoves;
    protected int timesWhiteGotBlocked;

    protected abstract void SetGameState(GameState state);
    public abstract void TryToStartCurrentGame();
    public abstract void EndTurn();
    public abstract void EndGame();
    public abstract void CreatePieceAndInitialize(Vector2Int squareCoords, TeamColor teamColor);
    public abstract bool IsLocalPlayerTurn();
    protected abstract void ChangeActiveTeam();
    
    void Awake()
    {
        pieceCreator = GetComponent<PieceCreator>();
    }

    public void SetDependencies(Board board, SiegaUIManager uiManager)
    {
        this.board = board;
        this.uiManager = uiManager;
    }

    public void SetPlayers(SiegaPlayer redPlayer, SiegaPlayer whitePlayer)
    {
        this.whitePlayer = whitePlayer;
        this.redPlayer = redPlayer;
    }

    public void StartNewGame()
    {
        SetGameState(GameState.Init);
        TryToStartCurrentGame();
    }

    public void OnTryToStartCurrentGame()
    {
        CreatePiecesFromLayout(startingBoardLayout);
        activePlayer = redPlayer;
        SetGameState(GameState.Distribution);
        GenerateAllPossiblePlayerMoves(activePlayer);
        board.ShowSelectionSquares(activePlayer.activePieces.First().availableMoves, activePlayer.team);
        redRepeatedMoves = whiteRepeatedMoves = timesWhiteGotBlocked = 0;
    }

    public bool CanPerformMove()
    {
        if(!IsGameInProgress())
            return false;
        return true;
    }

    public void RestartGame()
    {
        DestroyPieces();
        board.OnGameRestarted();
        redPlayer.OnGameRestarted();
        whitePlayer.OnGameRestarted();
        StartNewGame();
    }

    private void DestroyPieces()
    {
        whitePlayer.activePieces.ForEach(p => Destroy(p.gameObject));
        redPlayer.activePieces.ForEach(p => Destroy(p.gameObject));
        board.piecesTakenOut.ForEach(p => Destroy(p.gameObject));
    }

    public bool IsGameInProgress()
    {
        return state == GameState.Distribution || state == GameState.Play;
    }

    public bool IsGameInDistribution()
    {
        return state == GameState.Distribution;
    }

    protected void CreatePiecesFromLayout(BoardLayout layout)
    {
        for(int i = 0; i < layout.GetPieceCount(); i++)
        {
            Vector2Int squareCoords = layout.GetSquareCoordsAtIndex(i);
            TeamColor teamColor = layout.GetSquareTeamColorAtIndex(i);
            CreatePieceAndInitialize(squareCoords, teamColor);
        }
    }

    public void GenerateAllPossiblePlayerMoves(SiegaPlayer player)
    {
        player.GenerateAllPossibleMoves();
    }

    public bool IsTeamTurnActive(TeamColor team)
    {
        return activePlayer.team == team;
    }

    protected void OnEndTurn()
    {
        GenerateAllPossiblePlayerMoves(activePlayer);
        GenerateAllPossiblePlayerMoves(GetOpponentToPlayer(activePlayer));
        if(CheckIfGameIsFinished())
            EndGame();
        else if(board.CanKeepMoving())
            return;
        else if(!GetOpponentToPlayer(activePlayer).CanMove())
            return;
        else
            ChangeActiveTeam();
    }

    private bool CheckIfGameIsFinished()
    {
        if(activePlayer.activePieces.Count <= 1 || GetOpponentToPlayer(activePlayer).activePieces.Count <= 1)
        {
            Debug.Log("Game Finished With Normal Case");
            // ToastManager.Instance.ShowToast("Game Finished With Normal Case");
            return true;
        }
        else if(IsTeamTurnActive(TeamColor.White) && !board.CanKeepMoving() && !redPlayer.CanMove() && !IsGameInDistribution())
        {
            Debug.Log("Game Finished Host is Blocked");
            // ToastManager.Instance.ShowToast("Game Finished Host is Blocked");
            return true;
        }
        else if(redRepeatedMoves >= 2 || whiteRepeatedMoves >= 2)
        {
            Debug.Log("Game Finished Repeated Moves");
            // ToastManager.Instance.ShowToast("Game Finished Repeated Moves");
            return true;
        }
        else if(timesWhiteGotBlocked >= 3)
        {
            Debug.Log("Game Finished Client Getting Blocked Exceeded The Limit");
            // ToastManager.Instance.ShowToast("Game Finished Client Getting Blocked Exceeded The Limit");
            return true;
        }
        return false;
    }

    public SiegaPlayer GetActivePlayer()
    {
        return activePlayer;
    }

    public SiegaPlayer GetOpponentToPlayer(SiegaPlayer player)
    {
        return player == whitePlayer ? redPlayer : whitePlayer;
    }
    public void EndDistribution()
    {
        SetGameState(GameState.Play);
        EndTurn();
    }

    public void OnPieceRemoved(Piece piece)
    {
        SiegaPlayer pieceOwner = piece.team == TeamColor.Red ? redPlayer : whitePlayer;
        pieceOwner.RemovePiece(piece);

    }

    public void IncreaseRepeatedMoves()
    {
        if(activePlayer == redPlayer)
            redRepeatedMoves++;
        else
            whiteRepeatedMoves++;
    }

    public void ResetRepeatedMoves()
    {
        if(activePlayer == redPlayer)
            redRepeatedMoves = 0;
        else
            whiteRepeatedMoves = 0;
    }

    public void IncreaseBlockedTimes()
    {
        timesWhiteGotBlocked++;
        Debug.Log($"Getting Blocked For {timesWhiteGotBlocked} Time");
    }

    public PieceCreator GetPieceCreator()
    {
        return GetComponent<PieceCreator>();
    }
}