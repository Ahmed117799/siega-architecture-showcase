using UnityEngine;

public class SingleplayerSiegaPlayer : SiegaPlayer
{
    public override void AddPiece(Piece piece)
    {
        if (!activePieces.Contains(piece))
            activePieces.Add(piece);
    }

    public override void RemovePiece(Piece piece)
    {
        if(activePieces.Contains(piece))
            activePieces.Remove(piece);
    }
}
