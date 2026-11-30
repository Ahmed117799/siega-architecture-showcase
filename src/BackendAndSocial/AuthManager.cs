using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using Firebase.Auth;
using UnityEngine.Networking;
using Unity.Services.Authentication;
using System;
using System.Threading.Tasks;
using Unity.Services.Core;
using Google;
using Firebase.Extensions;

public class AuthManager : MonoBehaviour
{
    private FirebaseAuth firebaseAuth;
    private string playerCountry;
    private DatabaseManager databaseManager;
    public event EventHandler OnSignInDone;
    [SerializeField] private SdkSecretsConfig sdkSecretsConfig;
    public async void Initialize()
    {
        firebaseAuth = FirebaseAuth.DefaultInstance;

        await UnityServices.InitializeAsync();

        if(IsCurrentPlayerNull())
        {
            await SetPlayerCountry();
            SiegaUIManager.Instance.OnFirstTimeConnect();
        }
        else
        {
            Debug.Log("Player Firebase Id is: " + firebaseAuth.CurrentUser.UserId);
            if(!AuthenticationService.Instance.IsSignedIn) await UnityAnonymousSignIn();
            OnSignInDone?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetDependencies(DatabaseManager databaseManager)
    {
        this.databaseManager = databaseManager;
    }

    public bool IsCurrentPlayerNull()
    {
        return firebaseAuth.CurrentUser == null;
    }

    private void OnHideUnity(bool isGameShown)
    {
        if(isGameShown)
        {
            Time.timeScale = 0;
        }
        else
        {
            Time.timeScale = 1;
        }
    }

    public void OnLoginWithGoogle()
    {
        GoogleSignIn.Configuration = new GoogleSignInConfiguration
        {
            WebClientId = sdkSecretsConfig.googleWebClientId,
            RequestIdToken = true,
            RequestEmail = true
        };
        GoogleSignIn.DefaultInstance.SignIn().ContinueWithOnMainThread(OnGoogleSignInCompleted);
    }

    private async void OnGoogleSignInCompleted(Task<GoogleSignInUser> task)
    {
        if (task.IsFaulted || task.IsCanceled)
        {
            foreach (var ex in task.Exception.Flatten().InnerExceptions)
            {
                if (ex is Google.GoogleSignIn.SignInException googleEx)
                {
                    // This status code tells us the exact internal Google Play Services error
                    Debug.LogError($"[Google Auth] Status Code: {googleEx.Status}");
                }
                else
                {
                    Debug.LogError($"[Google Auth] Exception: {ex.Message}");
                }
            }
        }

        try
        {
            Credential credential = GoogleAuthProvider.GetCredential(task.Result.IdToken, null);
            SiegaUIManager.Instance.ShowLoading();
            var newPlayer = await firebaseAuth.SignInAndRetrieveDataWithCredentialAsync(credential);
            Debug.LogFormat("Player signed in successfully: {0} ({1})", newPlayer.User.DisplayName, newPlayer.User.UserId);
            //Check if player data is exist in database (logged in before)
            Debug.Log("Check if player data is exist in database (logged in before)");
            // OnLoadingStarted?.Invoke(this, EventArgs.Empty);
            if (!await DatabaseManager.Instance.IsPlayerDataExist(newPlayer.User.UserId))
            {
                if(!AuthenticationService.Instance.IsSignedIn) await UnityAnonymousSignIn();

                //Set Player Photo URL
                Debug.Log("Get The Photo Url");
                string rawUrl = newPlayer.User.PhotoUrl.ToString();

                Dictionary<string, string> data = new Dictionary<string, string>();
                data["country"] = await GetPlayerCountry();
                data["playerPhotoUrl"] = rawUrl;
                data["playerEmail"] = newPlayer.User.Email;

                //Write player date to firebase database
                Debug.Log("Write player date to firebase database");
                DatabaseManager.Instance.WriteNewPlayerDate(false, data);
            }
            else
            {
                Debug.Log("player data is exist in database (logged in before)");
                if(!AuthenticationService.Instance.IsSignedIn) await UnityAnonymousSignIn();
                OnSignInDone?.Invoke(this, EventArgs.Empty);
            }
        }
        catch(Exception e)
        {
            Debug.LogError($"Error Signing In With Google: {e}");
        }
    }

    public void OnLoginWithApple(){}

    
    public void OnLoginAsGuest()
    {
        SiegaUIManager.Instance.ShowLoading();
        FirebaseAnonymousLoginAsync();
    }

    private async void FirebaseAnonymousLoginAsync()
    {
        try
        {
            var newPlayer = await firebaseAuth.SignInAnonymouslyAsync();
            Debug.LogFormat("User signed in successfully: {0} ({1})", newPlayer.User.DisplayName, newPlayer.User.UserId);
            if(!AuthenticationService.Instance.IsSignedIn) await UnityAnonymousSignIn();
            Dictionary<string, string> data = new Dictionary<string, string>();
            data["country"] = await GetPlayerCountry();
            //Write player data to database
            Debug.Log("Write player date to firebase database");
            databaseManager.WriteNewPlayerDate(true, data);
        }
        catch(Exception e)
        {
            Debug.LogError($"Error Singning In Anonymously {e}");
        }
    }

    public void OnLinkAnonymousAccountToGoogleAccount()
    {
        GoogleSignIn.Configuration = new GoogleSignInConfiguration
        {
            WebClientId = sdkSecretsConfig.googleWebClientId,
            RequestIdToken = true,
            RequestEmail = true
        };
        GoogleSignIn.DefaultInstance.SignIn().ContinueWith(AnonymousToGoogleAuthCallbackAsync);
    }

    private async void AnonymousToGoogleAuthCallbackAsync(Task<GoogleSignInUser> task)
    {
        if (task.IsFaulted || task.IsCanceled)
        {
            Debug.LogError($"Google Sign-In Failed: {task.Exception}");
            return;
        }

        try
        {
            Credential credential = GoogleAuthProvider.GetCredential(task.Result.IdToken, null);
            SiegaUIManager.Instance.ShowLoading();
            var newPlayer = await firebaseAuth.SignInAndRetrieveDataWithCredentialAsync(credential);
            Debug.LogFormat("Player signed in successfully: {0} ({1})", newPlayer.User.DisplayName, newPlayer.User.UserId);
            //Check if player data is exist in database (logged in before)
            Debug.Log("Check if player data is exist in database (logged in before)");
            if (!await DatabaseManager.Instance.IsPlayerDataExist(newPlayer.User.UserId))
            {
                if(!AuthenticationService.Instance.IsSignedIn) await UnityAnonymousSignIn();

                //Set Player Photo URL
                Debug.Log("Get The Photo Url");
                string rawUrl = newPlayer.User.PhotoUrl.ToString();

                Dictionary<string, string> data = new Dictionary<string, string>();
                data["country"] = await GetPlayerCountry();
                data["playerPhotoUrl"] = rawUrl;
                data["playerEmail"] = newPlayer.User.Email;

                //Write player date to firebase database
                Debug.Log("Write player date to firebase database");
                DatabaseManager.Instance.UpdatePlayerDate(data);
            }
            else
            {
                Debug.Log("player data is exist in database (logged in before)");
                if(!AuthenticationService.Instance.IsSignedIn) await UnityAnonymousSignIn();
                OnSignInDone?.Invoke(this, EventArgs.Empty);
            }
        }
        catch(Exception e)
        {
            Debug.LogError($"Error Signing In With Google: {e}");
        }
    }

    public async Task<string> GetPlayerCountry()
    {
        if(playerCountry == null) 
            await SetPlayerCountry();
        Debug.Log(" player country is: " + playerCountry);
        return playerCountry;
    } 

    private async Task SetPlayerCountry()
    {
        var request = UnityWebRequest.Get("https://api.ip2location.io/");
        await request.SendWebRequest();

        // Get Geo data
	    GeoData data = null;
	    try 
        {
            string json = request.downloadHandler.text;
		    data = JsonConvert.DeserializeObject<GeoData>(json);
	    } 
	    catch (Exception ex) 
        {
		    Debug.LogError("Could not get geo data: " + ex.ToString());
	    }

        playerCountry = data.country;
	    Debug.Log ("Player Country is: " + data.country);
    }

    public async Task UnityAnonymousSignIn()
    {
        try
        {
            Debug.Log("Anonymous Unity Authenticate");
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch(AuthenticationException e)
        {
            Debug.LogException(e);
        }
    }

    public void FirebaseLogout()
    {
        FirebaseAuth.DefaultInstance.SignOut();
    }

    public bool IsPlayerAnonymous()
    {
        return firebaseAuth.CurrentUser.IsAnonymous;
    }

    public string GetPlayerFirebaseId()
    {
        return firebaseAuth.CurrentUser.UserId;
    }

    public string GetPlayerUnityId()
    {
        return AuthenticationService.Instance.PlayerId;
    }
}

public class GeoData 
{
	[JsonProperty("country_code")]
	public string country { get; set; }
}