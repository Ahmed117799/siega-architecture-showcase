using System;
using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

public class MultiplayerSiegaGameController : SiegaGameController
{
    public SiegaPlayer localPlayer;
    // Server-managed network state for Rematch handshake
    private NetworkVariable<bool> p1Ready = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> p2Ready = new NetworkVariable<bool>(false);
    // Chat State
    private NetworkVariable<bool> chatState = new NetworkVariable<bool>(true);

    [Header("Timer Settings")]
    [SerializeField] private float turnDurationInSeconds = 20f;

    // NetworkVariable holds the absolute Server NetworkTime "WHEN" the turn will end
    private NetworkVariable<double> turnEndTime = new NetworkVariable<double>(
        0d, 
        NetworkVariableReadPermission.Everyone, 
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<bool> isTimerRunning = new NetworkVariable<bool>(false);

    // Local events for UI updates
    public event EventHandler<OnTimerValueChangeEventArgs> OnTimerTick; // Passes remaining seconds
    // public event EventHandler OnTurnTimeExpired;
    public event EventHandler<OnChatStateValueChangeEventArgs> OnChatStateChange;
    
    private NetworkVariable<int> gameState = new NetworkVariable<int>(0);
    private NetworkVariable<int> activePlayerTeam = new NetworkVariable<int>(0);

    [SerializeField] private GameObject multiplayerPiecePrefab;

    private int turnCount = 0;

    public class OnTimerValueChangeEventArgs : EventArgs
    {
        public float newValue; 
    }
    public class OnChatStateValueChangeEventArgs : EventArgs
    {
        public bool newValue; 
    }

    public event EventHandler OnTurnChanged;

    public override void OnNetworkSpawn()
    {
        gameState.OnValueChanged += (int previousVal, int newVal) => {
            state = (GameState)newVal;
        };

        activePlayerTeam.OnValueChanged += (int previousVal, int newVal) => {
            activePlayer = (TeamColor)newVal == TeamColor.Red ? redPlayer : whitePlayer;
        };

        p1Ready.OnValueChanged += (bool previousVal, bool newVal) => {
            if(p2Ready.Value && newVal) 
            {
                Debug.Log("Player 1, 2 is Readey");
                SiegaUIManager.Instance.MoveToMultiplayerPanalWhenGameIsIntialized();
                if(IsServer) StartNewGame(); // Player 1 is Ready After Player 2
            }
        };

        p2Ready.OnValueChanged += (bool previousVal, bool newVal) => {
            if(p1Ready.Value && newVal)
            {
                Debug.Log("Player 1, 2 is Readey");
                SiegaUIManager.Instance.MoveToMultiplayerPanalWhenGameIsIntialized();
                if(IsServer) StartNewGame(); // Player 2 is Ready After Player 1  
            } 
        };

        chatState.OnValueChanged += (bool previousVal, bool newVal) => {
            SetChatState(newVal);
        };

        string chat = PlayerPrefs.GetString("Chat");
        if(chat == "off") chatState.Value = false;

        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
        SiegaUIManager.Instance.OnCloseMultiplayerGameClick += HandleClosingGame;
    }

    private void SetChatState(bool newVal)
    {
        OnChatStateChange?.Invoke(this, new OnChatStateValueChangeEventArgs{newValue = newVal});
    }

    public void ChangeChatStateValue(bool val)
    {
        chatState.Value = val;
    }

    private void Update()
    {
        if (!isTimerRunning.Value) return;

        // Calculate time remaining using Unity's synchronized NetworkTime
        double timeRemaining = turnEndTime.Value - NetworkManager.Singleton.ServerTime.Time;

        if (timeRemaining <= 0)
        {
            timeRemaining = 0;

            if (IsServer)
            {
                // Server detects turn expiration and forces the next turn
                HandleTurnExpired();
            }
        }

        // Invoke UI tick event on all clients (including Host)
        OnTimerTick?.Invoke(this, new OnTimerValueChangeEventArgs {newValue = (float)timeRemaining});
    }

    public void SetDependenciesOnNetwork(Board board)
    {
        if (!IsServer) return;

        // Convert the C# object into a serializable NetworkObjectReference
        NetworkObjectReference nodeRef = board.GetComponent<NetworkObject>();

        // Send it to all clients (including the host client)
        SetDependencyClientRpc(nodeRef);
    }

    [ClientRpc]
    private void SetDependencyClientRpc(NetworkObjectReference nodeRef)
    {
        // On every client, resolve the reference back into the C# object
        if (nodeRef.TryGet(out NetworkObject netObj))
        {
            board = netObj.GetComponent<Board>();

            Transform grandchildTransform = board.transform.Find("Renderer/Border");
            if(grandchildTransform != null)
            {
                SpriteRenderer border = grandchildTransform.GetComponent<SpriteRenderer>();
                SiegaUIManager.Instance.IntializeMultiplayerPanal(ref border);
            }

            Debug.Log($"[Client] Successfully linked dependency: {board.name}");
        }
        else
        {
            Debug.LogError("[Client] Failed to resolve NetworkObjectReference!");
        }
    }

    public void SetPlayersOnNetwork(SiegaPlayer p1, SiegaPlayer p2)
    {
        if (!IsServer) return;

        // Convert the C# object into a serializable NetworkObjectReference
        NetworkObjectReference redPlayerRef = p1.GetComponent<NetworkObject>();
        NetworkObjectReference whitePlayerRef = p2.GetComponent<NetworkObject>();

        // Send it to all clients (including the host client)
        SetPlayersClientRpc(redPlayerRef, whitePlayerRef);
    }

    [ClientRpc]
    private void SetPlayersClientRpc(NetworkObjectReference redPlayerRef, NetworkObjectReference whitePlayerRef)
    {
        // On every client, resolve the reference back into the C# object
        if (redPlayerRef.TryGet(out NetworkObject netObj))
        {
            redPlayer = netObj.GetComponent<SiegaPlayer>();
            redPlayer.SetPlayer(TeamColor.Red, board);
            Debug.Log($"[Client] Successfully linked dependency: {redPlayer.team}");
        }
        else
        {
            Debug.LogError("[Client] Failed to resolve NetworkObjectReference!");
        }

        if (whitePlayerRef.TryGet(out NetworkObject netObj2))
        {
            whitePlayer = netObj2.GetComponent<SiegaPlayer>();
            whitePlayer.SetPlayer(TeamColor.White, board);
            Debug.Log($"[Client] Successfully linked dependency: {whitePlayer.team}");
        }
        else
        {
            Debug.LogError("[Client] Failed to resolve NetworkObjectReference!");
        }

        SetLocalPlayer(NetworkMaster.Instance.GetTeamColor());
        Debug.Log($"Team Color is {NetworkMaster.Instance.GetTeamColor()}");
        activePlayer = redPlayer;
    }

    public void SetPlayerReady()
    {
        if (NetworkManager.Singleton.LocalClientId == NetworkManager.Singleton.ConnectedClientsIds[0])
        {
            Debug.Log("Player 1 is Readey");
            p1Ready.Value = true;
        }
        else
        {
            SetClientReadyServerRpc();
        }
    }

    public override void EndTurn()
    {
        EndTurnServerRpc();
        OnTurnChanged?.Invoke(this, EventArgs.Empty);
    }

    [ServerRpc(RequireOwnership = false)]
    public void SetClientReadyServerRpc()
    {
        Debug.Log("Player 2 is Readey");
        p2Ready.Value = true;
    }

    [ServerRpc(RequireOwnership = false)]
    private void EndTurnServerRpc()
    {
        // Call OnEndTurn
        OnEndTurn();
    }

    [ServerRpc(RequireOwnership = false)]
    private void SurrenderServerRpc()
    {
        // To Notify The Server If Client Leaves The Game
        state = GameState.Finished;
        HandleClientSurrender();
    }

    [ClientRpc]
    private void GameEndedClientRpc(string winnerId, string reason)
    {
        // Show Pop up To Tell The Client Who is The Winner
        // SiegaUIManager.Instance.MoveToMainPanalWhenGameIsFinished();
        // This is Changed to => Cross-Canvas Direct Tween
        // ToastManager.Instance.ShowToast(reason);
        SiegaUIManager.Instance.StartMatchEndTransition(winnerId == SiegaUIManager.Instance.GetPlayerFirebaseId(), reason);
    }

    [ServerRpc(RequireOwnership = false)]
    public void RequestRematchServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong senderId = rpcParams.Receive.SenderClientId;

        if (senderId == NetworkManager.Singleton.ConnectedClientsIds[0])
            p1Ready.Value = true;
        else
            p2Ready.Value = true;

        // Check if both players agreed to play again
        if (p1Ready.Value && p2Ready.Value)
        {
            NetworkMaster.Instance.StartGameOnPlayAgain();
        }
    }

