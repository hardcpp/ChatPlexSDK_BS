using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CP_SDK;
using CP_SDK.Extensions;
using CP_SDK.Unity;
using SongCore;
using UnityEngine;

namespace CP_SDK_BS.Game
{
    /// <summary>
    /// Level helper
    /// </summary>
    public class Levels
    {
        private static readonly List<Action> m_ReloadSongsCallbacks = new List<Action>(10);

        private static BeatmapLevelsModel      m_BeatmapLevelsModel;
        private static CancellationTokenSource m_GetLevelCancellationTokenSource;
        private static CancellationTokenSource m_GetLevelEntitlementStatusTokenSource;
        private static PlayerDataModel         m_PlayerDataModel;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get default pack cover
        /// </summary>
        /// <returns></returns>
        public static Sprite GetDefaultPackCover()
            => Loader.defaultCoverImage;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Reload songs
        /// </summary>
        /// <param name="p_Full">Full reload?</param>
        /// <param name="p_Callback">On finish callback</param>
        public static void ReloadSongs(bool p_Full, Action p_Callback = null)
        {
            Loader.SongsLoadedEvent -= ReloadSongs_Callback;
            Loader.SongsLoadedEvent += ReloadSongs_Callback;

            if (p_Callback != null)
            {
                lock (m_ReloadSongsCallbacks)
                    m_ReloadSongsCallbacks.Add(p_Callback);
            }

            MTMainThreadInvoker.Enqueue(() => Loader.Instance.RefreshSongs(p_Full));
        }

        /// <summary>
        /// Reload songs callback
        /// </summary>
        private static void ReloadSongs_Callback(Loader _, ConcurrentDictionary<string, BeatmapLevel> __)
        {
            Loader.SongsLoadedEvent -= ReloadSongs_Callback;

            MTMainThreadInvoker.Enqueue(() =>
            {
                var l_Callbacks = null as List<Action>;
                lock (m_ReloadSongsCallbacks)
                {
                    l_Callbacks = new List<Action>(m_ReloadSongsCallbacks);
                    m_ReloadSongsCallbacks.Clear();
                }

                foreach (Action l_Current in l_Callbacks)
                    l_Current();
            });
        }

        /// <summary>
        /// Check for mapping capability
        /// </summary>
        /// <param name="p_Capability">Capability name</param>
        /// <returns>True or false</returns>
        public static bool HasMappingCapability(string p_Capability) => Collections.capabilities.Contains(p_Capability);

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Sanitize a level ID for case matching
        /// </summary>
        /// <param name="p_LevelID">Input level ID</param>
        /// <returns>Sanitized level ID</returns>
        public static string SanitizeLevelID(string p_LevelID)
        {
            if (TryGetHashFromLevelID(p_LevelID, out string l_LevelHash))
            {
                /// Level hash is sanitized by TryGetHashFromLevelID
                return $"custom_level_{l_LevelHash}";
            }

            return p_LevelID;
        }

        /// <summary>
        /// Try get hash from level ID
        /// </summary>
        /// <param name="p_LevelID">Input level ID</param>
        /// <param name="p_Hash">OUT hash</param>
        /// <returns>true or false</returns>
        public static bool TryGetHashFromLevelID(string p_LevelID, out string p_Hash)
        {
            p_Hash = string.Empty;
            if (!LevelID_IsCustom(p_LevelID))
                return false;

            p_Hash = p_LevelID.Substring(13);
            if (p_Hash.Length >= 40 && p_Hash.Substring(0, 40).IsOnlyHexSymbols())
                p_Hash = p_Hash.Substring(0, 40).ToUpper();

            return true;
        }

        /// <summary>
        /// Try get level ID from hash
        /// </summary>
        /// <param name="p_Hash">Input hash</param>
        /// <param name="p_LevelID">OUT level ID</param>
        /// <returns>true or false</returns>
        public static bool TryGetLevelIDFromHash(string p_Hash, out string p_LevelID)
        {
            p_LevelID = string.Empty;
            if (string.IsNullOrEmpty(p_Hash) || p_Hash.Length != 40 /* TODO check for only hex*/)
                return false;

            p_LevelID = "custom_level_" + p_Hash.ToUpper();
            return true;
        }

