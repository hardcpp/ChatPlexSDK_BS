using Newtonsoft.Json;

namespace CP_SDK_BS.Game.BeatMaps
{
    public class MapDifficulty
    {
        [JsonProperty] public float  njs;
        [JsonProperty] public float  offset;
        [JsonProperty] public int    notes;
        [JsonProperty] public int    bombs;
        [JsonProperty] public int    obstacles;
        [JsonProperty] public float  nps;
        [JsonProperty] public float  length;
        [JsonProperty] public string characteristic = "";
        [JsonProperty] public string difficulty     = "";
        [JsonProperty] public int    events;
        [JsonProperty] public bool   chroma;
        [JsonProperty] public bool   me;
        [JsonProperty] public bool   ne;
        [JsonProperty] public bool   cinema;
        [JsonProperty] public float  seconds;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public MapParitySummary paritySummary;

        [JsonProperty] public float stars;
    }
}
