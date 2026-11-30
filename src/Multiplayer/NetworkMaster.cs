using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Auth;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public class NetworkMaster : NetworkBehaviour
{
    public Lobby joinedLobby;
    private float lobbyPollTimer;
    private float lobbyHeartbeatTimer;
    private string playerStage;
    public event EventHandler OnLobbyFull;
    private int maxPlayersInLobby;
    private int connectedClientsCount = 0;
    public static NetworkMaster Instance { get; private set; }

    // Agent
    [Header("Matchmaking Settings")]
    [SerializeField] private float matchCountdownTime = 15.0f;
    private Coroutine matchmakingTimerCoroutine;
    [HideInInspector] public string AiBotFirebaseID;

    [Header("Dependencies")]
    [SerializeField] private AIBotController aiBotController;
    [SerializeField] private MultiplayerSiegaGameController gameController;

    public event Action<float> OnCountdownUpdated;

    private void Awake()
    {
        if(Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    } 

    public TeamColor GetTeamColor()
    {
        if(NetworkManager.Singleton.IsHost)
            return TeamColor.Red;
        else
            return TeamColor.White;
    }
    public async Task OnPlayerClickPlay(int maxPlayers, bool isPrivate, string boardNxn, string stage)
    {
        Debug.Log("Hi From On Click Play");
        playerStage = stage;
        //Check if there is an Available lobby and join it
        if(! await TryQuickJoinLobby(boardNxn, stage))
        {
            //There is no Available lobbies
            await CreateLobby(maxPlayers, isPrivate, boardNxn, stage);
        }
        else
        {
            OnLobbyFull?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task<bool> TryQuickJoinLobby(string boardNxn, string stage)
    {
        Debug.Log("Hi From Try Quick Join Lobby");
        playerStage = stage;
        try
        {
            // Build the filtering options
            QuickJoinLobbyOptions options = new QuickJoinLobbyOptions
            {
                Player = GetPlayer(stage),
                Filter = new List<QueryFilter>
                {
                    new QueryFilter(
                        field: QueryFilter.FieldOptions.AvailableSlots,
                        op: QueryFilter.OpOptions.GT, // Greater Than
                        value: "0" // Needs at least 1 open slot
                    ),
                    new QueryFilter(
                        field: QueryFilter.FieldOptions.S1, // S1 is standard string slot 1 for custom data
                        op: QueryFilter.OpOptions.EQ, // Equal to
                        value: boardNxn
                    )
                }
            };

            // Attempt Quick Join
            Lobby lobby = await LobbyService.Instance.QuickJoinLobbyAsync(options);
            joinedLobby = lobby;
            Debug.Log($"Found and joined lobby: {lobby.Name} (ID: {lobby.Id})");

            // Extract the Relay code to finish connection
            if (lobby.Data.TryGetValue("RelayJoinCode", out var relayData))
            {
                string relayCode = relayData.Value;
                JoinRelay(relayCode);
                return true;
            }
        }
        catch (LobbyServiceException e)
        {
            // 16006 is the standard API error code for "No lobbies found matching filters"
            if (e.Reason == LobbyExceptionReason.NoOpenLobbies)
            {
                Debug.Log("Query returned zero matches.");
            }
            else
            {
                Debug.LogWarning($"Lobby Join failed unexpected error: {e.Message}");
            }
        }

        return false;
    }

    public async Task<string> CreateLobby(int maxPlayers, bool isPrivate, string boardNxn, string stage)
    {
        maxPlayersInLobby = maxPlayers;
        SubscribeToNetcodeEvents();
        Debug.Log("Hi From Create Lobby");
        playerStage = stage;
        try
        {
            //Create Relay 
            string relayCode = await CreateRelay(maxPlayers);
            Player player = GetPlayer(stage);
            
            CreateLobbyOptions options = new CreateLobbyOptions
            {
                Player = player,
                IsPrivate = isPrivate,
                Data = new Dictionary<string, DataObject>
                {
                    {
                        "RelayJoinCode",
                        new DataObject(
                            visibility: DataObject.VisibilityOptions.Public,
                            value: relayCode
                        )
                    },
                    {
                        "BoardNxn",
                        new DataObject(visibility: DataObject.VisibilityOptions.Public, value: boardNxn, index: DataObject.IndexOptions.S1)
                    }
                }
            };

            string lobbyName = $"{boardNxn}_Match_{UnityEngine.Random.Range(100, 999)}";
            Lobby newLobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, maxPlayers, options);
            // Start the 15-second countdown timer
            matchmakingTimerCoroutine = StartCoroutine(LobbyCountdownRoutine());
            joinedLobby = newLobby;
            return newLobby.LobbyCode;
        }
        catch (Exception e)
        {
            Debug.LogError($"Creating lobby failed: {e.Message}");
            return null;
        }
    }

    public async Task<bool> JoinLobby(string lobbyCode, string stage)
    {
        playerStage = stage;
        Player player = GetPlayer(stage);
        string boardNxn;
        int opStage;
        joinedLobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode, new JoinLobbyByCodeOptions{
            Player = player
        });
        if (joinedLobby.Data.TryGetValue("BoardNxn", out var BoardNxnData))
        {
            boardNxn = BoardNxnData.Value;
            foreach (var lPlayer in joinedLobby.Players)
            {
                if (lPlayer.Id == joinedLobby.HostId)
                {
                    if (lPlayer.Data.TryGetValue("playerBoardStage", out var StageData))
                    {
                        opStage = int.Parse(StageData.Value);
                        if (await SiegaUIManager.Instance.IsStageAvailable(boardNxn, opStage))
                        {
                            // Extract the Relay code to finish connection
                            if (joinedLobby.Data.TryGetValue("RelayJoinCode", out var relayData))
                            {
                                string relayCode = relayData.Value;
                                JoinRelay(relayCode);
                                return true;
                            }
                        }
                    }
                }
            }
        }
        return false;
    }

    public async Task<string> CreateRelay(int maxPlayers)
    {
        Debug.Log("Hi From Create Relay");
        try
        {
            // Allocate Relay
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxPlayers - 1);
            string relayCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            Debug.Log("Relay join code: " + relayCode);

            //Start Host
            RelayServerData relayServerData = allocation.ToRelayServerData("udp");
            NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(relayServerData);
            NetworkManager.Singleton.StartHost();
            Debug.Log("Now hosting a new lobby");

            return relayCode;
        }
        catch(RelayServiceException e)
        {
            Debug.Log(e);
            return null;
        }
    }

    public async void JoinRelay(string relayCode)
    {
        try
        {
            Debug.Log("Joining relay with code: " + relayCode);
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(relayCode);

            //Start Host
            RelayServerData relayServerData = joinAllocation.ToRelayServerData("udp");
            NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(relayServerData);
            NetworkManager.Singleton.StartClient();
            Debug.Log("Netcode Client started successfully!");
        }
        catch(RelayServiceException e)
        {
            Debug.Log(e);
        }
    }

    public async void LeaveLobby()
    {
        if(joinedLobby != null)
        {
            try
            {
                await LobbyService.Instance.RemovePlayerAsync(joinedLobby.Id, AuthenticationService.Instance.PlayerId);
                joinedLobby = null;
            }
            catch(LobbyServiceException e)
            {
                Debug.Log(e);
            }
        }
    }

    public bool IsLobbyHost()
    {
        return joinedLobby.HostId == AuthenticationService.Instance.PlayerId;
    }

    private bool IsPlayerInLobby()
    {
        foreach(Player player in joinedLobby.Players)
        {
            if(player.Id == AuthenticationService.Instance.PlayerId)
            {
                return true;
            }
        }
        return false;
    }

    private string GetPlayerStage()
    {
        return playerStage;
    }

    private void Update()
    {
        HandleLobbyHeartbeat();
        // HandleLobbyPolling();
    }

    private async void HandleLobbyHeartbeat()
    {
        if(joinedLobby != null && IsLobbyHost())
        {
            lobbyHeartbeatTimer -= Time.deltaTime;
            if(lobbyHeartbeatTimer < 0f)
            {
                float lobbyHeartbeatTimerMax = 15;
                lobbyHeartbeatTimer = lobbyHeartbeatTimerMax;

                LobbyService.Instance.SendHeartbeatPingAsync(joinedLobby.Id);
            }
        }
    }
    
    private async void HandleLobbyPolling()
    {
        if(joinedLobby != null)
        {
            lobbyPollTimer -= Time.deltaTime;
            if(lobbyPollTimer < 0f)
            {
                float lobbyPollTimerMax = 1.1f;
                lobbyPollTimer = lobbyPollTimerMax;

                if (LobbyService.Instance != null && !string.IsNullOrEmpty(joinedLobby.Id))
                {
                    joinedLobby = await LobbyService.Instance.GetLobbyAsync(joinedLobby.Id);
                }

                if (!IsPlayerInLobby())
                {
                    //Player was kicked out of this lobby
                    Debug.Log("Kicked from lobby");
                    UnsubscribeFromNetcodeListener();
                    joinedLobby = null;
                }
            }
        }
    }

    private IEnumerator LobbyCountdownRoutine()
    {
        float timeRemaining = matchCountdownTime;

        while (timeRemaining > 0)
        {
            OnCountdownUpdated?.Invoke(timeRemaining);
            yield return new WaitForSeconds(1.0f);
            timeRemaining -= 1.0f;
        }

        OnCountdownUpdated?.Invoke(0f);
        Debug.Log("[NetworkMaster] Countdown expired. No human player joined. Spawning AI Opponent...");

        // Stop listening for incoming human connections during bot initialization
        NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;

        AiBotFirebaseID = GetAiBotFirebaseId();

        // Start AI match
        StartMatchWithAi();
    }

    private void SubscribeToNetcodeEvents()
    {
        // Listen to NETCODE connection events, NOT Lobby events for spawning
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
    }

    private void OnClientConnected(ulong clientId)
    {
        // ONLY the Host handles spawning!
        if (!NetworkManager.Singleton.IsHost) 
            return;

        connectedClientsCount++;
        Debug.Log($"[Netcode] Client connected! ID: {clientId}. Total connected: {connectedClientsCount}");

        // Wait until ALL expected clients have finished connecting via Relay
        if (connectedClientsCount == maxPlayersInLobby)
        {
            // Stop the countdown coroutine immediately
            if (matchmakingTimerCoroutine != null)
            {
                StopCoroutine(matchmakingTimerCoroutine);
                UnsubscribeFromNetcodeListener();
            }
            Debug.Log("Starting The Game...");
            StartGame();
        }
    }

    public void StartGameOnPlayAgain()
    {
        // ONLY the Host handles spawning!
        if (!NetworkManager.Singleton.IsHost) 
            return;
        if(connectedClientsCount == maxPlayersInLobby)
        {
            Debug.Log("Starting The Game...");
            StartGame();
        }
    }

    // Don't forget to unsubscribe when leaving!
    private void UnsubscribeFromNetcodeListener()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }

    private async void LockLobby()
    {
        try
        {
            // Locking the lobby hides it from the "Quick Join" searches
            UpdateLobbyOptions options = new UpdateLobbyOptions { IsLocked = true };
            await LobbyService.Instance.UpdateLobbyAsync(joinedLobby.Id, options);
        }
        catch (LobbyServiceException e)
        {
            Debug.LogWarning($"Failed to lock lobby: {e.Message}");
        }
    }

    private async void StartGame()
    {
        LockLobby();

        // Extract the player stage from player data
        string boardNxn = "";
        string opStage = "";
        if (joinedLobby.Data.TryGetValue("BoardNxn", out var BoardNxnData))
        {
            boardNxn = BoardNxnData.Value;
        }
        foreach (var player in joinedLobby.Players)
        {
            if (player.Id != joinedLobby.HostId)
            {
                if (player.Data.TryGetValue("playerBoardStage", out var StageData))
                {
                    opStage = StageData.Value;
                }
            }
        }

        await DatabaseManager.Instance.CreateMatchBranch(GetPlayerFirebaseID(IsLobbyHost()),
        GetPlayerFirebaseID(!IsLobbyHost()), boardNxn, GetPlayerStage(), SiegaUIManager.Instance.IsPlayingWithFriends() ? GetPlayerStage() : opStage, joinedLobby.Name);

        OnLobbyFull?.Invoke(this, EventArgs.Empty);
    }

    private async void StartMatchWithAi()
    {
        // Extract the player stage from player data
        string boardNxn = "";
        if (joinedLobby.Data.TryGetValue("BoardNxn", out var BoardNxnData))
        {
            boardNxn = BoardNxnData.Value;
        }

        await DatabaseManager.Instance.CreateMatchBranch(GetPlayerFirebaseID(IsLobbyHost()),
        GetPlayerFirebaseID(!IsLobbyHost()), boardNxn, GetPlayerStage(), GetPlayerStage(), joinedLobby.Name);

        OnLobbyFull?.Invoke(this, EventArgs.Empty);
    }

    private Player GetPlayer(string stage)
    {
        return new Player
        {
            Data = new Dictionary<string, PlayerDataObject>
            {
                {"playerFirebaseId", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, FirebaseAuth.DefaultInstance.CurrentUser.UserId)},
                {"playerBoardStage", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, stage)}
            }
        };
    }

    public string GetPlayerUnityID(bool isHost)
    {
        string id = "";
        if(isHost)
            id = AuthenticationService.Instance.PlayerId;
        else
        {
            foreach (var player in joinedLobby.Players)
            {
                if (player.Id != AuthenticationService.Instance.PlayerId)
                    id = player.Id;
            }
        }
        return id;
    }
    public string GetPlayerFirebaseID(bool isHost)
    {
        string id = "";
        if(isHost)
            id = FirebaseAuth.DefaultInstance.CurrentUser.UserId;
        else
        {
            if(joinedLobby.Players.Count > 1)
            {
                foreach (var player in joinedLobby.Players)
                {
                    if (player.Id != AuthenticationService.Instance.PlayerId)
                        // Extract the Firebase Id of the Player
                        if (player.Data.TryGetValue("playerFirebaseId", out var playerFirebaseIdData))
                        {
                            id = playerFirebaseIdData.Value;
                        }
                        else
                        {
                            Debug.Log("Unable To Get The Player Firebase ID");
                        }
                }
            }
            else
            {
                return AiBotFirebaseID;
            }
        }
        return id;
    }

    public string GetOpponentFirebaseID()
    {
        string id = "";
        foreach (var player in joinedLobby.Players)
        {
            if (player.Id != AuthenticationService.Instance.PlayerId)
                // Extract the Firebase Id of the Player
                if (player.Data.TryGetValue("playerFirebaseId", out var playerFirebaseIdData))
                {
                    id = playerFirebaseIdData.Value;
                    Debug.Log("Opponnet Id is: " + id);
                }
                else
                {
                    Debug.Log("Unable To Get The Player Firebase ID");
                }
        }
        return id;
    }
}
