using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

public class PieceMove
    {
        public Vector2Int from;
        public Vector2Int to;

        public bool IsMoveEqual(PieceMove move)
        {
            return from == move.from && to == move.to;
        }
    }
[RequireComponent(typeof(SquareSelectorCreator))]
public abstract class Board : NetworkBehaviour
{
    [SerializeField] private int BOARD_SIZE;
    private float squareSize;
    [SerializeField] private Transform bottomLeftSquare;
    [SerializeField] private Transform bottomLeftSquarePlusOne;
    [SerializeField] private Transform boardBottomLeft;

    private Piece[,] grid;
    private Piece selectedPiece;
    protected SiegaGameController siegaGameController;
    private SquareSelectorCreator squareSelector;

    private Vector2Int selectedSquare;

    private Stack<PieceMove> redMoves;
    private Stack<PieceMove> whiteMoves;

    public bool keepMoving;
    private Piece movingPiece;

    [HideInInspector] public List<Piece> piecesTakenOut;

    public abstract void SelectedPieceMoved(Vector2Int coords);
    public abstract void SetSelectedPiece(Vector2Int coords);
    public abstract void SetSquareSelected(Vector3 inputPosition);
    public abstract void HighlightSquare(Vector2Int coords);
    public abstract void ShowSelectionSquares(List<Vector2Int> selections, TeamColor team);
    public abstract void ClearSelection();

    public event EventHandler OnDependenciesSet;

    private void Awake()
    {
        squareSize = CalculateSquareSize();
        squareSelector = GetComponent<SquareSelectorCreator>();
        CreateGrid();
        redMoves = new Stack<PieceMove>();
        whiteMoves = new Stack<PieceMove>();
        keepMoving = false;
        movingPiece = null;
        piecesTakenOut = new List<Piece>();
    }

    public void SetDependencies(SiegaGameController siegaGameController)
    {
        this.siegaGameController = siegaGameController;
    }

    private void CreateGrid()
    {
        grid = new Piece[BOARD_SIZE, BOARD_SIZE];
    }

    private float CalculateSquareSize()
    {
        return (bottomLeftSquare.position.x - bottomLeftSquarePlusOne.position.x) * -1;
    }

    public Vector3 CalculatePositionOnBoardFromCoords(Vector2Int coords)
    {
        return bottomLeftSquare.position + new Vector3(coords.x * squareSize, coords.y * squareSize, 0f);
    }

    public Vector3 CalculatePositionOutBoardFromCoords(Vector2Int coords)
    {
        float distance = squareSize / (BOARD_SIZE * BOARD_SIZE / 6) ;
        if(coords.y > 1)
        {
            return boardBottomLeft.position + new Vector3(coords.x * distance * -1 + (coords.y - 2) * squareSize, coords.y * squareSize, 0f);
        }
        else
           return boardBottomLeft.position + new Vector3(coords.x * distance, coords.y * squareSize, 0f);
    }

    public void OnGameRestarted()
    {
        selectedPiece = null;
        CreateGrid();
    }

    public bool HasPiece(Piece piece)
    {
        for(int i = 0; i < BOARD_SIZE; i++)
        {
            for(int j = 0; j < BOARD_SIZE; j++)
            {
                if(grid[i, j] == piece)
                   return true;
            }
        }
        return false;
    }

    public Vector2Int CalculateCoordsFromPositionOnBoard(Vector3 inputPosition)
    {
        int x = Mathf.RoundToInt(transform.InverseTransformPoint(inputPosition).x / squareSize) + Mathf.RoundToInt(BOARD_SIZE / 2);
        int y = Mathf.RoundToInt(transform.InverseTransformPoint(inputPosition).y / squareSize) + Mathf.RoundToInt(BOARD_SIZE / 2);
        return new Vector2Int(x, y);
    }

