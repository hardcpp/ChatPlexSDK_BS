using Newtonsoft.Json;

namespace CP_SDK_BS.Game.BeatMaps
{
    public class UserDetail
    {
        [JsonProperty] public int    id;
        [JsonProperty] public string name   = "";
        [JsonProperty] public string hash   = "";
        [JsonProperty] public string avatar = "";
    }
}
