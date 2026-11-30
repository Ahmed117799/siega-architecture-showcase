using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PieceCreator : NetworkBehaviour
{
    [SerializeField] private Material redMaterial;
    [SerializeField] private Material whiteMaterial;

    public GameObject CreatePiece(GameObject piecePrefab, int boardSize)
    {
        GameObject newPiece = Instantiate(piecePrefab);
        newPiece.transform.localScale = newPiece.transform.localScale * 5 / boardSize;
        if(NetworkManager.Singleton.IsListening)
            newPiece.GetComponent<NetworkObject>().Spawn(true);
        return newPiece;
    }

    public Material GetTeamMaterial(TeamColor team)
    {
        return team == TeamColor.Red ? redMaterial : whiteMaterial;
    }
}
