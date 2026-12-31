using Newtonsoft.Json;

namespace CP_SDK_BS.Game.BeatMaps
{
    public class MapStats
    {
        [JsonProperty] public int   plays;
        [JsonProperty] public int   downloads;
        [JsonProperty] public int   upvotes;
        [JsonProperty] public int   downvotes;
        [JsonProperty] public float score;
    }
}
