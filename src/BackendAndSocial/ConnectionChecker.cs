using UnityEngine;
using Firebase.Database;

public class ConnectionChecker : MonoBehaviour
{
    private DatabaseReference connectedRef;

    public static bool IsConnected { get; private set; }

    void Start()
    {
        connectedRef = FirebaseDatabase.DefaultInstance.GetReference(".info/connected");
        connectedRef.ValueChanged += OnConnectionChanged;
    }

    private void OnConnectionChanged(object sender, ValueChangedEventArgs e)
    {
        if (e.DatabaseError != null)
        {
            Debug.LogError(e.DatabaseError.Message);
            return;
        }

        if (e.Snapshot != null && e.Snapshot.Value != null)
        {
            IsConnected = (bool)e.Snapshot.Value;
            
            if (IsConnected)
            {
                Debug.Log("Realtime Database Connected");
            }
            else
            {
                Debug.Log("Realtime Database Disconnected");
                ShowReconnectingUI();
            }
        }
    }

    private void OnDestroy()
    {
        if (connectedRef != null)
        {
            connectedRef.ValueChanged -= OnConnectionChanged;
        }
    }

    private void ShowReconnectingUI()
    {
        // Show reconnecting spinner/banner to player
        SiegaUIManager.Instance.ShowNoConnectionPanal();
    }
}