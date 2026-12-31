using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CP_SDK_BS.Game;
using CP_SDK_BS.Game.BeatMaps;
using CP_SDK;
using CP_SDK.Misc;
using CP_SDK.UI.Data;
using CP_SDK.Unity;
using UnityEngine;
using UnityEngine.Networking;
using Resources = UnityEngine.Resources;

namespace CP_SDK_BS.UI.Data
{
    /// <summary>
    /// Song list item
    /// </summary>
    public class SongListItem : IListItem
    {
        private static          Sprite                        m_DefaultCover;
        private static readonly Dictionary<string, Sprite>    m_CoverCache     = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, AudioClip> m_AudioClipCache = new Dictionary<string, AudioClip>();
        private static          SongPreviewPlayer             m_SongPreviewPlayer;
        private static readonly FastCancellationToken         m_LoadAudioToken = new FastCancellationToken();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private bool m_WasInit;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public string             TitlePrefix   = string.Empty;
        public MapDetail          BeatSaver_Map = null;
        public BeatmapLevel       BeatmapLevel;
        public Sprite             Cover;
        public string             Tooltip            = string.Empty;
        public SongListController SongListController = null;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public bool Invalid => BeatmapLevel == null && BeatSaver_Map == null;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /*
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="p_TitlePrefix">Title prefix</param>
        /// <param name="p_BeatSaver_Map">Remote map</param>
        /// <param name="p_CustomLevel">Local map</param>
        /// <param name="p_HoverHint">Hover hint text</param>
        /// <param name="p_CustomData">User custom dama</param>
        /// <param name="p_SongListController">Song list controller</param>
        public SongListItem(
                string                      p_TitlePrefix,
                Game.BeatMaps.MapDetail     p_BeatSaver_Map,
                CustomPreviewBeatmapLevel   p_CustomLevel,
                string                      p_HoverHint             = "",
                SongListController          p_SongListController    = null
            )
        {
            TitlePrefix           = p_TitlePrefix;
            BeatSaver_Map         = p_BeatSaver_Map;
            m_CustomLevel           = p_CustomLevel;
            m_HoverHint             = p_HoverHint;
            m_SongListController    = p_SongListController;
        }
        */
        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void Init()
        {
            if (m_WasInit)
                return;

            if (!m_DefaultCover)
            {
                LevelListTableCell l_GamePrefab = Resources.FindObjectsOfTypeAll<LevelListTableCell>().FirstOrDefault();
                if (l_GamePrefab)
                    m_DefaultCover = l_GamePrefab._coverImage?.sprite ?? null;
            }

            if (!m_SongPreviewPlayer)
                m_SongPreviewPlayer = Resources.FindObjectsOfTypeAll<SongPreviewPlayer>().FirstOrDefault();

            if (BeatmapLevel == null && BeatSaver_Map != null && !BeatSaver_Map.Partial)
            {
                if (Levels.TryGetBeatmapLevelForHash(GetLevelHash(), out BeatmapLevel l_LocalLevel, true))
                    BeatmapLevel = l_LocalLevel;
            }

            m_WasInit = true;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get level ID
        /// </summary>
        /// <returns></returns>
        public string GetLevelID()
        {
            if (BeatSaver_Map                         != null
             && BeatSaver_Map.SelectMapVersion()      != null
             && BeatSaver_Map.SelectMapVersion().hash != null
             && Levels.TryGetLevelIDFromHash(BeatSaver_Map.SelectMapVersion().hash, out string l_LevelID))
                return l_LevelID;
            if (BeatmapLevel != null)
                return BeatmapLevel.levelID;

            return "";
        }

        /// <summary>
        /// Get level hash
        /// </summary>
        /// <returns></returns>
        public string GetLevelHash()
        {
            if (BeatSaver_Map                         != null && BeatSaver_Map.SelectMapVersion() != null &&
                BeatSaver_Map.SelectMapVersion().hash != null)
                return BeatSaver_Map.SelectMapVersion().hash.ToUpper();
            if (BeatmapLevel != null && Levels.LevelID_IsCustom(BeatmapLevel.levelID) &&
                Levels.TryGetHashFromLevelID(BeatmapLevel.levelID, out string l_Hash))
                return l_Hash;

            return "";
        }

        /// <summary>
        /// Get level author name
        /// </summary>
        /// <returns></returns>
        public string GetLevelAuthorName()
        {
            if (BeatSaver_Map                         != null && BeatSaver_Map.SelectMapVersion() != null &&
                BeatSaver_Map.SelectMapVersion().hash != null)
                return BeatSaver_Map.metadata.levelAuthorName;
            if (BeatmapLevel != null)
                return string.Join(", ", BeatmapLevel.allMappers);

            return "<unk>";
        }

        /// <summary>
        /// Get level uploader
        /// </summary>
        /// <returns></returns>
        public string GetLevelUploaderName()
        {
            if (BeatSaver_Map                         != null && BeatSaver_Map.SelectMapVersion() != null &&
                BeatSaver_Map.SelectMapVersion().hash != null)
                return BeatSaver_Map.uploader.name;
            if (BeatmapLevel != null)
                return BeatmapLevel.allMappers.FirstOrDefault();

            return "<unk>";
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get song name
        /// </summary>
        /// <returns></returns>
        public string GetSongName()
        {
            if (BeatSaver_Map                         != null && BeatSaver_Map.SelectMapVersion() != null &&
                BeatSaver_Map.SelectMapVersion().hash != null)
                return BeatSaver_Map.metadata.songName;
            if (BeatmapLevel != null)
                return BeatmapLevel.songName;

            return "<unk>";
        }

        /// <summary>
        /// Get song author name
        /// </summary>
        /// <returns></returns>
        public string GetSongAuthorName()
        {
            if (BeatSaver_Map                         != null && BeatSaver_Map.SelectMapVersion() != null &&
                BeatSaver_Map.SelectMapVersion().hash != null)
                return BeatSaver_Map.metadata.songAuthorName;
            if (BeatmapLevel != null)
                return BeatmapLevel.songAuthorName;

            return "<unk>";
        }

        /// <summary>
        /// Get song duration in seconds
        /// </summary>
        /// <returns></returns>
        public int GetSongDuration()
        {
            if (BeatSaver_Map != null && !BeatSaver_Map.Partial)
                return BeatSaver_Map.metadata.duration;
            if (BeatmapLevel != null)
                return (int)BeatmapLevel.songDuration;

            return 0;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On show
        /// </summary>
        public override void OnShow()
        {
            if (!(Cell is SongListCell l_SongListCell))
                return;

            Init();

            string l_Title        = "";
            string l_SubTitle     = "";
            string l_Tooltip      = Tooltip == null ? "" : Tooltip;
            string l_BPMText      = "";
            string l_DurationText = "";

            if ((BeatSaver_Map != null && !BeatSaver_Map.Partial) || BeatmapLevel != null)
            {
                bool l_HaveSong = Levels.TryGetBeatmapLevelForLevelID(GetLevelID(), out _);
                Dictionary<BeatmapCharacteristicSO, List<(BeatmapDifficulty, int)>> l_Scores =
                    Levels.GetScoresByLevelID(GetLevelID(), out bool l_HaveAnyScore, out bool l_HaveAllScores);

                int   l_Duration = GetSongDuration();
                float l_BPM      = BeatmapLevel != null ? BeatmapLevel.beatsPerMinute : BeatSaver_Map.metadata.bpm;

                if (l_Scores.Count != 0)
                {
                    foreach (KeyValuePair<BeatmapCharacteristicSO, List<(BeatmapDifficulty, int)>> l_Row in l_Scores)
                    {
                        l_Tooltip += $"\n{l_Row.Key.serializedName} ";
                        foreach ((BeatmapDifficulty, int) l_SubRow in l_Row.Value)
                            l_Tooltip += l_SubRow.Item2 != -1 ? "<color=green>✔</color> " : "<color=red>❌</color> ";
                    }
                }

                var l_TitleBuilder = new StringBuilder(60);
                if (!string.IsNullOrWhiteSpace(TitlePrefix))
                    l_TitleBuilder.Append(TitlePrefix);

                if (BeatSaver_Map?.ranked ?? false)
                    l_TitleBuilder.Append("<#F8E600><b>⭐</b>");

                if (l_HaveAllScores)
                    l_TitleBuilder.Append("<#52F700>");
                else if (l_HaveAnyScore)
                    l_TitleBuilder.Append("<#F8E600>");
                else if (l_HaveSong)
                    l_TitleBuilder.Append("<#CCCCCC>");
                else
                    l_TitleBuilder.Append("<#FFFFFF>");

                l_TitleBuilder.Append(GetSongName());

                l_Title    = l_TitleBuilder.ToString();
                l_SubTitle = $"{GetSongAuthorName()} <#FFFFFF>[<size=85%>{GetLevelAuthorName()}]";
                l_BPMText  = ((int)l_BPM).ToString();
                l_DurationText = l_Duration >= 0.0
                    ? $"{Math.Floor((double)l_Duration / 60):N0}:{Math.Floor((double)l_Duration % 60):00}"
                    : "--";
            }
            else if (BeatSaver_Map != null && BeatSaver_Map.Partial)
                l_Title = "Loading from BeatSaver...";
            else
            {
                l_Title = "<#FF0000>Invalid song";
                l_SubTitle =
                    BeatmapLevel != null && Levels.TryGetHashFromLevelID(BeatmapLevel.levelID, out string l_Hash)
                        ? l_Hash
                        : "";
            }

            l_SongListCell.Cover.SetSprite(Cover ?? m_DefaultCover);
            l_SongListCell.Title.SetText(l_Title);
            l_SongListCell.SubTitle.SetText(l_SubTitle);

            if (!string.IsNullOrEmpty(l_DurationText))
            {
                l_SongListCell.Duration.gameObject.SetActive(true);
                l_SongListCell.Duration.SetText(l_DurationText);
            }
            else
                l_SongListCell.Duration.gameObject.SetActive(false);

            if (!string.IsNullOrEmpty(l_BPMText))
            {
                l_SongListCell.BPM.gameObject.SetActive(true);
                l_SongListCell.BPM.SetText(l_BPMText);
            }
            else
                l_SongListCell.BPM.gameObject.SetActive(false);

            l_SongListCell.Tooltip = l_Tooltip;

            if (Cover == null || !Cover)
                LoadLevelCover();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On select
        /// </summary>
        public override void OnSelect()
        {
            bool  l_PlayPreviewAudio   = SongListController?.PlayPreviewAudio()   ?? false;
            float l_PreviewAudioVolume = SongListController?.PreviewAudioVolume() ?? 0.5f;

            if (m_SongPreviewPlayer == null || !m_SongPreviewPlayer || !l_PlayPreviewAudio)
                return;

            if (Levels.TryGetBeatmapLevelForLevelID(GetLevelID(), out BeatmapLevel l_LocalSong))
            {
                if (m_AudioClipCache.TryGetValue(GetLevelHash(), out AudioClip l_AudioClip))
                {
                    if (m_SongPreviewPlayer.activeAudioClip == l_AudioClip)
                        return;

                    m_SongPreviewPlayer.CrossfadeTo(l_AudioClip, l_PreviewAudioVolume, l_LocalSong.previewStartTime,
                                                    l_LocalSong.previewDuration, () => { });
                }
                else
                {
                    m_LoadAudioToken.Cancel();

                    if (l_LocalSong.previewMediaData is FileSystemPreviewMediaData l_FileSystemPreviewMediaData)
                        MTCoroutineStarter.Start(
                            Coroutine_GetAudioAsync(l_FileSystemPreviewMediaData._previewAudioClipPath,
                                                    l_PreviewAudioVolume));
                }
            }
            else
            {
                /// Stop preview music if any
                m_SongPreviewPlayer.CrossfadeToDefault();
            }
        }

        /// <summary>
        /// On Unselect
        /// </summary>
        public override void OnUnselect()
        {
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Stop preview music if any
        /// </summary>
        public void StopPreviewMusic()
        {
            if (m_SongPreviewPlayer != null && m_SongPreviewPlayer)
                m_SongPreviewPlayer.CrossfadeToDefault();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Load level cover
        /// </summary>
        private void LoadLevelCover()
        {
            if (!Cover && m_CoverCache.TryGetValue(GetLevelHash(), out Sprite l_Cover))
            {
                if (l_Cover)
                {
                    CoverLoaded(l_Cover);
                    return;
                }

                m_CoverCache.Remove(GetLevelHash());
            }

            if (Levels.TryGetBeatmapLevelForLevelID(GetLevelID(), out BeatmapLevel l_LocalSong))
                Levels.TryLoadBeatmapLevelCoverAsync(l_LocalSong, (_, p_Sprite) => CoverLoaded(p_Sprite));
            else if (BeatSaver_Map != null)
            {
                byte[] l_CoverByte = BeatMapsClient.GetCoverImageFromCacheByKey(BeatSaver_Map.id);
                if (l_CoverByte != null && l_CoverByte.Length > 0)
                {
                    Texture2D l_Texture = Texture2DU.CreateFromRaw(l_CoverByte);
                    if (l_Texture != null)
                        CoverLoaded(Sprite.Create(l_Texture, new Rect(0, 0, l_Texture.width, l_Texture.height),
                                                  new Vector2(0.5f, 0.5f), 100));
                }
                else
                {
                    /// Fetch cover
                    BeatSaver_Map.SelectMapVersion().CoverImageBytes((p_Valid, p_CoverTaskResult) =>
                    {
                        if (p_Valid)
                            BeatMapsClient.CacheCoverImage(BeatSaver_Map, p_CoverTaskResult);

                        MTMainThreadInvoker.Enqueue(() =>
                        {
                            Texture2D l_Texture = Texture2DU.CreateFromRaw(p_CoverTaskResult);
                            if (l_Texture != null)
                                CoverLoaded(Sprite.Create(l_Texture, new Rect(0, 0, l_Texture.width, l_Texture.height),
                                                          new Vector2(0.5f, 0.5f), 100));
                        });
                    });
                }
            }
        }

        /// <summary>
        /// Level cover loaded
        /// </summary>
        /// <param name="p_Cover">Loaded cover</param>
        private void CoverLoaded(Sprite p_Cover)
        {
            Cover = p_Cover;

            if (!m_CoverCache.ContainsKey(GetLevelHash()))
                m_CoverCache.Add(GetLevelHash(), p_Cover);

            if (Cell is SongListCell l_SongListCell)
                l_SongListCell.Cover.SetSprite(Cover ?? m_DefaultCover);

            try
            {
                SongListController?.OnSongListItemCoverFetched(this);
            }
            catch (Exception l_Exception)
            {
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.UI.Data][SongListItem.CoverLoaded] Error:");
                ChatPlexSDK.Logger.Error(l_Exception);
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Load audio clip
        /// </summary>
        /// <param name="p_Path">Path to load</param>
        /// <param name="p_PreviewAudioVolume">Preview volume</param>
        /// <returns></returns>
        private IEnumerator Coroutine_GetAudioAsync(string p_Path, float p_PreviewAudioVolume)
        {
            int l_StartSerial = m_LoadAudioToken.Serial;

            yield return new WaitForEndOfFrame();

            if (m_LoadAudioToken.IsCancelled(l_StartSerial))
                yield break;

            string[] l_PathParts = p_Path.Split('/');
            string l_SafePath =
                string.Join("/", l_PathParts.Select(x => x == l_PathParts[0] ? x : Uri.EscapeUriString(x)).ToArray());
            string l_FinalURL = "file://" + l_SafePath.Replace("#", "%23");

            yield return new WaitForEndOfFrame();

            UnityWebRequest l_Loader = UnityWebRequestMultimedia.GetAudioClip(l_FinalURL, AudioType.OGGVORBIS);
            yield return l_Loader.SendWebRequest();

            /// Skip if it's not the menu
            if (ChatPlexSDK.ActiveGenericScene != EGenericScene.Menu)
                yield break;

            if (m_LoadAudioToken.IsCancelled(l_StartSerial))
                yield break;

            if (l_Loader.isNetworkError
             || l_Loader.isHttpError
             || !string.IsNullOrEmpty(l_Loader.error))
            {
                ChatPlexSDK.Logger.Error(
                    $"[CP_SDK_BS.UI.Data][SongListItem.Coroutine_GetAudioAsync] Can't load audio! {(!string.IsNullOrEmpty(l_Loader.error) ? l_Loader.error : string.Empty)}");
                yield break;
            }

            var l_AudioClip = null as AudioClip;
            try
            {
                ((DownloadHandlerAudioClip)l_Loader.downloadHandler).streamAudio = true;
                l_AudioClip = DownloadHandlerAudioClip.GetContent(l_Loader);

                if (l_AudioClip == null)
                {
                    ChatPlexSDK.Logger.Error(
                        "[CP_SDK_BS.UI.Data][SongListItem.Coroutine_GetAudioAsync] No audio found");
                    yield break;
                }
            }
            catch (Exception p_Exception)
            {
                ChatPlexSDK.Logger.Error(
                    "[CP_SDK_BS.UI.Data][SongListItem.Coroutine_GetAudioAsync] Can't load audio! Exception:");
                ChatPlexSDK.Logger.Error(p_Exception);
                yield break;
            }

            int l_RemainingTry = 15;
            var l_Waiter       = new WaitForSecondsRealtime(0.1f);

            while (l_AudioClip.loadState != AudioDataLoadState.Loaded
                && l_AudioClip.loadState != AudioDataLoadState.Failed)
            {
                yield return l_Waiter;
                l_RemainingTry--;

                if (l_RemainingTry < 0)
                    yield break;

                if (m_LoadAudioToken.IsCancelled(l_StartSerial))
                    yield break;
            }

            if (ChatPlexSDK.ActiveGenericScene != EGenericScene.Menu)
                yield break;

            if (m_LoadAudioToken.IsCancelled(l_StartSerial))
                yield break;

            if (l_AudioClip.loadState != AudioDataLoadState.Loaded)
                yield break;

            try
            {
                if (!m_AudioClipCache.ContainsKey(GetLevelHash()))
                    m_AudioClipCache.Add(GetLevelHash(), l_AudioClip);

                if (m_SongPreviewPlayer && m_SongPreviewPlayer.activeAudioClip != l_AudioClip)
                    m_SongPreviewPlayer.CrossfadeTo(l_AudioClip, p_PreviewAudioVolume, BeatmapLevel.previewStartTime,
                                                    BeatmapLevel.previewDuration, () => { });
            }
            catch (Exception)
            {
            }
        }
    }
}