    public void OnSquareSelected(Vector3 inputPosition)
    {
        if(!siegaGameController.CanPerformMove())
            return;
        if(!siegaGameController.IsGameInDistribution())
        {
            //Play State
            Vector2Int coords = CalculateCoordsFromPositionOnBoard(inputPosition);
            Piece piece = GetPieceOnSquare(coords);
            if (selectedPiece)
            {
                if (piece != null && selectedPiece == piece)
                    DeselectPiece();
                else if (piece != null && selectedPiece != piece && siegaGameController.IsTeamTurnActive(piece.team))
                {
                    SelectPiece(coords);
                    GameEvents.TriggerPieceSelected(coords);
                }
                else if (selectedPiece.CanMoveTo(coords))
                {
                    SelectedPieceMoved(coords);
                }
            }
            else
            {
                if (piece != null && siegaGameController.IsTeamTurnActive(piece.team))
                {
                    SelectPiece(coords);
                    GameEvents.TriggerPieceSelected(coords);
                }
            }
        }
        else
        {
            //Distribution State
            Vector2Int coords = CalculateCoordsFromPositionOnBoard(inputPosition);
            if(coords.x == BOARD_SIZE /2 && coords.y == BOARD_SIZE / 2) return;
            if (selectedPiece)
            {
                if (coords == selectedSquare && !GetPieceOnSquare(coords))
                {
                    SelectedPieceMoved(coords);
                }
                else
                {
                    if(CheckIfCoordsAreOnBoard(coords))
                    {
                        HighlightSquare(coords);
                        selectedSquare = coords;
                        GameEvents.TriggerSquareSelected(coords);
                    }
                    else
                    {
                        ShowSelectionSquares(selectedPiece.availableMoves, siegaGameController.GetActivePlayer().team); 
                        DeselectPiece();
                    }
                }
            }
            else
            {
                if(CheckIfCoordsAreOnBoard(coords))
                {
                    selectedSquare = coords;
                }
                else
                {
                    ShowSelectionSquares(siegaGameController.GetActivePlayer().activePieces.First().availableMoves, siegaGameController.GetActivePlayer().team);
                    return;
                }
                HighlightSquare(coords);
                Piece piece = siegaGameController.GetActivePlayer().activePieces[BOARD_SIZE * BOARD_SIZE / 2 - 1 - CalculateTeamePiecesOnBoard(siegaGameController.GetActivePlayer().team)];
                SelectPieceWithPiece(piece);
                GameEvents.TriggerSquareSelected(coords);
            }
        }
        
    }