    private void HandleClientSurrender()
    {
        p1Ready.Value = false;
        p2Ready.Value = false;

        GameEndedClientRpc(NetworkMaster.Instance.GetPlayerFirebaseID(true), "OpponentSurrendered");
        DatabaseManager.Instance.MarkMatchFinished(NetworkMaster.Instance.joinedLobby.Name, "Finished", NetworkMaster.Instance.GetPlayerFirebaseID(true), "OpponentSurrendered");
        DestroyGameObjects();
        NetworkMaster.Instance.LeaveLobby();
        NetworkManager.Singleton.Shutdown();
    }

    private void HandleClosingGame(object sender, EventArgs e)
    {
        HandleLeavingLobby();
    }

    public void HandleLeavingLobby()
    {
        if(IsServer)
        {
            state = GameState.Finished;
            p1Ready.Value = false;
            p2Ready.Value = false;
            GameEndedClientRpc(NetworkMaster.Instance.GetPlayerFirebaseID(false), "OpponentSurrendered");
            DatabaseManager.Instance.MarkMatchFinished(NetworkMaster.Instance.joinedLobby.Name, "Finished", NetworkMaster.Instance.GetPlayerFirebaseID(false), "OpponentSurrendered");
            DestroyGameObjects();
            if (NetworkManager.Singleton != null)
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
            NetworkMaster.Instance.LeaveLobby();
            NetworkManager.Singleton.Shutdown();
        }
        else
        {
            SurrenderServerRpc();
            NetworkMaster.Instance.LeaveLobby();
            NetworkManager.Singleton.Shutdown();
        }
    }

