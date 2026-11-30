using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Functions;
using Newtonsoft.Json;
using Unity.Netcode;
using UnityEngine;

public class DatabaseManager
{
    private AuthManager authManager;
    public event EventHandler OnSignInDone;
    public event EventHandler<OnValueChangeEventArgs> OnCoinsChanged;
    public event EventHandler<OnValueChangeEventArgs> OnEnergyUnitsChanged;
    public event EventHandler<OnValueChangeEventArgs> OnPlayerLevelChanged;
    public event EventHandler<OnValueChangeEventArgs> OnLeaderboardEndTimeChanged;
    public event EventHandler<OnValueChangeEventArgs> OnLastTimeCardPickedChanged;
    public event EventHandler<OnValueChangeEventArgs> OnLastTimeWheelSpinnedChanged;
    public event EventHandler<OnValueChangeEventArgs> OnLastTimeWheelSpinnedAdChanged;
    public event EventHandler<OnValueChangeEventArgs> OnLastTimeCardPickedAdChanged;
    public event EventHandler<OnValueChangeEventArgs> OnLastTimeGetFreeChanged;
    public event EventHandler<OnValueChangeEventArgs> OnLastTimeAdsWatchedChanged;
    public event EventHandler<OnValueChangeEventArgs> OnPickCardAgainChanged;
    public event EventHandler<OnValueChangeEventArgs> OnSpinWheelAgainChanged;
    public event EventHandler<OnValueChangeEventArgs> On1stAdWatchedChanged;
    public event EventHandler<OnValueChangeEventArgs> On2ndAdWatchedChanged;
    public event EventHandler<OnValueChangeEventArgs> On3rdAdWatchedChanged;
    public event EventHandler<OnValueChangeEventArgs> On4thAdWatchedChanged;
    public event EventHandler<OnValueChangeEventArgs> On5thAdWatchedChanged;
    public event EventHandler<OnValueChangeEventArgs> On6thAdWatchedChanged;
    public event EventHandler<OnValueChangeEventArgs> OnCurrentTimestampChanged;
    public event EventHandler<OnValueChangeEventArgs> OnLeaderboardTimestampChanged;
    public event EventHandler<OnRecievedFriendRequestEventArgs> OnRecievedFriendRequest;

    public class OnValueChangeEventArgs : EventArgs
    {
        public long newValue; 
    }

    public class OnGettingDataFinishedEventArgs : EventArgs
    {
        public bool isFailed; 
    }

    public class OnRecievedFriendRequestEventArgs : EventArgs
    {
        public string requesterId;
    }

    private static readonly Lazy<DatabaseManager> _instance = new Lazy<DatabaseManager>(() => new DatabaseManager());

    public static DatabaseManager Instance => _instance.Value;

    private DatabaseManager()
    {
        
    }

    public void SetListenersForMain()
    {
        // listen to changes in coins and eu and lvl in database
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("cns").ValueChanged += HandleCoinsChanged;

        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("eu").ValueChanged += HandleEnergyUnitsChanged;

        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("gInfo").Child("lvl").ValueChanged += HandlePlayerLevelChanged;

        //getting the leaderboards competition end timestamp
        FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("ets").ValueChanged += HandleLeaderboardEndTimeChanged;
        //getting the current timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("tms").ValueChanged += HandleCurrentTimestampChanged;
         //getting the leaderboard timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("lbTs").ValueChanged += HandleLeaderboardTimestampChanged;

        //getting the last time spin timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("lts").ValueChanged += HandleLastTimeSpinWheelChanged;
        //getting the last time spin ad timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("ltsa").ValueChanged += HandleLastTimeSpinWheelAdChanged;
        //getting if spin again used
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("spn").ValueChanged += HandleSpinWheelAgainChanged;

        //getting the last time pick timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("ltp").ValueChanged += HandleLastTimePickCardChanged;
        //getting the last time pick ad timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("ltpa").ValueChanged += HandleLastTimePickCardAdChanged;
        //getting if pick again used 
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("pck").ValueChanged += HandlePickCardAgainChanged;

        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("friendRequests").ChildAdded += HandleIncomingRequest;
    }