    private void UpdateBoardOnDistrbution()
    {
        int playerPieceCount = CalculateTeamePiecesOnBoard(siegaGameController.GetActivePlayer().team);
        int opponentPieceCount = CalculateTeamePiecesOnBoard(siegaGameController.GetOpponentToPlayer(siegaGameController.GetActivePlayer()).team);

        if(playerPieceCount == BOARD_SIZE * BOARD_SIZE / 2 && opponentPieceCount == BOARD_SIZE * BOARD_SIZE / 2)
        {
            siegaGameController.EndDistribution();
        }
        else if(playerPieceCount % 2 != 0 || 
            (playerPieceCount % 2 == 0 && playerPieceCount == opponentPieceCount && siegaGameController.GetActivePlayer().team == TeamColor.Red) ||
            (playerPieceCount % 2 == 0 && playerPieceCount == 0))
        {
            siegaGameController.GenerateAllPossiblePlayerMoves(siegaGameController.GetActivePlayer());
            ShowSelectionSquares(siegaGameController.GetActivePlayer().activePieces[BOARD_SIZE * BOARD_SIZE / 2 - 1 - playerPieceCount].availableMoves, siegaGameController.GetActivePlayer().team);
        }
        else
        {
            //Change Turn
            if(NetworkManager.Singleton.IsListening)
            {
                siegaGameController.GetComponent<MultiplayerSiegaGameController>().StopTurnTimer();
                EndTurn();
                siegaGameController.GetComponent<MultiplayerSiegaGameController>().StartTurnTimer();
            }
            else
            {
                EndTurn();
            }
            playerPieceCount = CalculateTeamePiecesOnBoard(siegaGameController.GetActivePlayer().team);
            opponentPieceCount = CalculateTeamePiecesOnBoard(siegaGameController.GetOpponentToPlayer(siegaGameController.GetActivePlayer()).team);
            if(siegaGameController.GetActivePlayer().team == TeamColor.White && opponentPieceCount == BOARD_SIZE * BOARD_SIZE / 2 
            && (playerPieceCount == BOARD_SIZE * BOARD_SIZE / 2 - 2 || opponentPieceCount == BOARD_SIZE * BOARD_SIZE / 2))
            {
                // This Was AutomaticallySetLastTwoPiecesOnBoard But Changed For Multiplayer as Following
                // The Second AND Condition and Second Part of OR Condition is Added For The Multiplayer 
                // (if Player Timer is Expired During Dist. a player will have more than 2 pieces at the end)
                AutomaticallySetLastPiecesOnBoard();
            }
            else if(siegaGameController.GetActivePlayer().team == TeamColor.Red && opponentPieceCount == BOARD_SIZE * BOARD_SIZE / 2 
            && (playerPieceCount == BOARD_SIZE * BOARD_SIZE / 2 - 2 || opponentPieceCount == BOARD_SIZE * BOARD_SIZE / 2))
            {
                // This Was AutomaticallySetLastTwoPiecesOnBoard But Changed For Multiplayer as Following
                // The Second AND Condition and Second Part of OR Condition is Added For The Multiplayer 
                // (if Player Timer is Expired During Dist. a player will have more than 2 pieces at the end)
                AutomaticallySetLastPiecesOnBoard();
            }
            else
            {
                siegaGameController.GenerateAllPossiblePlayerMoves(siegaGameController.GetActivePlayer());
                ShowSelectionSquares(siegaGameController.GetActivePlayer().activePieces[BOARD_SIZE * BOARD_SIZE / 2 - 1 - playerPieceCount].availableMoves, siegaGameController.GetActivePlayer().team);
            }
        }
    }

    private void AutomaticallySetLastPiecesOnBoard()
    {
        int lastPiecesCount = GetActivePlayer().activePieces.Count - CalculateTeamePiecesOnBoard(GetActivePlayer().team);
        for(int i = 0; i < lastPiecesCount; i++)
        {
            Piece piece = siegaGameController.GetActivePlayer().activePieces[BOARD_SIZE * BOARD_SIZE / 2 - 1 - CalculateTeamePiecesOnBoard(siegaGameController.GetActivePlayer().team)];
            SelectPieceWithPiece(piece);
            Vector2Int coords = FirstEmptySquare();
            SetPieceOnBoard(coords, selectedPiece);
            selectedPiece.MovePiece(coords);
            DeselectPiece();
            UpdateBoardOnDistrbution();
        }
    }

    protected void OnHighlightSquare(Vector2Int coords)
    {
        if(CheckIfCoordsAreOnBoard(coords) && grid[coords.x, coords.y] == null)
            squareSelector.ShowSelectedSquareHighlighting(CalculatePositionOnBoardFromCoords(coords), GetBoardIndex(), siegaGameController.GetActivePlayer().team);
    }

    private int GetBoardIndex()
    {
        // Return index to highlight squares with board stroke color
        // It Returns int From 0 to 4 For Represents The Stage 
        // Number 5 Could be for the Tournament
        switch (SiegaUIManager.Instance.GetCurrentStage())
        {
            //5x5 Normal
            case 0:
            case 1:
                return 0;
            //5x5 Advanced
            case 2:
            case 3:
                return 1;
            //5x5 Elite
            case 4:
            case 5:
                return 2;
            //5x5 Royal
            case 6:
            case 7:
                return 3;
            //5x5 Ultimate
            case 8:
            case 9:
                return 4;
            default:
                return 0;
        }
    }