        /// <summary>
        /// Is level ID a custom level ID
        /// </summary>
        /// <param name="p_LevelID">Input level ID</param>
        /// <returns>true or false</returns>
        public static bool LevelID_IsCustom(string p_LevelID)
        {
            if (p_LevelID == null || p_LevelID.Length < 13)
                return false;

            return p_LevelID.StartsWith("custom_level_", StringComparison.OrdinalIgnoreCase);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Try get BeatmapCharacteristicSO by serialized name
        /// </summary>
        /// <param name="p_SerializedName">Characteristic serialized name</param>
        /// <param name="p_BeatmapCharacteristicSO">OUT BeatmapCharacteristicSO</param>
        /// <returns>true or false</returns>
        public static bool TryGetBeatmapCharacteristicSOBySerializedName(
            string                      p_SerializedName,
            out BeatmapCharacteristicSO p_BeatmapCharacteristicSO)
        {
            p_BeatmapCharacteristicSO = null;
            if (string.IsNullOrWhiteSpace(p_SerializedName))
                return false;

            BeatmapCharacteristicCollection l_Collection = Loader.beatmapCharacteristicCollection;
            if (l_Collection == null)
            {
                ChatPlexSDK.Logger.Error(
                    "[CP_SDK_BS.Game][Levels.TryGetBeatmapCharacteristicSOBySerializedName] Invalid BeatmapCharacteristicCollection");
                return false;
            }

            string l_SerializedName = SanitizeBeatmapCharacteristicSOSerializedName(p_SerializedName);
            p_BeatmapCharacteristicSO = l_Collection.GetBeatmapCharacteristicBySerializedName(l_SerializedName);
            return p_BeatmapCharacteristicSO != null;
        }

        /// <summary>
        /// Sanitize BeatmapCharacteristicSO serialized name
        /// </summary>
        /// <param name="p_SerializedName">Input serialized name</param>
        /// <returns>Sanatized BeatmapCharacteristicSO serialized name or input</returns>
        public static string SanitizeBeatmapCharacteristicSOSerializedName(string p_SerializedName)
        {
            if (string.IsNullOrWhiteSpace(p_SerializedName))
                return string.Empty;

            if (p_SerializedName.Equals("Standard", StringComparison.OrdinalIgnoreCase))
                return "Standard";
            if (p_SerializedName.Equals("One Saber", StringComparison.OrdinalIgnoreCase)
             || p_SerializedName.Equals("OneSaber",  StringComparison.OrdinalIgnoreCase))
                return "OneSaber";
            if (p_SerializedName.Equals("No Arrows", StringComparison.OrdinalIgnoreCase)
             || p_SerializedName.Equals("NoArrows",  StringComparison.OrdinalIgnoreCase))
                return "NoArrows";
            if (p_SerializedName.Equals("360Degree", StringComparison.OrdinalIgnoreCase))
                return "360Degree";
            if (p_SerializedName.Equals("Lawless", StringComparison.OrdinalIgnoreCase))
                return "Lawless";
            if (p_SerializedName.Equals("90Degree", StringComparison.OrdinalIgnoreCase))
                return "90Degree";
            if (p_SerializedName.Equals("LightShow", StringComparison.OrdinalIgnoreCase)
             || p_SerializedName.Equals("Lightshow", StringComparison.OrdinalIgnoreCase))
                return "Lightshow";

            return p_SerializedName;
        }

        /// <summary>
        /// Get ordering value for a BeatmapCharacteristicSO
        /// </summary>
        /// <param name="p_CharacteristicName">Characteristic serialized name</param>
        /// <returns>Sorting order or 1000</returns>
        public static int GetBeatmapCharacteristicSOOrdering(string p_CharacteristicName)
        {
            string l_SerializedName = SanitizeBeatmapCharacteristicSOSerializedName(p_CharacteristicName);
            if (TryGetBeatmapCharacteristicSOBySerializedName(l_SerializedName,
                                                              out BeatmapCharacteristicSO l_CharacteristicSO))
                return l_CharacteristicSO.sortingOrder;

            return 1000;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// BeatmapDifficulty serialized name to difficulty name
        /// </summary>
        /// <param name="p_BeatmapDifficultySerializedName">BeatmapDifficulty serialized name</param>
        /// <returns>Difficulty name</returns>
        public static string BeatmapDifficultySerializedNameToDifficultyName(string p_BeatmapDifficultySerializedName)
        {
            if (p_BeatmapDifficultySerializedName.Equals("easy", StringComparison.OrdinalIgnoreCase))
                return "Easy";
            if (p_BeatmapDifficultySerializedName.Equals("normal", StringComparison.OrdinalIgnoreCase))
                return "Normal";
            if (p_BeatmapDifficultySerializedName.Equals("hard", StringComparison.OrdinalIgnoreCase))
                return "Hard";
            if (p_BeatmapDifficultySerializedName.Equals("expert", StringComparison.OrdinalIgnoreCase))
                return "Expert";
            if (p_BeatmapDifficultySerializedName.Equals("expertplus", StringComparison.OrdinalIgnoreCase))
                return "Expert+";

            ChatPlexSDK.Logger.Error(
                $"[CP_SDK_BS.Game][Level.BeatmapDifficultySerializedNameToDifficultyName] Unknown serialized difficulty \"{p_BeatmapDifficultySerializedName}\", fall back to \"? Expert+ ?\"");

            return "? Expert+ ?";
        }

        /// <summary>
        /// BeatmapDifficulty serialized name to difficulty name short
        /// </summary>
        /// <param name="p_BeatmapDifficultySerializedName">BeatmapDifficulty serialized name</param>
        /// <returns>Difficulty name short</returns>
        public static string BeatmapDifficultySerializedNameToDifficultyNameShort(
            string p_BeatmapDifficultySerializedName)
        {
            if (p_BeatmapDifficultySerializedName.Equals("easy", StringComparison.OrdinalIgnoreCase))
                return "E";
            if (p_BeatmapDifficultySerializedName.Equals("normal", StringComparison.OrdinalIgnoreCase))
                return "N";
            if (p_BeatmapDifficultySerializedName.Equals("hard", StringComparison.OrdinalIgnoreCase))
                return "H";
            if (p_BeatmapDifficultySerializedName.Equals("expert", StringComparison.OrdinalIgnoreCase))
                return "Ex";
            if (p_BeatmapDifficultySerializedName.Equals("expertplus", StringComparison.OrdinalIgnoreCase))
                return "Ex+";

            ChatPlexSDK.Logger.Error(
                $"[CP_SDK_BS.Game][Level.BeatmapDifficultySerializedNameToDifficultyNameShort] Unknown serialized difficulty \"{p_BeatmapDifficultySerializedName}\", fall back to ExpertPlus");

            return "E+";
        }

        /// <summary>
        /// BeatmapDifficulty serialized name to BeatmapDifficulty
        /// </summary>
        /// <param name="p_BeatmapDifficultySerializedName">BeatmapDifficulty serialized name</param>
        /// <returns>BeatmapDifficulty</returns>
        public static BeatmapDifficulty BeatmapDifficultySerializedNameToBeatmapDifficulty(
            string p_BeatmapDifficultySerializedName)
        {
            if (p_BeatmapDifficultySerializedName.Equals("easy", StringComparison.OrdinalIgnoreCase))
                return BeatmapDifficulty.Easy;
            if (p_BeatmapDifficultySerializedName.Equals("normal", StringComparison.OrdinalIgnoreCase))
                return BeatmapDifficulty.Normal;
            if (p_BeatmapDifficultySerializedName.Equals("hard", StringComparison.OrdinalIgnoreCase))
                return BeatmapDifficulty.Hard;
            if (p_BeatmapDifficultySerializedName.Equals("expert", StringComparison.OrdinalIgnoreCase))
                return BeatmapDifficulty.Expert;
            if (p_BeatmapDifficultySerializedName.Equals("expertplus", StringComparison.OrdinalIgnoreCase))
                return BeatmapDifficulty.ExpertPlus;

            ChatPlexSDK.Logger.Error(
                $"[CP_SDK_BS.Game][Level.BeatmapDifficultySerializedNameToBeatmapDifficulty] Unknown serialized difficulty \"{p_BeatmapDifficultySerializedName}\", fall back to ExpertPlus");

            return BeatmapDifficulty.ExpertPlus;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Own a DLC level by level ID
        /// </summary>
        /// <param name="p_LevelID">Level ID</param>
        /// <returns></returns>
        public static async Task<bool> OwnDLCLevelByLevelID(string p_LevelID)
        {
            if (LevelID_IsCustom(p_LevelID))
                return true;

            if (m_BeatmapLevelsModel == null)
                m_BeatmapLevelsModel = Resources.FindObjectsOfTypeAll<MainFlowCoordinator>()
                    .FirstOrDefault(x => x._beatmapLevelsModel != null)?._beatmapLevelsModel;

            if (m_BeatmapLevelsModel != null && m_BeatmapLevelsModel._entitlements != null)
            {
                m_GetLevelEntitlementStatusTokenSource?.Cancel();
                m_GetLevelEntitlementStatusTokenSource = new CancellationTokenSource();

                CancellationToken l_Token = m_GetLevelEntitlementStatusTokenSource.Token;
                return await m_BeatmapLevelsModel._entitlements.GetLevelEntitlementStatusAsync(p_LevelID, l_Token) ==
                       EntitlementStatus.Owned;
            }

            ChatPlexSDK.Logger.Error("[CP_SDK_BS.Game][Level.OwnDLCLevelByLevelID] Invalid AdditionalContentModel");

            return false;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Try to get BeatmapLevel by level ID
        /// </summary>
        /// <param name="p_LevelID">ID of the level</param>
        /// <param name="p_BeatmapLevel">OUT Found BeatmapLevel or null</param>
        /// <param name="silentFail">Should not log map not found error?</param>
        /// <returns>true or false </returns>
        public static bool TryGetBeatmapLevelForLevelID(
            string           p_LevelID,
            out BeatmapLevel p_BeatmapLevel,
            bool             silentFail = false)
        {
            p_BeatmapLevel = null;

            string l_LevelID = SanitizeLevelID(p_LevelID);
            if (LevelID_IsCustom(l_LevelID))
            {
                BeatmapLevel l_Custom = Loader.GetLevelById(l_LevelID);
                if (l_Custom != null)
                {
                    p_BeatmapLevel = l_Custom;
                    return true;
                }
            }

            if (m_BeatmapLevelsModel == null)
                m_BeatmapLevelsModel = Resources.FindObjectsOfTypeAll<MainFlowCoordinator>()
                    .FirstOrDefault(x => x._beatmapLevelsModel != null)?._beatmapLevelsModel;

            if (m_BeatmapLevelsModel != null)
            {
                BeatmapLevel l_Result = m_BeatmapLevelsModel.GetBeatmapLevel(l_LevelID);
                if (l_Result != null)
                {
                    p_BeatmapLevel = l_Result;
                    return true;
                }

                if (!silentFail)
                    ChatPlexSDK.Logger.Error(
                        "[CP_SDK_BS.Game][Level.TryGetBeatmapLevelForLevelID] GetBeatmapLevel failed");
            }
            else
                ChatPlexSDK.Logger.Error(
                    "[CP_SDK_BS.Game][Level.TryGetBeatmapLevelForLevelID] Invalid BeatmapLevelsModel");

            return false;
        }

        /// <summary>
        /// Try to get BeatmapLevel by Hash
        /// </summary>
        /// <param name="p_Hash">Hash of the level</param>
        /// <param name="p_BeatmapLevel">OUT Found BeatmapLevel or null</param>
        /// <param name="silentFail">Should not log map not found error?</param>
        /// <returns>true or false </returns>
        public static bool TryGetBeatmapLevelForHash(
            string           p_Hash,
            out BeatmapLevel p_BeatmapLevel,
            bool             silentFail = false)
        {
            p_BeatmapLevel = null;
            if (!TryGetLevelIDFromHash(p_Hash, out string l_LevelID))
                return false;

            return TryGetBeatmapLevelForLevelID(l_LevelID, out p_BeatmapLevel, silentFail);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Check if a difficulty is present in a BeatmapLevel
        /// </summary>
        /// <param name="p_BeatmapLevel">Input beatmap level</param>
        /// <param name="p_BeatmapCharacteristicSO">Desired BeatmapCharacteristicSO</param>
        /// <param name="p_BeatmapDifficulty">Desired BeatmapDifficulty</param>
        /// <returns>True or false</returns>
        public static bool BeatmapLevel_HasDifficulty(
            BeatmapLevel            p_BeatmapLevel,
            BeatmapCharacteristicSO p_BeatmapCharacteristicSO,
            BeatmapDifficulty       p_BeatmapDifficulty)
            => BeatmapLevel_TryGetBeatmapKey(p_BeatmapLevel, p_BeatmapCharacteristicSO, p_BeatmapDifficulty, out _);

        /// <summary>
        /// Try get a beatmap key from a BeatmapLevel
        /// </summary>
        /// <param name="p_BeatmapLevel">Input beatmap level</param>
        /// <param name="p_BeatmapCharacteristicSO">Desired BeatmapCharacteristicSO</param>
        /// <param name="p_BeatmapDifficulty">Desired BeatmapDifficulty</param>
        /// <param name="p_BeatmapKey">Out beatmap key</param>
        /// <returns>True or false</returns>
        public static bool BeatmapLevel_TryGetBeatmapKey(
            BeatmapLevel            p_BeatmapLevel,
            BeatmapCharacteristicSO p_BeatmapCharacteristicSO,
            BeatmapDifficulty       p_BeatmapDifficulty,
            out BeatmapKey          p_BeatmapKey)
        {
            p_BeatmapKey = default;
            if (p_BeatmapLevel == null || p_BeatmapCharacteristicSO == null)
                return false;

            foreach (BeatmapKey l_BeatmapKey in p_BeatmapLevel.GetBeatmapKeys())
            {
                if (l_BeatmapKey.gameplayType                    != GameplayType.BeatSaber ||
                    l_BeatmapKey.characteristic.SerializedName() != p_BeatmapCharacteristicSO.serializedName)
                    continue;
                if (l_BeatmapKey.difficulty != p_BeatmapDifficulty)
                    continue;

                p_BeatmapKey = l_BeatmapKey;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Try get custom requirements for a beatmap difficulty
        /// </summary>
        /// <param name="p_BeatmapLevel">Input beatmap level</param>
        /// <param name="p_BeatmapCharacteristicSO">Desired BeatmapCharacteristicSO</param>
        /// <param name="p_BeatmapDifficulty">Desired BeatmapDifficulty</param>
        /// <param name="p_CustomRequirements">OUT custom requirements</param>
        /// <returns>true or false</returns>
        public static bool TryGetCustomRequirementsFor(
            BeatmapLevel            p_BeatmapLevel,
            BeatmapCharacteristicSO p_BeatmapCharacteristicSO,
            BeatmapDifficulty       p_BeatmapDifficulty,
            out List<string>        p_CustomRequirements)
        {
            p_CustomRequirements = null;
            return p_BeatmapCharacteristicSO != null
                && TryGetCustomRequirementsFor(p_BeatmapLevel, p_BeatmapCharacteristicSO.AsEnum(), p_BeatmapDifficulty,
                                               out p_CustomRequirements);
        }

        internal static bool TryGetCustomRequirementsFor(
            BeatmapLevel          p_BeatmapLevel,
            BeatmapCharacteristic p_Characteristic,
            BeatmapDifficulty     p_BeatmapDifficulty,
            out List<string>      p_CustomRequirements)
        {
            p_CustomRequirements = null;
            if (p_BeatmapLevel == null || !LevelID_IsCustom(p_BeatmapLevel.levelID))
                return false;

            var l_Key = new BeatmapKey(p_BeatmapLevel.levelID, GameplayType.BeatSaber, p_Characteristic,
                                       p_BeatmapDifficulty);
            string[] l_Requirements = Collections.GetCustomLevelSongDifficultyData(l_Key)?.additionalDifficultyData
                ?._requirements;
            if (l_Requirements == null)
                return false;

            p_CustomRequirements = new List<string>(l_Requirements);
            return true;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Try to load BeatmapLevel cover image async
        /// </summary>
        /// <param name="p_BeatmapLevel">Input BeatmapLevel</param>
        /// <param name="p_Callback">Callback</param>
        public static void TryLoadBeatmapLevelCoverAsync(BeatmapLevel p_BeatmapLevel, Action<bool, Sprite> p_Callback)
        {
            if (p_BeatmapLevel == null || p_BeatmapLevel.previewMediaData == null)
            {
                MTMainThreadInvoker.Enqueue(() => p_Callback?.Invoke(false, GetDefaultPackCover()));
                return;
            }

            var l_CoverTask = null as Task<Sprite>;
            try
            {
                l_CoverTask = p_BeatmapLevel.previewMediaData.GetCoverSpriteAsync();
                l_CoverTask.ContinueWith(x =>
                {
                    if (x != null && x.IsCompleted && x.Result)
                        MTMainThreadInvoker.Enqueue(() => p_Callback?.Invoke(x.Result, x.Result));
                    else
                        MTMainThreadInvoker.Enqueue(() => p_Callback?.Invoke(false, GetDefaultPackCover()));
                });
            }
            catch (Exception l_Exception)
            {
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.Game][Level.TryLoadBeatmapLevelCoverAsync] Error:");
                ChatPlexSDK.Logger.Error(l_Exception);

                MTMainThreadInvoker.Enqueue(() => p_Callback?.Invoke(false, GetDefaultPackCover()));
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Load a BeatmapLevelData by level ID
        /// </summary>
        /// <param name="p_LevelID">ID of the level</param>
        /// <param name="p_LoadCallback">Load callback</param>
        public static async Task LoadBeatmapLevelDataByLevelID(
            string                                  p_LevelID,
            Action<BeatmapLevel, IBeatmapLevelData> p_LoadCallback)
        {
            await Task.Yield();

            string l_LevelID = SanitizeLevelID(p_LevelID);
            if (!TryGetBeatmapLevelForLevelID(l_LevelID, out BeatmapLevel l_BeatmapLevel))
            {
                p_LoadCallback(null, null);
                return;
            }

            if (!LevelID_IsCustom(p_LevelID))
            {
                if (!await OwnDLCLevelByLevelID(p_LevelID))
                {
                    p_LoadCallback(null, null);
                    return; /// In the case of unowned DLC, just bail out and do nothing
                }
            }

            LoadBeatmapLevelDataResult? l_Result = await LoadIBeatmapLevelDataAsync(p_LevelID);
            if (l_Result != null && !(l_Result?.isError == true))
                p_LoadCallback(l_BeatmapLevel, l_Result.Value.beatmapLevelData);
            else
                p_LoadCallback(null, null);
        }

        /// <summary>
        /// Start a BeatmapLevel
        /// </summary>
        /// <param name="level">Loaded level</param>
        /// <param name="characteristic">Beatmap game mode</param>
        /// <param name="difficulty">Beatmap difficulty</param>
        /// <param name="beatmapLevelData">Beatmap level data</param>
        /// <param name="overrideEnvironmentSettings">Environment settings</param>
        /// <param name="colorScheme">Color scheme</param>
        /// <param name="colorOverrideType">Color scheme override type</param>
        /// <param name="gameplayModifiers">Modifiers</param>
        /// <param name="playerSettings">Player settings</param>
        /// <param name="songFinishedCallback">Callback when the song is finished</param>
        /// <param name="menuButtonText">Menu button text</param>
        public static void StartBeatmapLevel(
            BeatmapLevel                                                           level,
            BeatmapCharacteristicSO                                                characteristic,
            BeatmapDifficulty                                                      difficulty,
            IBeatmapLevelData                                                      beatmapLevelData,
            OverrideEnvironmentSettings                                            overrideEnvironmentSettings = null,
            ColorScheme                                                            colorScheme                 = null,
            ColorOverrideType?                                                     colorOverrideType           = null,
            GameplayModifiers                                                      gameplayModifiers           = null,
            PlayerSpecificSettings                                                 playerSettings              = null,
            Action<StandardLevelScenesTransitionSetupData, LevelCompletionResults> songFinishedCallback        = null,
            string                                                                 menuButtonText              = "Menu")
        {
            if (level == null)
                return;

            // Get the menu-scoped Zenject services from the active solo coordinator.
            SoloFreePlayFlowCoordinator l_Solo = Resources.FindObjectsOfTypeAll<SoloFreePlayFlowCoordinator>()
                .FirstOrDefault(x => x._menuTransitionsHelper != null && x._environmentsListModel != null);

            if (l_Solo != null)
            {
                try
                {
                    if (!BeatmapLevel_TryGetBeatmapKey(level, characteristic, difficulty, out BeatmapKey l_BeatmapKey))
                    {
                        ChatPlexSDK.Logger.Error(
                            $"[CP_SDK_BS.Game][Level.StartBeatmapLevel] Missing beatmap key for '{level.levelID}', '{characteristic?.serializedName}'/'{difficulty}'");
                        return;
                    }

                    Scoring.BeatLeader_ManualWarmUpSubmission();
                    var gameplayAdditionInfo = new GameplayAdditionalInformation(
                        menuButtonText
                    );

                    l_Solo._menuTransitionsHelper.StartStandardLevel(
                        GameMode.Solo,
                        in l_BeatmapKey,
                        level,
                        overrideEnvironmentSettings,
                        colorScheme,
                        colorScheme != null && colorOverrideType == ColorOverrideType.All,
                        gameplayModifiers ?? new GameplayModifiers(),
                        playerSettings    ?? new PlayerSpecificSettings(),
                        null,
                        l_Solo._environmentsListModel,
                        gameplayAdditionInfo,
                        null,
                        null,
                        songFinishedCallback,
                        null,
                        // 1.47 accepts either the injected model or explicit data, never both.
                        l_Solo._menuTransitionsHelper._beatmapLevelsModel == null ? beatmapLevelData : null
                    );
                }
                catch (Exception l_Exception)
                {
                    ChatPlexSDK.Logger.Error("[CP_SDK_BS.Game][Level.StartBeatmapLevel] Error:");
                    ChatPlexSDK.Logger.Error(l_Exception);
                }
            }
            else
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.Game][Level.StartBeatmapLevel] Invalid MenuTransitionsHelper");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Load IBeatmapLevelData from a level ID
        /// </summary>
        /// <param name="p_LevelID">Level ID</param>
        /// <returns>LoadBeatmapLevelDataResult?</returns>
        private static async Task<LoadBeatmapLevelDataResult?> LoadIBeatmapLevelDataAsync(string p_LevelID)
        {
            if (m_BeatmapLevelsModel == null)
                m_BeatmapLevelsModel = Resources.FindObjectsOfTypeAll<MainFlowCoordinator>()
                    .FirstOrDefault(x => x._beatmapLevelsModel != null)?._beatmapLevelsModel;

            if (m_BeatmapLevelsModel?._entitlements != null)
            {
                m_GetLevelCancellationTokenSource?.Cancel();
                m_GetLevelCancellationTokenSource = new CancellationTokenSource();

                CancellationToken l_Token = m_GetLevelCancellationTokenSource.Token;

                LoadBeatmapLevelDataResult? l_Result = null;
                try
                {
                    BeatmapLevelDataVersion l_BeatmapLevelDataVersion =
                        await m_BeatmapLevelsModel._entitlements.GetLevelDataVersionAsync(p_LevelID, l_Token);
                    l_Token.ThrowIfCancellationRequested();
                    l_Result = await m_BeatmapLevelsModel
                        .LoadBeatmapLevelDataAsync(p_LevelID, l_BeatmapLevelDataVersion, l_Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (l_Token.IsCancellationRequested)
                {
                    return null;
                }

                if (l_Result?.isError == true || l_Result?.beatmapLevelData == null)
                    return null; /// Null out entirely in case of error

                return l_Result;
            }

            ChatPlexSDK.Logger.Error("[CP_SDK_BS.Game][Level.LoadIBeatmapLevelDataAsync] Invalid BeatmapLevelsModel");

            return null;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get accuracy
        /// </summary>
        /// <param name="p_MaxScore">Max score</param>
        /// <param name="p_Score">Result score</param>
        /// <returns></returns>
        public static float GetAccuracy(int p_MaxScore, int p_Score)
            => (float)Math.Round(1.0 / p_MaxScore * p_Score, 4);

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get scores from local cache for a level id
        /// </summary>
        /// <param name="p_LevelID">Level ID</param>
        /// <param name="p_HaveAnyScore">Have any score set</param>
        /// <param name="p_HaveAllScores">Have all scores set</param>
        /// <returns>Scores</returns>
        public static Dictionary<BeatmapCharacteristicSO, List<(BeatmapDifficulty, int)>> GetScoresByLevelID(
            string   p_LevelID,
            out bool p_HaveAnyScore,
            out bool p_HaveAllScores)
        {
            p_HaveAnyScore  = false;
            p_HaveAllScores = true;

            var l_Results = new Dictionary<BeatmapCharacteristicSO, List<(BeatmapDifficulty, int)>>();
            if (m_PlayerDataModel == null || !m_PlayerDataModel)
            {
                m_PlayerDataModel = Resources.FindObjectsOfTypeAll<PlayerDataModel>().FirstOrDefault();

                if (!m_PlayerDataModel)
                {
                    p_HaveAllScores = false;
                    return l_Results;
                }
            }

            string l_LevelID = SanitizeLevelID(p_LevelID);
            if (!TryGetBeatmapLevelForLevelID(l_LevelID, out BeatmapLevel l_BeatmapLevel))
            {
                p_HaveAllScores = false;
                return l_Results;
            }

            PlayerData                                   l_PlayerData     = m_PlayerDataModel?._playerData;
            Dictionary<BeatmapKey, PlayerLevelStatsData> l_LevelStatsData = l_PlayerData?.levelsStatsData;
            foreach (BeatmapKey l_BeatmapKey in l_BeatmapLevel.GetBeatmapKeys())
            {
                if (l_BeatmapKey.gameplayType != GameplayType.BeatSaber)
                    continue;

                if (!TryGetBeatmapCharacteristicSOBySerializedName(l_BeatmapKey.characteristic.SerializedName(),
                                                                   out BeatmapCharacteristicSO l_Characteristic))
                {
                    p_HaveAllScores = false;
                    continue;
                }

                if (!l_Results.ContainsKey(l_Characteristic))
                    l_Results.Add(l_Characteristic, new List<(BeatmapDifficulty, int)>());

                if (l_LevelStatsData != null                                                                    &&
                    l_LevelStatsData.TryGetValue(l_BeatmapKey, out PlayerLevelStatsData l_PlayerLevelStatsData) &&
                    l_PlayerLevelStatsData.playCount > 0)
                {
                    p_HaveAnyScore = true;
                    l_Results[l_Characteristic].Add((l_BeatmapKey.difficulty, l_PlayerLevelStatsData.highScore));
                }
                else
                {
                    p_HaveAllScores = false;
                    l_Results[l_Characteristic].Add((l_BeatmapKey.difficulty, -1));
                }
            }

            p_HaveAllScores &= p_HaveAnyScore;
            return l_Results;
        }
    }
}
