using UnityEngine;
using Firebase.Database;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;

public class MessageEventArges : EventArgs
{
    public long Message {get; set;}
    public string Type {get; set;}
    public string UserId {get; set;}
}

public class ChatManager
{
    private DatabaseReference chatRef;

    private static readonly Lazy<ChatManager> _instance = new Lazy<ChatManager>(() => new ChatManager());

    public static ChatManager Instance => _instance.Value;

    public event EventHandler<MessageEventArges> OnMessageSent;

    private ChatManager(){}

    public void SetDependencies()
    {
        chatRef = FirebaseDatabase.DefaultInstance.GetReference("online").Child("matches").Child(NetworkMaster.Instance.joinedLobby.Name).Child("chat");
        chatRef.ValueChanged += HandleNewMessagePushed;
    }

    public void OnEnd()
    {
        chatRef.ValueChanged -= HandleNewMessagePushed;
    }

    public void SendMessage(string userId, int message, string type)
    {
        // type => "txt" or "img"
        //string key = chatRef.Push().Key;
        Dictionary<string, object> msgData = new Dictionary<string, object>
        {
            { "userId", userId },
            { "message", message },
            { "type", type}
        };
        chatRef.SetValueAsync(msgData);
    }

    private void HandleNewMessagePushed(object sender, ValueChangedEventArgs e)
    {
        if(e.Snapshot != null)
        {
            if(e.Snapshot.Exists)
            {
                string user = e.Snapshot.Child("userId").Value.ToString();
                long msg = (long)e.Snapshot.Child("message").Value;
                string type = e.Snapshot.Child("type").Value.ToString();
                Debug.Log($"{user}: {msg}");
                // Update UI
                OnMessageSent?.Invoke(this, new MessageEventArges() { UserId = user, Message = msg, Type = type });
            }
        }
    }
}