    public void OnSelectedPieceMoved(Vector2Int coords)
    {
        if(siegaGameController.IsGameInDistribution())
        {
            SetPieceOnBoard(coords, selectedPiece);
            selectedPiece.MovePiece(coords);
            DeselectPiece();
            UpdateBoardOnDistrbution();
            GameEvents.TriggerPieceDistributed(GetPieceOnSquare(coords).team, coords);
        }
        else
        {
            movingPiece = selectedPiece;
            keepMoving = false;

            PushMove(selectedPiece.team, selectedPiece.occupiedSquare, coords);

            if (RepeatedMove())
                siegaGameController.IncreaseRepeatedMoves();
            else 
                siegaGameController.ResetRepeatedMoves();

            UpdateBoardOnPieceMove(coords, selectedPiece.occupiedSquare, selectedPiece, null);
            
            GameEvents.TriggerPieceMoved(selectedPiece.occupiedSquare, coords);

            selectedPiece.MovePiece(coords);

            TryToTakeOppositePiece(coords, selectedPiece);

            DeselectPiece();

            if(NetworkManager.Singleton.IsListening)
            {
                siegaGameController.GetComponent<MultiplayerSiegaGameController>().StopTurnTimer();
                EndTurn();
                siegaGameController.GetComponent<MultiplayerSiegaGameController>().StartTurnTimer();
            }
            else
            {
                EndTurn();
            }
        }
    }

    public void OnSetSelectedPiece(Vector2Int coords)
    {
        Piece piece = GetPieceOnSquare(coords);
        Debug.Log("From OnSetSelectedPiece()" + (piece == null ? " Empty Coords" : ""));
        selectedPiece = piece;
    }

    private void PushMove(TeamColor team, Vector2Int fromCoords, Vector2Int toCoords)
    {
        PieceMove move = new PieceMove
        {
            from = fromCoords,
            to = toCoords
        };
        if (team == TeamColor.Red)
            redMoves.Push(move);
        else
            whiteMoves.Push(move);

    }

    private bool RepeatedMove()
    {
        PieceMove[] moves = new PieceMove[3];
        if((siegaGameController.GetActivePlayer().team == TeamColor.Red && redMoves.Count >= 3) ||
            (siegaGameController.GetActivePlayer().team == TeamColor.White && whiteMoves.Count >= 3))
        {
            for (int i = 0; i < 3; i++)
                moves[i] = siegaGameController.GetActivePlayer().team == TeamColor.Red ? redMoves.Pop() : whiteMoves.Pop();
            if (moves[0].IsMoveEqual(moves[2]))
                return true;
            else
            {
                for (int i = 1; i == 0; i--)
                    if (siegaGameController.GetActivePlayer().team == TeamColor.Red)
                        redMoves.Push(moves[i]);
                    else
                        whiteMoves.Push(moves[i]);
                return false;
            }
        }
        else
            return false;
        
    }

