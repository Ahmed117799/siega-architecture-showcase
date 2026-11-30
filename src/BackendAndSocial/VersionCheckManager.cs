using System;
using System.Collections.Generic;
using UnityEngine;
using Firebase;
using Firebase.RemoteConfig;
using Firebase.Extensions;

public class VersionCheckManager : MonoBehaviour
{
    private void Start()
    {
        InitializeFirebase();
    }

    private void InitializeFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            var dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                FetchRemoteConfig();
            }
            else
            {
                Debug.LogError($"Could not resolve Firebase dependencies: {dependencyStatus}");
            }
        });
    }

    private void FetchRemoteConfig() 
    {
        // Set in-app defaults in case connection fails
        Dictionary<string, object> defaults = new Dictionary<string, object>
        {
            { "min_required_version", Application.version }
        };

        FirebaseRemoteConfig.DefaultInstance.SetDefaultsAsync(defaults)
            .ContinueWithOnMainThread(_ => FirebaseRemoteConfig.DefaultInstance.FetchAsync(TimeSpan.Zero))
            .ContinueWithOnMainThread(fetchTask =>
            {
                if (fetchTask.IsCompleted)
                {
                    FirebaseRemoteConfig.DefaultInstance.ActivateAsync().ContinueWithOnMainThread(_ =>
                    {
                        CheckForUpdate();
                    });
                }
            });
    }

    private void CheckForUpdate()
    {
        string minRequiredVersionStr = FirebaseRemoteConfig.DefaultInstance
            .GetValue("min_required_version").StringValue;

        string currentVersionStr = Application.version;

        if (Version.TryParse(currentVersionStr, out Version currentVersion) &&
            Version.TryParse(minRequiredVersionStr, out Version minVersion))
        {
            if (currentVersion < minVersion)
            {
                // Force update required - lock the screen and display popup
                ShowForceUpdateUI();
            }
        }
    }

    private void ShowForceUpdateUI()
    {
        SiegaUIManager.Instance.InitializeForceUpdateUI(OnUpdateButtonClick);
    }

    public void OnUpdateButtonClick()
    {
#if UNITY_ANDROID
        string url = FirebaseRemoteConfig.DefaultInstance.GetValue("store_url_android").StringValue;
        if (string.IsNullOrEmpty(url)) url = $"market://details?id={Application.identifier}";
#elif UNITY_IOS
        string url = FirebaseRemoteConfig.DefaultInstance.GetValue("store_url_ios").StringValue;
#else
        string url = "";
#endif
        Application.OpenURL(url);
    }
}