    public void DisableListenerForMain()
    {
        if(FirebaseAuth.DefaultInstance.CurrentUser == null)
            return;
        // listen to changes in coins and eu and lvl in database
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("cns").ValueChanged -= HandleCoinsChanged;

        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("eu").ValueChanged -= HandleEnergyUnitsChanged;

        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("gInfo").Child("lvl").ValueChanged -= HandlePlayerLevelChanged;

        //getting the leaderboards competition end timestamp
        FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("ets").ValueChanged -= HandleLeaderboardEndTimeChanged;
        //getting the current timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("tms").ValueChanged -= HandleCurrentTimestampChanged;
         //getting the leaderboard timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("lbTs").ValueChanged -= HandleLeaderboardTimestampChanged;

        //getting the last time spin timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("lts").ValueChanged -= HandleLastTimeSpinWheelChanged;
        //getting the last time spin ad timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("ltsa").ValueChanged -= HandleLastTimeSpinWheelAdChanged;
        //getting if spin again used
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("spn").ValueChanged -= HandleSpinWheelAgainChanged;

        //getting the last time pick timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("ltp").ValueChanged -= HandleLastTimePickCardChanged;
        //getting the last time pick ad timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("ltpa").ValueChanged -= HandleLastTimePickCardAdChanged;
        //getting if pick again used 
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("pck").ValueChanged -= HandlePickCardAgainChanged;

        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("friendRequests").ChildAdded -= HandleIncomingRequest;
    }

    public void EnableSetListenersForGetFree()
    {
        //getting the last time get free reward timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("ltf").ValueChanged += HandleLastTimeGetFreeChanged;

        //getting the last time watched rewarded ads timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("lta").ValueChanged += HandleLastTimeWatchedAdsChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad1").ValueChanged += HandleFirstAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad2").ValueChanged += HandleSecondAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad3").ValueChanged += HandleThirdAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad4").ValueChanged += HandleFourthAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad5").ValueChanged += HandleFifthAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad6").ValueChanged += HandleSixthAdWatchedChanged;
    }