    private void TryToTakeOppositePiece(Vector2Int coords, Piece piece)
    {
        Debug.Log($"Try To Take Opposite Pieces For {coords} and Piece is {piece}");
        if(CheckIfCoordsAreOnBoard(coords + new Vector2Int(0, 1)) && CheckIfCoordsAreOnBoard(coords + new Vector2Int(0, 2)))
        {
            if(GetPieceOnSquare(coords + new Vector2Int(0, 2)) && GetPieceOnSquare(coords + new Vector2Int(0, 1)) &&
                GetPieceOnSquare(coords + new Vector2Int(0, 2)).IsFromSameTeam(piece) && !GetPieceOnSquare(coords + new Vector2Int(0, 1)).IsFromSameTeam(piece))
            {
                TakePieceOut(grid[coords.x, coords.y + 1]);
            }
        }
        if(CheckIfCoordsAreOnBoard(coords + new Vector2Int(0, -1)) && CheckIfCoordsAreOnBoard(coords + new Vector2Int(0, -2)))
        {
            if(GetPieceOnSquare(coords + new Vector2Int(0, -2)) && GetPieceOnSquare(coords + new Vector2Int(0, -1)) && 
                GetPieceOnSquare(coords + new Vector2Int(0, -2)).IsFromSameTeam(piece) && !GetPieceOnSquare(coords + new Vector2Int(0, -1)).IsFromSameTeam(piece))
            {
                TakePieceOut(grid[coords.x, coords.y - 1]);
            }
        }
        if(CheckIfCoordsAreOnBoard(coords + new Vector2Int(1, 0)) && CheckIfCoordsAreOnBoard(coords + new Vector2Int(2, 0)))
        {
            if(GetPieceOnSquare(coords + new Vector2Int(2, 0)) && GetPieceOnSquare(coords + new Vector2Int(1, 0)) && 
                GetPieceOnSquare(coords + new Vector2Int(2, 0)).IsFromSameTeam(piece) && !GetPieceOnSquare(coords + new Vector2Int(1, 0)).IsFromSameTeam(piece))
            {
                TakePieceOut(grid[coords.x + 1, coords.y]);
            }
        }
        if(CheckIfCoordsAreOnBoard(coords + new Vector2Int(-1, 0)) && CheckIfCoordsAreOnBoard(coords + new Vector2Int(-2, 0)))
        {
            if(GetPieceOnSquare(coords + new Vector2Int(-2, 0)) && GetPieceOnSquare(coords + new Vector2Int(-1, 0)) && 
                GetPieceOnSquare(coords + new Vector2Int(-2, 0)).IsFromSameTeam(piece) && !GetPieceOnSquare(coords + new Vector2Int(-1, 0)).IsFromSameTeam(piece))
            {
                TakePieceOut(grid[coords.x - 1, coords.y]);
            }
        }
    }

    private void EndTurn()
    {
        siegaGameController.EndTurn();
    }

    private void UpdateBoardOnPieceMove(Vector2Int newCoords, Vector2Int oldCoords, Piece newPiece, Piece oldPiece)
    {
        grid[oldCoords.x, oldCoords.y] = oldPiece;
        grid[newCoords.x, newCoords.y] = newPiece;
    }

    private void TakePieceOut(Piece piece)
    {
        keepMoving = true;
        piecesTakenOut.Add(piece);
        grid[piece.occupiedSquare.x, piece.occupiedSquare.y] = null;
        int x = BOARD_SIZE * BOARD_SIZE / 2 - siegaGameController.GetOpponentToPlayer(siegaGameController.GetActivePlayer()).activePieces.Count;
        int y = piece.team == TeamColor.White ? 0 : BOARD_SIZE + 1;
        GameEvents.TriggerPieceCaptured(piece, piece.occupiedSquare);
        siegaGameController.OnPieceRemoved(piece);
        piece.MovePieceOut(new Vector2Int(x, y));
    }

    public void RetakePieceIn(Piece piece, Vector2Int toCoords)
    {
        // Use For Tutorial Back Button
        Debug.Log($"Return Captured Piece to {toCoords}");
        keepMoving = false;
        piecesTakenOut.Remove(piece);
        grid[toCoords.x, toCoords.y] = piece;
        if (piece.team == siegaGameController.GetActivePlayer().team)
            siegaGameController.GetActivePlayer().AddPiece(piece);
        else 
            siegaGameController.GetOpponentToPlayer(siegaGameController.GetActivePlayer()).AddPiece(piece);
        piece.MovePiece(toCoords);
    }

    public void SelectPiece(Vector2Int coords)
    {
        Debug.Log("From SelectPiece()");
        Piece piece = GetPieceOnSquare(coords);
        SetSelectedPiece(coords);
        if(siegaGameController.IsGameInDistribution())
            return;
        if(selectedPiece != null)
        {
            List<Vector2Int> selections = selectedPiece.availableMoves;
            ShowSelectionSquares(selections, piece.team);
        }
    }