    private void OnClientDisconnect(ulong clientId)
    {
        if (clientId == NetworkManager.ServerClientId || !NetworkManager.Singleton.IsConnectedClient)
        {
            // Host Disconnected
            string stateString; 
            switch (state)
            {
                case GameState.Init:
                    stateString = "Init";
                    break;
                case GameState.Distribution:
                    stateString = "Dist";
                    break;
                case GameState.Play:
                    stateString = "Play";
                    break;
                case GameState.Finished:
                    stateString = "Finished";
                    break;
                default:
                    stateString = "Init";
                    break;
            }
            DatabaseManager.Instance.MarkMatchFinished(NetworkMaster.Instance.joinedLobby.Name, stateString, "0", "HostDisconnected");
            SiegaUIManager.Instance.StartMatchEndTransition(true, "HostDisconnected");
        }
        else
        {
            // Client Disconnected
            if (state != GameState.Finished)
            {
                // Pause turn timer & give disconnected player time to rejoin
                StartCoroutine(WaitToReconnectRoutine(clientId, 30f));
            }
        }
    }

    private IEnumerator WaitToReconnectRoutine(ulong clientId, float waitTime)
    {
        yield return new WaitForSeconds(waitTime);

        // If still not connected after 30 seconds
        if (!NetworkManager.Singleton.ConnectedClientsIds.Contains(clientId))
        {
            // The winner is the Host
            p1Ready.Value = false;
            p2Ready.Value = false;
            GameEndedClientRpc(NetworkMaster.Instance.GetPlayerFirebaseID(true), "ClientTimeoutForfiet");
            DatabaseManager.Instance.MarkMatchFinished(NetworkMaster.Instance.joinedLobby.Name, "Finished", NetworkMaster.Instance.GetPlayerFirebaseID(true), "ClientTimeoutForfiet");
            DestroyGameObjects();
            NetworkMaster.Instance.LeaveLobby();
            NetworkManager.Singleton.Shutdown();
        }
    }

    public override void TryToStartCurrentGame()
    {
        OnTryToStartCurrentGame();
    }

    protected override void SetGameState(GameState state)
    {
        if(IsServer) gameState.Value = (int)state;
    }

    public override bool IsLocalPlayerTurn()
    {
        return localPlayer == activePlayer;
    }

    public void SetLocalPlayer(TeamColor team)
    {
        localPlayer = team == TeamColor.Red ? redPlayer : whitePlayer;
    }

