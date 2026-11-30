using Newtonsoft.Json;

public class PlayerData
{
    [JsonProperty("pic")]
    public string PlayerProfilePictureURL { get; set; }
    [JsonProperty("nam")]
    public string PlayerName { get; set; }
    [JsonProperty("cnt")]
    public string PlayerCountry { get; set; }
    [JsonProperty("rnk")]
    public string PlayerRank { get; set; }
    [JsonProperty("cLeg")]
    public string PlayerLeague { get; set; }
    [JsonProperty("lvl")]
    public long PlayerLevel { get; set; }
    [JsonProperty("friendCode")]
    public string PlayerFriendCode { get; set; }
    [JsonProperty("exp")]
    public long PlayerExperiencePoints { get; set; }
    [JsonProperty("tm")]
    public long PlayerTotalMatches { get; set; }
    [JsonProperty("twm")]
    public long PlayerTotalWinningMatches { get; set; }
    [JsonProperty("twc")]
    public long PlayerTotalWinningCoins { get; set; }
    [JsonProperty("wr")]
    public long PlayerWorldRecord { get; set; }
    [JsonProperty("tWw")]
    public long PlayerWeekWinnings { get; set; }
}


public class StageInfo
{
    [JsonProperty("cost")]
    public long Cost {get; set;}
    [JsonProperty("prize")]
    public long Prize {get; set;}
}