using Newtonsoft.Json;

namespace CP_SDK_BS.Game.BeatMaps
{
    public class MapParitySummary
    {
        [JsonProperty] public int errors;
        [JsonProperty] public int warns;
        [JsonProperty] public int resets;
    }
}