    public void StartTurnTimer()
    {
        //Start Timer
        if (!IsServer) return;

        // Set the end time relative to the server's authoritative clock
        turnEndTime.Value = NetworkManager.Singleton.ServerTime.Time + turnDurationInSeconds;
        isTimerRunning.Value = true;
    }

    public void StopTurnTimer()
    {
        if (!IsServer) return;

        isTimerRunning.Value = false;
    }

    private void HandleTurnExpired()
    {
        isTimerRunning.Value = false;
        Debug.Log("[Server] Player turn time expired!");
        
        board.keepMoving = false;
        EndTurn();
        StartTurnTimer();
        //OnTurnTimeExpired?.Invoke(this, EventArgs.Empty);
    }

    public override void EndGame()
    {
        ChatManager.Instance.OnEnd();
        SetGameState(GameState.Finished);
        Debug.Log("Game Finished");
        // Winner is The Active Player
        p1Ready.Value = false;
        p2Ready.Value = false;
        GameEndedClientRpc(activePlayer.team == TeamColor.Red ? NetworkMaster.Instance.GetPlayerFirebaseID(true) : NetworkMaster.Instance.GetPlayerFirebaseID(false), "NormalWin");
        DatabaseManager.Instance.MarkMatchFinished(NetworkMaster.Instance.joinedLobby.Name, "Finished", NetworkMaster.Instance.GetPlayerFirebaseID(activePlayer.team == TeamColor.Red), "NormalWin");
    }

    public override void CreatePieceAndInitialize(Vector2Int squareCoords, TeamColor teamColor)
    {
        MultiplayerPiece newPiece = pieceCreator.CreatePiece(multiplayerPiecePrefab, board.GetBoardSize()).GetComponent<MultiplayerPiece>();
        newPiece.SetData(squareCoords, teamColor, board);
        
        SiegaPlayer currentPlayer = teamColor == TeamColor.Red ? redPlayer : whitePlayer;
        currentPlayer.AddPiece(newPiece);
    }

    protected override void ChangeActiveTeam()
    {
        activePlayerTeam.Value = activePlayer == redPlayer ? (int)TeamColor.White : (int)TeamColor.Red;
        if(IsServer)
        {
            if(state == GameState.Play)
                turnCount++;
            int hPieceCount = redPlayer.activePieces.Count;
            int cPieceCount = whitePlayer.activePieces.Count;
            DatabaseManager.Instance.SaveTurnSnapshot(NetworkMaster.Instance.joinedLobby.Name, state == GameState.Distribution ? "Dist" : "Play", turnCount, hPieceCount, cPieceCount);
        }
    }

    public GameBoardState ExtractStateFromLiveGame(bool isAiTurn)
    {
        int boardSize = board.GetBoardSize();
        int[] gridData = new int[boardSize * boardSize];

        for (int i = 0; i < boardSize * boardSize; i++)
        {
            Piece piece = board.GetPieceOnSquare(GetVector2IntFromIndex(i, boardSize));
            if (piece == null) gridData[i] = 0;
            else gridData[i] = piece.team == TeamColor.White ? 1 : 2;
        }

        return new GameBoardState(gridData, isAiTurn);
    }

    private Vector2Int GetVector2IntFromIndex(int i, int boardSize)
    {
        return new Vector2Int( i / boardSize, i % boardSize);
    }

    public bool ExecuteMoveOnRealBoard(Move move)
    {
        // Trigger visual board animations
        board.SetSquareSelected(board.CalculatePositionOnBoardFromCoords(GetVector2IntFromIndex(move.From, board.GetBoardSize())));
        board.SetSquareSelected(board.CalculatePositionOnBoardFromCoords(GetVector2IntFromIndex(move.To, board.GetBoardSize())));

        return board.keepMoving;
    }

    public void DestroyGameObjects()
    {
        board.GetComponent<SquareSelectorCreator>().ClearSelection();
        foreach(var piece in board.piecesTakenOut)
        {
            Destroy(piece.gameObject);
        }
        Destroy(board.gameObject);

        foreach(var piece in redPlayer.activePieces)
        {
            Destroy(piece.gameObject);
        }
        foreach(var piece in whitePlayer.activePieces)
        {
            Destroy(piece.gameObject);
        }
        Destroy(redPlayer.gameObject);
        Destroy(whitePlayer.gameObject);

        Destroy(this);
    }
}
