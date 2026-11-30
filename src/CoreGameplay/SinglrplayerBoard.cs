using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SinglrplayerBoard : Board
{
    public override void ClearSelection()
    {
        OnClearSelection();
    }

    public override void HighlightSquare(Vector2Int coords)
    {
        OnHighlightSquare(coords);
    }

    public override void SelectedPieceMoved(Vector2Int coords)
    {
        OnSelectedPieceMoved(coords);
    }

    public override void SetSelectedPiece(Vector2Int coords)
    {
        OnSetSelectedPiece(coords);
    }

    public override void SetSquareSelected(Vector3 inputPosition)
    {
        OnSquareSelected(inputPosition);
    }

    public override void ShowSelectionSquares(List<Vector2Int> selections, TeamColor team)
    {
        OnShowSelectionSquares(selections, team);
    }
}
