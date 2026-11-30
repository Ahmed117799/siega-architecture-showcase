using UnityEngine;

public class SingleplayerPiece : Piece
{
      public override void SetData(Vector2Int coords, TeamColor team, Board board)
    {
        this.team = team;
        occupiedSquare = coords;
        this.board = board;
        transform.position = board.CalculatePositionOutBoardFromCoords(coords);
    }
}