    public void SelectPieceWithPiece(Piece piece)
    {
        selectedPiece = piece;
        if(siegaGameController.IsGameInDistribution())
            return;
        List<Vector2Int> selections = selectedPiece.availableMoves;
        ShowSelectionSquares(selections, piece.team);
    }

    public void OnShowSelectionSquares(List<Vector2Int> selections, TeamColor team)
    {
        Dictionary<Vector3, bool> squaresData = new Dictionary<Vector3, bool>();
        for (int i = 0; i < selections.Count; i++)
        {
            Vector3 position = CalculatePositionOnBoardFromCoords(selections[i]);
            bool isSquareFree = GetPieceOnSquare(selections[i]) == null;
            squaresData.Add(position, isSquareFree);
        }
        squareSelector.ShowAvailableSquareHighlighting(squaresData, team, BOARD_SIZE);
    }

    public void DeselectPiece()
    {
        selectedPiece = null;
        ClearSelection();
    }

    public bool IsSelectedPieceNull()
    {
        return selectedPiece == null;
    }

    public void OnClearSelection()
    {
        squareSelector.ClearSelection();
    }

    public Piece GetPieceOnSquare(Vector2Int coords)
    {
        if(CheckIfCoordsAreOnBoard(coords))
           return grid[coords.x, coords.y];
        return null;
    }

    public bool CheckIfCoordsAreOnBoard(Vector2Int coords)
    {
        if(coords.x < 0 || coords.y < 0 || coords.x >= BOARD_SIZE || coords.y >= BOARD_SIZE)
           return false;
        return true;
    }

    public void SetPieceOnBoard(Vector2Int coords, Piece piece)
    {
        if(CheckIfCoordsAreOnBoard(coords))
           grid[coords.x, coords.y] = piece;
    }

    public void SetPieceOutBoard(Vector2Int coords)
    {
        // Used For Back Button in Distribution on Tutorial
        if(CheckIfCoordsAreOnBoard(coords))
           grid[coords.x, coords.y] = null;
    }

    public int GetBoardSize()
    {
        return BOARD_SIZE;
    }

    private int CalculateTeamePiecesOnBoard(TeamColor team)
    {
        int count = 0;
        for (int i = 0; i < BOARD_SIZE; i++)
        {
            for (int j = 0; j < BOARD_SIZE; j++)
            {
                if(grid[i, j] == null)
                    continue;
                if(grid[i, j].team == team)
                    count++;
            }
        }
        return count;
    }

    private Vector2Int FirstEmptySquare()
    {
        for (int i = 0; i < BOARD_SIZE; i++)
        {
            for (int j = 0; j < BOARD_SIZE; j++)
            {
                if (i == BOARD_SIZE / 2 && j == BOARD_SIZE / 2 && i == j)
                    continue;
                if(grid[i, j] == null)
                    return new Vector2Int(i, j);
            }
        }
        return new Vector2Int(-1, -1);
    }

    public SiegaPlayer GetActivePlayer()
    {
        return siegaGameController.GetActivePlayer();
    }

    public Piece GetSelectedPiece()
    {
        return selectedPiece;
    }

    public Piece GetMovingPiece()
    {
        return movingPiece;
    }

    public bool CanKeepMoving()
    {
        return keepMoving == true;
    }

    public void OnWhiteGetBlocked()
    {
        siegaGameController.IncreaseBlockedTimes();
    }

    public SiegaGameController GetController()
    {
        return siegaGameController;
    }

    protected virtual void OnDependenciesSetProcessed()
    {
        OnDependenciesSet?.Invoke(this, EventArgs.Empty);
    }

    public void LockInput(TutorialController tutorialController)
    {
        if(!tutorialController.IsTutorialRunning()) return;
        GetComponent<BoardInputHandler>().LockInput();
    }

    public void UnlockInput()
    {
        GetComponent<BoardInputHandler>().UnlockInput();
    }
}
