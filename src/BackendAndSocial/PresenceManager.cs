using Firebase.Auth;
using Firebase.Database;
using UnityEngine;

public class PresenceManager : MonoBehaviour
{
    DatabaseReference dbRef;
    public static PresenceManager Instance { get; private set; }

    void Start()
    {
        if(Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    public void SetPresence()
    {
        if (FirebaseAuth.DefaultInstance.CurrentUser != null) return;
        
        dbRef = FirebaseDatabase.DefaultInstance.RootReference;

        DatabaseReference connectedRef = FirebaseDatabase.DefaultInstance.GetReference(".info/connected");
        connectedRef.ValueChanged += (object sender, ValueChangedEventArgs e) =>
        {
            if (e.Snapshot.Value is bool isConnected && isConnected && FirebaseAuth.DefaultInstance.CurrentUser != null)
            {
                string userId = FirebaseAuth.DefaultInstance.CurrentUser.UserId;
                DatabaseReference userStatusRef = dbRef.Child("players").Child(userId).Child("gInfo").Child("status");

                string state = PlayerPrefs.GetString("OnlineStatus");
                if(state == "off")
                {
                    userStatusRef.SetValueAsync("off");
                }
                else
                {
                    // Set online
                    userStatusRef.OnDisconnect().SetValue("off");
                    userStatusRef.SetValueAsync("on");
                }
            }
        };
    }
}
