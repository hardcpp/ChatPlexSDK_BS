using Newtonsoft.Json;

namespace CP_SDK_BS.Game.BeatMaps
{
    public class MapDetailMetadata
    {
        [JsonProperty] public float  bpm;
        [JsonProperty] public int    duration;
        [JsonProperty] public string songName        = "";
        [JsonProperty] public string songSubName     = "";
        [JsonProperty] public string songAuthorName  = "";
        [JsonProperty] public string levelAuthorName = "";
    }
}
