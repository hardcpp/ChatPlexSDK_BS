using System;
using System.Linq;
using CP_SDK.Misc;
using Newtonsoft.Json;

namespace CP_SDK_BS.Game.BeatMaps
{
    public class MapDetail
    {
        [JsonProperty] public string id          = "";
        [JsonProperty] public string name        = "";
        [JsonProperty] public string description = "";

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public UserDetail uploader;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public MapDetailMetadata metadata;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public MapStats stats;

        [JsonProperty] public string uploaded = "";
        [JsonProperty] public bool   automapper;
        [JsonProperty] public bool   ranked;
        [JsonProperty] public bool   qualified;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public MapVersion[] versions;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        [JsonIgnore]
        public bool Partial = true;

        [JsonIgnore]
        public string PartialHash;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Partial BeatMap from ID
        /// </summary>
        /// <param name="p_Key">ID of the BeatMap</param>
        /// <returns></returns>
        public static MapDetail PartialFromKey(string p_Key)
            => new MapDetail { id = p_Key };

        /// <summary>
        /// Partial BeatMap from ID
        /// </summary>
        /// <param name="p_Hash">Hash of the BeatMap</param>
        /// <returns></returns>
        public static MapDetail PartialFromHash(string p_Hash)
            => new MapDetail { PartialHash = p_Hash };

        /// <summary>
        /// Populate partial BeatMap
        /// </summary>
        /// <param name="p_Callback">Completion/failure callback</param>
        public void Populate(Action<bool> p_Callback)
        {
            if (string.IsNullOrEmpty(PartialHash) && Partial)
                BeatMapsClient.PopulateOnlineByKey(this, p_Callback);
            else if (!string.IsNullOrEmpty(PartialHash) && Partial)
                BeatMapsClient.PopulateOnlineByHash(this, p_Callback);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Is the BeatMap valid
        /// </summary>
        /// <returns></returns>
        public bool IsValid()
        {
            if (Partial || string.IsNullOrEmpty(id))
                return false;

            MapVersion l_Version = SelectMapVersion();
            if (l_Version == null)
                return false;

            return l_Version.diffs != null && l_Version.diffs.Length >= 1;
        }

        /// <summary>
        /// Select default valid version
        /// </summary>
        /// <returns></returns>
        public MapVersion SelectMapVersion()
        {
            if (versions == null || versions.Length == 0)
                return null;

            return versions.Last();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get upload time
        /// </summary>
        /// <returns></returns>
        public DateTime GetUploadTime()
        {
            if (!string.IsNullOrEmpty(uploaded) && Time.TryParseInternational(uploaded, out DateTime l_Date))
                return l_Date;
            if (string.IsNullOrEmpty(uploaded) && (versions != null) & (versions.Length >= 1)
                                               && Time.TryParseInternational(SelectMapVersion().createdAt, out l_Date))
                return l_Date;

            return Time.FromUnixTime(0);
        }
    }
}
