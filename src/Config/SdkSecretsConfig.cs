using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Config/SdkSecretsConfig")]
public class SdkSecretsConfig : ScriptableObject
{
    public string googleWebClientId;
    public string appsFlyerDevKey;
    public string appsFlyerAppId;
    public string oneLinkTemplateId;
}