    public void DisableListenerForGetFree()
    {
        if(FirebaseAuth.DefaultInstance.CurrentUser == null)
            return;
        //getting the last time get free reward timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("ltf").ValueChanged -= HandleLastTimeGetFreeChanged;

        //getting the last time watched rewarded ads timestamp
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("lta").ValueChanged -= HandleLastTimeWatchedAdsChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad1").ValueChanged -= HandleFirstAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad2").ValueChanged -= HandleSecondAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad3").ValueChanged -= HandleThirdAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad4").ValueChanged -= HandleFourthAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad5").ValueChanged -= HandleFifthAdWatchedChanged;

        //getting if 1st rewarded video ad is watched
        FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        .Child("pInfo").Child("isW").Child("ad6").ValueChanged -= HandleSixthAdWatchedChanged;
    }

    public void SetDependencies(AuthManager authManager)
    {
        this.authManager = authManager;
    }

    public async void WriteNewPlayerDate(bool isAnonymous, Dictionary<string, string> data)
    {
        Debug.Log("Write player date to firebase database");
        await WritePlayerData(isAnonymous, data);
    }

    public async Task<bool> IsPlayerDataExist(string playerId)
    {
        Debug.Log("Hi Fro Checking");
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(playerId).Child("gInfo").Child("nam").GetValueAsync();
            if(snapshot.Exists)
                return true;
            else 
                return false;
        }
        catch(Exception e)
        {
            Debug.LogError("Error calling function: " + e.Message);
            return false;
        }
    }

    private async Task WritePlayerData(bool isAnonymous, Dictionary<string, string> data)
    {
        //Writing Player Data
        // Create the arguments to the callable function.
        Debug.Log("Writing player date to firebase database");
        Dictionary<string, object> _data = new Dictionary<string, object>();
        _data["country"] = data["country"];
        _data["push"] = true;
        if (!isAnonymous)
        {
            _data["photoUrl"] = data["playerPhotoUrl"];
            _data["playerEmail"] = data["playerEmail"];
            try
            {
                //The GetHttpsCallable function parameter is the name of the cloud function 
                Debug.Log("Writing player date to firebase database");
                var result = await FirebaseFunctions.DefaultInstance.GetHttpsCallable("WritePlayer").CallAsync(_data);
                Debug.Log("Player Data Has Been Written");
                OnSignInDone?.Invoke(this, EventArgs.Empty);
            }
            catch(Exception e)
            {
                Debug.LogError("Error calling function: " + e.Message);
            }
        }
         else
        {
            try
            {
                //The GetHttpsCallable function parameter is the name of the cloud function 
                Debug.Log("Writing Anon player date to firebase database");
                var result = await FirebaseFunctions.DefaultInstance.GetHttpsCallable("WriteAnonymousPlayer").CallAsync(_data);
                Debug.Log("Player Data Has Been Written");
                OnSignInDone?.Invoke(this, EventArgs.Empty);
            }
            catch(Exception e)
            {
                Debug.LogError("Error calling function: " + e.Message);
            }
        }
    }

    public async void UpdatePlayerDate(Dictionary<string, string> data)
    {
        //Updat Player Data (Auth With Facebook)
        // Create the arguments to the callable function.
        Debug.Log("Updateing player date to firebase database");
        Dictionary<string, object> _data = new Dictionary<string, object>();
        _data["photoUrl"] = data["playerPhotoUrl"];
        _data["playerEmail"] = data["playerEmail"];
        _data["push"] = true;
        try
        {
            //The GetHttpsCallable function parameter is the name of the cloud function 
            Debug.Log("Update player date in firebase database");
            var result = await FirebaseFunctions.DefaultInstance.GetHttpsCallable("UpdatePlayer").CallAsync(_data);
            Debug.Log("Player Data Has Been Written");
            OnSignInDone?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception e)
        {
            Debug.LogError("Error calling function: " + e.Message);
        }
    }

    public async Task SendFriendRequestByCode(string inputCode)
    {
        string formattedCode = inputCode.Trim().ToUpper();

        // 1. Direct O(1) Key Lookup to get the Target UID
        DataSnapshot codeSnapshot = await FirebaseDatabase.DefaultInstance.RootReference.Child("friend_codes").Child(formattedCode).GetValueAsync();

        if (!codeSnapshot.Exists)
        {
            Debug.LogError($"Friend Code '{formattedCode}' does not exist!");
            return;
        }

        string targetUid = codeSnapshot.Value.ToString();

        if (targetUid == FirebaseAuth.DefaultInstance.CurrentUser.UserId)
        {
            Debug.LogWarning("You cannot send a friend request to yourself.");
            return;
        }

        // 2. Multi-Path Update to send request to target user
        Dictionary<string, object> updates = new Dictionary<string, object>
        {
            // Set incoming request node for Target User
            [$"players/{targetUid}/friendRequests/{FirebaseAuth.DefaultInstance.CurrentUser.UserId}"] = "incoming",
            
            // Set outgoing tracking node for Current User
            [$"players/{FirebaseAuth.DefaultInstance.CurrentUser.UserId}/sentRequests/{targetUid}"] = true
        };

        await FirebaseDatabase.DefaultInstance.RootReference.UpdateChildrenAsync(updates);
        Debug.Log($"Friend request successfully sent to User ID: {targetUid}");
    }

    public async void AcceptFriendRequest(string senderUid)
    {
        Dictionary<string, object> updates = new Dictionary<string, object>
        {
            // 1. Add Receiver to Sender's friend list
            [$"players/{senderUid}/friends/{FirebaseAuth.DefaultInstance.CurrentUser.UserId}"] = true,
            
            // 2. Add Sender to Receiver's friend list
            [$"players/{FirebaseAuth.DefaultInstance.CurrentUser.UserId}/friends/{senderUid}"] = true,

            // 3. Clear the pending incoming request from Receiver
            [$"players/{FirebaseAuth.DefaultInstance.CurrentUser.UserId}/friendRequests/{senderUid}"] = null,

            // 4. Clear the outgoing request record from Sender
            [$"players/{senderUid}/sentRequests/{FirebaseAuth.DefaultInstance.CurrentUser.UserId}"] = null
        };

        try
        {
            await FirebaseDatabase.DefaultInstance.RootReference.UpdateChildrenAsync(updates);
            Debug.Log($"You are now friends with {senderUid}!");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to accept friend request: {ex.Message}");
        }
    }

    public async void DeclineFriendRequest(string senderUid)
    {
        Dictionary<string, object> updates = new Dictionary<string, object>
        {
            [$"players/{FirebaseAuth.DefaultInstance.CurrentUser.UserId}/friendRequests/{senderUid}"] = null,
            [$"players/{senderUid}/sentRequests/{FirebaseAuth.DefaultInstance.CurrentUser.UserId}"] = null
        };

        await FirebaseDatabase.DefaultInstance.RootReference.UpdateChildrenAsync(updates);
        Debug.Log($"Declined friend request from {senderUid}.");
    }

    public async Task<PlayerData> GetPlayerData(string playerId)
    {
        Debug.Log("Id: " + playerId);
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(playerId).Child("gInfo").GetValueAsync();
            string json = snapshot.GetRawJsonValue();
            PlayerData playerData = JsonConvert.DeserializeObject<PlayerData>(json);
            return playerData;
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Player Data " + e.Message);
            return null;
        }
    }

    public async Task<string> GetPlayerPhotoUrl()
    {
        try
        {    
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("gInfo")
            .Child("pic").GetValueAsync();
            return snapshot.Value.ToString();
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Player League " + e.Message);
            return null;
        }
    }

    public async Task<string> GetPlayerLeague()
    {
        try
        {    
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("gInfo")
            .Child("cLeg").GetValueAsync();
            return snapshot.Value.ToString();
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Player League " + e.Message);
            return null;
        }
    }

    public async Task<string> GetPlayerFriendCode()
    {
        try
        {    
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("gInfo")
            .Child("friendCode").GetValueAsync();
            return snapshot.Value.ToString();
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Player Friend Code " + e.Message);
            return null;
        }
    }

    public async Task<string> GetPlayerNextLeague()
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("nLeg").GetValueAsync();
            return snapshot.Value.ToString();
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Player Next League " + e.Message);
            return null;
        }
    }

    public async Task<string> GetPlayerCurrentMatchId()
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("mId").GetValueAsync();
            return snapshot.Value.ToString();
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Match Id " + e.Message);
            return null;
        }
    }

    public async Task<long> IsPlayerExistInLeagueLeaderboard()
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("isExistL").GetValueAsync();
            Debug.Log("snapshot is " + (long) snapshot.Value);
            return (long) snapshot.Value;
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Player League LB Existance " + e.Message);
            return -1;
        }
    }

    public async Task<long> IsPlayerExistInWorldLeaderboard()
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("isExistW").GetValueAsync();
            return (long) snapshot.Value;
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Player World LB Existance " + e.Message);
            return -1;
        }
    }

    public async Task<string[]> GetPlayersIdInLeagueLeaderboard(string playerLeague)
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("leagues").Child(playerLeague).Child("list").GetValueAsync();
            string [] leagueLeadersId;
            if(!snapshot.Exists)
            {
                //If leaderboard is empty
                Debug.Log("League Leaderboard is Empty");
                return leagueLeadersId = new string[0];
            }
            else
            {
                //If leaderboard is not empty
                Debug.Log("League Leaderboard is Not Empty");
                string json = snapshot.GetRawJsonValue();
                leagueLeadersId = JsonConvert.DeserializeObject<string[]>(json);
                return leagueLeadersId;
            }
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting LeadersIDs " + e.Message);
            return null;
        }
    }

    public async Task<string[]> GetPlayersIdInWorldLeaderboard()
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("world").Child("list").GetValueAsync();
            string [] worldLeadersId;
            if(!snapshot.Exists)
            {
                //If leaderboard is empty
                Debug.Log("World Leaderboard is Empty");
                return worldLeadersId = new string[0];
            }
            else
            {
                //If leaderboard is not empty
                string json = snapshot.GetRawJsonValue();
                worldLeadersId = JsonConvert.DeserializeObject<string[]>(json);
                return worldLeadersId;
            }
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting LeadersIDs " + e.Message);
            return null;
        }
    }

    public async Task<LeaderboardPrizes> GetLeagueLeaderboardPrizes(string league)
    {
        try
        {
            Debug.Log("Player League is " + league); 
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("leagues").Child(league).Child("prizes").GetValueAsync();
            if(!snapshot.Exists)
            {
                Debug.Log("Error Getting LB Prizes List");
                return null;
            }
            else
            {
                string json = snapshot.GetRawJsonValue();
                return JsonConvert.DeserializeObject<LeaderboardPrizes>(json);
            }
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting LB Prizes List" + e.Message);
            return null;
        }
    }

    public async Task<LeaderboardPrizes> GetWorldLeaderboardPrizes()
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("world").Child("prizes").GetValueAsync();
            if(!snapshot.Exists)
            {
                Debug.Log("Error Getting LB Prizes List");
                return null;
            }
            else
            {
                string json = snapshot.GetRawJsonValue();
                return JsonConvert.DeserializeObject<LeaderboardPrizes>(json);
            }
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting LB Prizes List" + e.Message);
            return null;
        }
    }

    public async Task<long> GetTotalPlayersNumberOnLeague(string league)
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("leagues").Child(league).Child("tot").GetValueAsync();
            return (long) snapshot.Value;
        }
        catch(Exception e)
        {
            Debug.Log("Error Getting Total on League " + e.Message);
            return 0;
        }
    }

    public async Task<long> Get200thPlayerScoreInLeague(string league)
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("leagues").Child(league).Child("list").Child("200th").GetValueAsync();
            if(snapshot.Exists)
                return (long) snapshot.Value;
            else
                return 0;
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting " + league + " 200th Player Score Data " + e.Message);
            return 0;
        }
    }

    public async Task<long> GetTotalPlayersNumber()
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("world").Child("tot").GetValueAsync();
            return (long) snapshot.Value;
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Total Players Number " + e.Message);
            return 0;
        }
    }

    public async Task<long> Get200thPlayerScoreInWorld()
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("Lb").Child("world").Child("list").Child("200th").GetValueAsync();
            return (long) snapshot.Value;
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting World 200th Player Score Data " + e.Message);
            return 0;
        }
    }

    public async Task<string[]> GetFriendsIds()
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
                                .Child("friends").GetValueAsync();
            string [] friendsIds;
            if(!snapshot.Exists)
            {
                //If Player Has No Friends
                Debug.Log("Player Has no Friends");
                return friendsIds = new string[0];
            }
            else
            {
                friendsIds = new string[0];
                foreach(var friend in snapshot.Children)
                {
                    friendsIds.Append(friend.Key);
                }
                return friendsIds;
            }
        }
        catch(Exception e)
        {
            Debug.LogError("Error Friends Ids " + e.Message);
            return null;
        }
    }

    public async Task<string> GetPlayerStatus(string playerId)
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(playerId).Child("gInfo").Child("status").GetValueAsync();
            if (snapshot.Exists)
                return snapshot.Value.ToString();
            else
                return "unknown";
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Player Status " + e.Message);
            return "unknown";
        }
    }

    public async Task<string> GetPlayerName(string playerId)
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("players").Child(playerId).Child("gInfo").Child("nam").GetValueAsync();
            if (snapshot.Exists)
                return snapshot.Value.ToString();
            else
                return "";
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Player Name " + e.Message);
            return "";
        }
    }

    public async Task<StageInfo[]> GetStagesInfo(string nxn)
    {
        StageInfo[] stageInfos = new StageInfo[5];
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("online").Child(nxn).GetValueAsync();
            if(!snapshot.Exists)
            {
                Debug.Log("Error Getting Stages Info");
                return null;
            }
            else
            {
                for(int i = 0; i < 5; i++)
                {
                    stageInfos[i] = JsonConvert.DeserializeObject<StageInfo>(snapshot.Child(i.ToString()).GetRawJsonValue());
                }
                return stageInfos;
            }
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Stages Info" + e.Message);
            return null;
        }
    }

    public async Task<long[]> GetLevelsRequiredForStages(string nxn)
    {
        try
        {
            var snapshot = await FirebaseDatabase.DefaultInstance.GetReference("stages").Child(nxn).GetValueAsync();
            long[] stagesLvls = new long[10];
            for(int i = 0; i < stagesLvls.Length; i++)
                stagesLvls[i] = (long) snapshot.Child("s" + i.ToString()).Value;
            return stagesLvls;
        }
        catch(Exception e)
        {
            Debug.LogError("Error Getting Levels Required For Stages " + e.Message);
            return null;
        }
    }

    public async Task DeletePlayerData()
    {
        try
        {
            var function = FirebaseFunctions.DefaultInstance.GetHttpsCallable("DeletePlayer");
            await function.CallAsync();
        }
        catch(Exception e)
        {
            Debug.LogError("Error Deleting Player Data " + e.Message);
        }
    }
    
    public async Task DeletePlayer()
    {
        try
        {
            await DeletePlayerData();
            authManager.FirebaseLogout();
        }
        catch(Exception e)
        {
            Debug.LogError("Error Deleting Player " + e.Message);
        }
    }

    public async Task CheckLeaderboard()
    {   
        try {
            var function = FirebaseFunctions.DefaultInstance.GetHttpsCallable("checkLbTW");
            await function.CallAsync();
        }
        catch (Exception ex)
        {
            Debug.LogError($"Cloud Function Error: {ex.Message}");
        }

        return;
    }

    public async Task<bool> CheckMatchCost(string nxn, int stage)
    {
        var data = new Dictionary<string, object>();
        data["nxn"] = nxn;
        data["stage"] = stage;
        data["push"] = true;
        
        try {
            var function = FirebaseFunctions.DefaultInstance.GetHttpsCallable("CheckCost");
            HttpsCallableResult result = await function.CallAsync(data);

            // 1. Cast result.Data to IDictionary
            if (result.Data is IDictionary responseDict)
            {
                // 2. Extract success flag
                bool success = false;
                if (responseDict.Contains("success"))
                {
                    Debug.Log("Response: " + responseDict);
                    success = Convert.ToBoolean(responseDict["success"]);
                    return success;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Cloud Function Error: {ex.Message}");
        }

        return false;
    }

    public async Task CreateMatchBranch(string playerId, string opponentId, string nxn, string pStage, string opStage, string matchId)
    {
        try
        {
            Dictionary<string, string> data = new Dictionary<string, string>();
            data["pId"] = playerId;
            data["opId"] = opponentId;
            data["nxn"] = nxn;
            data["pStage"] = pStage;
            data["opStage"] = opStage;
            await FirebaseDatabase.DefaultInstance.RootReference.Child("online").Child("matches").Child(matchId).SetValueAsync(data);
        }
        catch(Exception e)
        {
            Debug.LogError("Error Creating Match Branch " + e.Message);
        }
    }

    public void MarkMatchFinished(string matchId, string state, string winnerId, string reason)
    {
        if (!NetworkManager.Singleton.IsServer) return;

        var updates = new Dictionary<string, object>
        {
            { "/state", state },
            { "/winnerId", winnerId },
            { "/winReason", reason }
        };

        FirebaseDatabase.DefaultInstance.GetReference("online").Child("matches").Child(matchId).UpdateChildrenAsync(updates);
    }

    public void SaveTurnSnapshot(string matchId, string state, int turnCount, int hPieceCount, int cPieceCount)
    {
        if (!NetworkManager.Singleton.IsServer) return;

        var updates = new Dictionary<string, object>
        {
            { "/state", state },
            { "/TurnCount", turnCount },
            { "/hPieceCount", hPieceCount },
            { "/cPieceCount", cPieceCount }
        };

        FirebaseDatabase.DefaultInstance.GetReference("online").Child("matches").Child(matchId).UpdateChildrenAsync(updates);
    }

    public async Task SetCostType(string type)
    {
        try
        {
            await FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("cOe").SetValueAsync(type);
        }
        catch(Exception e)
        {
            Debug.LogError("Error Setting Match Type " + e.Message);
        }
    }

    public async Task SetCurrentTimestamp()
    {
        try
        {
            await FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("tms").SetValueAsync(ServerValue.Timestamp);
        }
        catch(Exception e)
        {
            Debug.LogError("Error Setting Current Timestamp " + e.Message);
        }
    }

    public async Task SetLastTimePickCard()
    {
        try
        {
            await FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("ltp").SetValueAsync(ServerValue.Timestamp);
        }
        catch(Exception e)
        {
            Debug.LogError("Error Setting Last Time Picked a Card Timestamp " + e.Message);
        }
    }

    public async Task SetLastTimeSpinWheel()
    {
        try
        {
            await FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("lts").SetValueAsync(ServerValue.Timestamp);
        }
        catch(Exception e)
        {
            Debug.LogError("Error Setting Last Time Spin Timestamp " + e.Message);
        }
    }

    public async Task SetLastTimeGetFree()
    {
        try
        {
            await FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("ltf").SetValueAsync(ServerValue.Timestamp);
        }
        catch(Exception e)
        {
            Debug.LogError("Error Setting Last Time Get Free Timestamp " + e.Message);
        }
    }

    public async Task SetLastTimeWatchedAdsWheel()
    {
        try
        {
            await FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("ltsa").SetValueAsync(ServerValue.Timestamp);
        }
        catch(Exception e)
        {
            Debug.LogError("Error Setting Last Time Watched Ads Wheel Timestamp " + e.Message);
        }
    }

    public async Task SetLastTimeWatchedAdsPick()
    {
        try
        {
            await FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("ltpa").SetValueAsync(ServerValue.Timestamp);
        }
        catch(Exception e)
        {
            Debug.LogError("Error Setting Last Time Watched Ads Wheel Timestamp " + e.Message);
        }
    }

    public async Task SetLastTimeWatchedAds()
    {
        try
        {
            await FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
            .Child("lta").SetValueAsync(ServerValue.Timestamp);
        }
        catch(Exception e)
        {
            Debug.LogError("Error Setting Last Time Watched Ads Timestamp " + e.Message);
        }
    }

    public async Task SetAdsValues()
    {
        try
        {
            //The GetHttpsCallable function parameter is the name of the cloud function 
            Debug.Log("Setting Ads Values firebase database");
            var result = await FirebaseFunctions.DefaultInstance.GetHttpsCallable("SetIsWatchedAdsValues").CallAsync();
            Debug.Log("Ads Value Set");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error calling function: " + e.Message);
        }
    }

    public async Task SetWheelAdsValues()
    {
        try
        {
            //The GetHttpsCallable function parameter is the name of the cloud function 
            Debug.Log("Setting Ads Values firebase database");
            var result = await FirebaseFunctions.DefaultInstance.GetHttpsCallable("SetIsWatchedSpinAdsValues").CallAsync();
            Debug.Log("Is Spin Ad Value Set");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error calling function: " + e.Message);
        }
    }

    public async Task SetPickAdsValues()
    {
        try
        {
            //The GetHttpsCallable function parameter is the name of the cloud function 
            Debug.Log("Setting Ads Values firebase database");
            var result = await FirebaseFunctions.DefaultInstance.GetHttpsCallable("SetIsWatchedPickAdsValues").CallAsync();
            Debug.Log("Is Pick Ad Value Set");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error calling function: " + e.Message);
        }
    }

    public void SetPickCardAgainToOne()
    {
        //setting pick again to 1
        FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo").Child("isW")
        .Child("pck").SetValueAsync(1);
    }

    public void SetSpinWheelAgainToOne()
    {
        //setting pick again to 1
        FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo").Child("isW")
        .Child("spn").SetValueAsync(1);
    }

    public void SetAdWatchedToOne(int adNum)
    {
        //setting ad to 1
        FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
        .Child("isW").Child("ad" + adNum.ToString()).SetValueAsync(1);
    }

    public void SetSpinningResult(int val)
    {
        FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
        .Child("spinVal").SetValueAsync(val);
    }

    public void SetPickCardResult(int val)
    {
        FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
        .Child("pickVal").SetValueAsync(val);
    }

    public void SetDiscColor(string discColor)
    {
        FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
        .Child("disc").SetValueAsync(discColor);
    }

    public void SetPlayerCurrentMatchId(string matchId)
    {
        FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId).Child("pInfo")
        .Child("mId").SetValueAsync(matchId);
    }

    private void HandleCurrentTimestampChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnCurrentTimestampChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleLeaderboardTimestampChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnLeaderboardTimestampChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandlePickCardAgainChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnPickCardAgainChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleIncomingRequest(object sender, ChildChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else
        {
            OnRecievedFriendRequest?.Invoke(this, new OnRecievedFriendRequestEventArgs{requesterId = e.Snapshot.Key}) ;
        }
    }

    private void HandleSpinWheelAgainChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnSpinWheelAgainChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleLastTimePickCardChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnLastTimeCardPickedChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleLastTimeSpinWheelChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnLastTimeWheelSpinnedChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleLastTimePickCardAdChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnLastTimeCardPickedAdChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleLastTimeSpinWheelAdChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnLastTimeWheelSpinnedAdChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleLastTimeGetFreeChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnLastTimeGetFreeChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleLastTimeWatchedAdsChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnLastTimeAdsWatchedChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleLeaderboardEndTimeChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            Debug.Log("ets is: " + e.Snapshot.Value);
            OnLeaderboardEndTimeChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandlePlayerLevelChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnPlayerLevelChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value}); 
        }
    }

    private void HandleEnergyUnitsChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnEnergyUnitsChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleCoinsChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            OnCoinsChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleFirstAdWatchedChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            On1stAdWatchedChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleSecondAdWatchedChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            On2ndAdWatchedChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleThirdAdWatchedChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            On3rdAdWatchedChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleFourthAdWatchedChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            On4thAdWatchedChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleFifthAdWatchedChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            On5thAdWatchedChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }

    private void HandleSixthAdWatchedChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null) 
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        } 
        else 
        {
            On6thAdWatchedChanged?.Invoke(this, new OnValueChangeEventArgs{newValue = (long) e.Snapshot.Value});
        }
    }
}
