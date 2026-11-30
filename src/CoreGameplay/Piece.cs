using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(IObjectTweener))]
[RequireComponent(typeof(MaterialSetter))]
public abstract class Piece : NetworkBehaviour, IPointerDownHandler, IDragHandler, IDropHandler
{
    private MaterialSetter materialSetter;
    public Board board {protected get; set;}
    public Vector2Int occupiedSquare {get; set;}
    public TeamColor team {get; set;}
    public bool hasMoved {get; private set;}
    public List<Vector2Int> availableMoves;
    private IObjectTweener tweener;

    private Vector2Int[] directions = new Vector2Int[] {Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down};

    private Vector3 mousePositionOffset;
    public abstract void SetData(Vector2Int coords, TeamColor team, Board board);

    private void Awake()
    {
        availableMoves = new List<Vector2Int>();
        tweener = GetComponent<IObjectTweener>();
        materialSetter = GetComponent<MaterialSetter>();
        hasMoved = false;
    }

    private Vector3 GetMouseWorldPosition()
    {
        return Camera.main.ScreenToWorldPoint(Input.mousePosition);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (team == board.GetActivePlayer().team && board.HasPiece(this))
        {
            mousePositionOffset = gameObject.transform.position - GetMouseWorldPosition();
            SoundManager.Instance.PlaySound("Piece_Click", Camera.main.transform.position);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (team == board.GetActivePlayer().team && availableMoves.Count > 0 && board.HasPiece(this))
        {
            transform.position = GetMouseWorldPosition() + mousePositionOffset;
            board.SelectPiece(occupiedSquare);  // This Call is Added to Fix Drag Glitch (Dragging after selecting the square deselects the piece)
            SoundManager.Instance.PlaySound("Piece_Click", Camera.main.transform.position);
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (team == board.GetActivePlayer().team && availableMoves.Count > 0 && board.HasPiece(this))
        {
            Vector2Int currentCoords = board.CalculateCoordsFromPositionOnBoard(transform.position);
            foreach (var move in availableMoves)
            {
                if (currentCoords == move)
                {
                    board.OnSelectedPieceMoved(currentCoords);
                    return;
                }
            }
            MovePiece(occupiedSquare);
            board.DeselectPiece();
        }
    }

    public List<Vector2Int> SelectAvaliableSquares()
    {
        if(!board.HasPiece(this))
        {
            availableMoves.Clear();
            for(int i = 0; i < board.GetBoardSize(); i++)
            {
                for (int j = 0; j < board.GetBoardSize(); j++)
                {
                    if(i == board.GetBoardSize() / 2 && j == board.GetBoardSize() / 2 && i == j)
                    {
                        continue;
                    }
                    else
                    {
                        Vector2Int nextCoords = new Vector2Int(i, j);
                        if (!board.CheckIfCoordsAreOnBoard(nextCoords))
                            break;
                        Piece piece = board.GetPieceOnSquare(nextCoords);
                        if (piece == null)
                            TryToAddMove(nextCoords);
                    }
                }
            }
            return availableMoves;
        }
        else if(board.CanKeepMoving())
        {
            availableMoves.Clear();
            if (this == board.GetMovingPiece())
            {
                foreach (var direction in directions)
                {
                    Vector2Int nextCoords = occupiedSquare + direction;
                    Piece piece = board.GetPieceOnSquare(nextCoords);
                    if (!board.CheckIfCoordsAreOnBoard(nextCoords))
                        continue;
                    if (piece == null)
                        TryToAddMove(nextCoords);
                }
            }
            return availableMoves;
        }
        else if(team == TeamColor.Red && !board.GetActivePlayer().CanMove() && board.GetMovingPiece())
        {
            availableMoves.Clear();
            board.OnWhiteGetBlocked();
            foreach(var direction in directions)
            {
                Vector2Int nextCoords = occupiedSquare + direction;
                Piece piece = board.GetPieceOnSquare(nextCoords);
                if (!board.CheckIfCoordsAreOnBoard(nextCoords))
                    continue;
                else if (piece == null)
                {
                    for (int j = 0; j < directions.Length; j++)
                    {
                        Vector2Int coor = occupiedSquare + directions[j];
                        if (coor == direction)
                            continue;
                        if (!board.CheckIfCoordsAreOnBoard(coor))
                            continue;
                        Piece pie = board.GetPieceOnSquare(coor);
                        if (pie && pie.team != team)
                            TryToAddMove(nextCoords);       
                    }
                }
            }
            return availableMoves;
        }
        else
        {
            availableMoves.Clear();
            foreach (var direction in directions)
            {
                Vector2Int nextCoords = occupiedSquare + direction ;
                Piece piece = board.GetPieceOnSquare(nextCoords);
                if (!board.CheckIfCoordsAreOnBoard(nextCoords))
                    continue;
                if (piece == null)
                    TryToAddMove(nextCoords);

            }
            return availableMoves;
        }
    }

    public void SetMaterial(Material material)
    {
        materialSetter.SetSingleMaterial(material);
    }

    public bool IsFromSameTeam(Piece piece)
    {
        return team == piece.team;
    }

    public bool CanMoveTo(Vector2Int coords)
    {
        return availableMoves.Contains(coords);
    }

    public virtual void MovePiece(Vector2Int coords)
    {
        Vector3 targetPosition = board.CalculatePositionOnBoardFromCoords(coords);
        occupiedSquare = coords;
        hasMoved = true;
        tweener.MoveTo(transform, targetPosition);
    }

    public virtual void MovePieceOut(Vector2Int coords)
    {
        Vector3 position = board.CalculatePositionOutBoardFromCoords(coords);
        Vector3 targetPosition = new Vector3(position.x * -1, position.y, position.z);
        occupiedSquare = coords;
        tweener.MoveTo(transform, targetPosition);
    }

    protected void TryToAddMove(Vector2Int coords)
    {
        availableMoves.Add(coords);
    }
}
