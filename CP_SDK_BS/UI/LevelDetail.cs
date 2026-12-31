using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BGLib.Polyglot;
using CP_SDK_BS.Game;
using CP_SDK_BS.Game.BeatMaps;
using CP_SDK;
using CP_SDK.UI;
using CP_SDK.UI.Components;
using CP_SDK.Unity;
using HMUI;
using IPA.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CP_SDK_BS.UI
{
    /// <summary>
    /// Song detail widget
    /// </summary>
    public class LevelDetail
    {
        private static GameObject m_SongDetailViewTemplate;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Init
        /// </summary>
        internal static void Init()
        {
            if (m_SongDetailViewTemplate)
                return;

            StandardLevelDetailView l_Template = Resources.FindObjectsOfTypeAll<StandardLevelDetailView>()
                .FirstOrDefault(x => x.gameObject.name == "LevelDetail" && x._beatmapLevelsModel?.levelLoader != null);
            if (!l_Template)
                return;

            m_SongDetailViewTemplate      = GameObject.Instantiate(l_Template.gameObject);
            m_SongDetailViewTemplate.name = "BSP_SongDetailViewTemplate";

            try
            {
                var l_Component = m_SongDetailViewTemplate.GetComponent<StandardLevelDetailView>();
                if (l_Component)
                {
                    // OnDisable removes the download listener from the injected level model.
                    l_Component.SetField("_beatmapLevelsModel", l_Template._beatmapLevelsModel);
                    GameObject.DestroyImmediate(l_Component);
                }
            }
            catch (Exception l_Exception)
            {
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.UI][LevelDetail.Init] Error:");
                ChatPlexSDK.Logger.Error(l_Exception);
            }
        }

        /// <summary>
        /// When the game is reloaded
        /// </summary>
        public static void OnGameSoftReload() => m_SongDetailViewTemplate = null;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private readonly GameObject m_GameObject;
        private readonly TextMeshProUGUI m_SongNameText;
        private readonly TextMeshProUGUI m_AuthorNameText;
        private readonly ImageView m_SongCoverImage;
        private readonly TextMeshProUGUI m_SongTimeText;
        private readonly TextMeshProUGUI m_SongBPMText;
        private readonly TextMeshProUGUI m_SongNPSText;
        private readonly TextMeshProUGUI m_SongNJSText;
        private readonly TextMeshProUGUI m_SongOffsetText;
        private readonly TextMeshProUGUI m_SongNotesText;
        private readonly TextMeshProUGUI m_SongObstaclesText;
        private readonly TextMeshProUGUI m_SongBombsText;
        private readonly BeatmapDifficultySegmentedControlController m_DifficultiesSegmentedControllerClone;
        private readonly BeatmapCharacteristicSegmentedControlController m_CharacteristicSegmentedControllerClone;
        private readonly TextSegmentedControl m_SongDiffSegmentedControl;
        private readonly IconSegmentedControl m_SongCharacteristicSegmentedControl;
        private readonly CSecondaryButton m_SecondaryButton;
        private readonly CPrimaryButton m_PrimaryButton;
        private readonly GameObject m_FavoriteToggle;
        private          BeatmapLevel m_LocalBeatMap;
        private          MapDetail m_BeatMap;
        private readonly List<BeatmapCharacteristicSO> m_DisplayedCharacteristics = new List<BeatmapCharacteristicSO>();
        private          BeatmapKey[] m_LocalDifficulties = Array.Empty<BeatmapKey>();
        private          int m_SelectionVersion;
        private          BeatmapDifficulty? m_LimitedBeatmapDifficulty;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private double m_Time;
        private float  m_BPM;
        private float  m_NPS;
        private int    m_NJS;
        private float  m_Offset;
        private int    m_Notes;
        private int    m_Obstacles;
        private int    m_Bombs;
        private string m_Difficulty = "";

        private IconSegmentedControl.DataItem m_Characteristic;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public BeatmapCharacteristicSO SelectedBeatmapCharacteristicSO;
        public BeatmapDifficulty       SelectedBeatmapDifficulty = BeatmapDifficulty.Easy;

        public event Action<BeatmapKey> OnActiveDifficultyChanged;

        public Action OnSecondaryButton;
        public Action OnPrimaryButton;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public string Name
        {
            get => m_SongNameText.text;
            set
            {
                string l_HTMLStripped = Regex.Replace(value, "<.*?>", string.Empty);

                if (l_HTMLStripped.Length < 30)
                    m_SongNameText.text = value;
                else
                    m_SongNameText.text = value.Substring(0, 27) + "...";
            }
        }

        public string AuthorNameText
        {
            get => m_AuthorNameText.text;
            set
            {
                string l_HTMLStripped = Regex.Replace(value, "<.*?>", string.Empty);

                if (l_HTMLStripped.Length < 32)
                    m_AuthorNameText.text = value;
                else
                    m_AuthorNameText.text = value.Substring(0, 29) + "...";
            }
        }

        public Sprite Cover
        {
            get => m_SongCoverImage.sprite;
            set => m_SongCoverImage.sprite = value;
        }

        public double Time
        {
            get => m_Time;
            set
            {
                m_Time              = value;
                m_SongTimeText.text = value >= 0.0 ? $"{Math.Floor(value / 60):N0}:{Math.Floor(value % 60):00}" : "--";
            }
        }

        public float BPM
        {
            get => m_BPM;
            set
            {
                m_BPM              = value;
                m_SongBPMText.text = value.ToString("F0");
            }
        }

        public float NPS
        {
            get => m_NPS;
            set
            {
                m_NPS              = value;
                m_SongNPSText.text = value >= 0f ? value.ToString("F2") : "--";
            }
        }

        public int NJS
        {
            get => m_NJS;
            set
            {
                m_NJS              = value;
                m_SongNJSText.text = value >= 0 ? value.ToString() : "--";
            }
        }

        public float Offset
        {
            get => m_Offset;
            set
            {
                m_Offset              = value;
                m_SongOffsetText.text = !float.IsNaN(value) ? value.ToString("F1") : "--";
            }
        }

        public int Notes
        {
            get => m_Notes;
            set
            {
                m_Notes              = value;
                m_SongNotesText.text = value >= 0 ? value.ToString() : "--";
            }
        }

        public int Obstacles
        {
            get => m_Obstacles;
            set
            {
                m_Obstacles              = value;
                m_SongObstaclesText.text = value >= 0 ? value.ToString() : "--";
            }
        }

        public int Bombs
        {
            get => m_Bombs;
            set
            {
                m_Bombs              = value;
                m_SongBombsText.text = value >= 0 ? value.ToString() : "--";
            }
        }

        public IconSegmentedControl.DataItem Characteristic
        {
            get => m_Characteristic;
            set
            {
                m_Characteristic = value;
                m_SongCharacteristicSegmentedControl.SetDataNoHoverHint(
                    new List<IconSegmentedControl.DataItem> { value }.ToArray());
            }
        }

        public string Difficulty
        {
            get => m_Difficulty;
            set
            {
                m_Difficulty = value;
                m_SongDiffSegmentedControl.SetTexts(new[] { value });
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="p_Parent">Parent transform</param>
        public LevelDetail(Transform p_Parent)
        {
            Init();
            if (!m_SongDetailViewTemplate)
                throw new InvalidOperationException("No initialized LevelDetail view was found.");

            m_GameObject = GameObject.Instantiate(m_SongDetailViewTemplate, p_Parent);

            IEnumerable<RectTransform> l_BSMLObjects = m_GameObject.GetComponentsInChildren<RectTransform>()
                .Where(x => x.gameObject.name.StartsWith("BSML"));
            HoverHint[]          l_HoverHints      = m_GameObject.GetComponentsInChildren<HoverHint>(true);
            LocalizedHoverHint[] l_LocalHoverHints = m_GameObject.GetComponentsInChildren<LocalizedHoverHint>(true);

            foreach (RectTransform l_Current in l_BSMLObjects) GameObject.Destroy(l_Current.gameObject);
            foreach (HoverHint l_Current in l_HoverHints) GameObject.Destroy(l_Current);
            foreach (LocalizedHoverHint l_Current in l_LocalHoverHints) GameObject.Destroy(l_Current);

            /// Favorite toggle
            m_FavoriteToggle = m_GameObject.transform.Find("FavoriteToggle").gameObject;
            m_FavoriteToggle.SetActive(false);

            /// Find play buttons
            Transform l_ActionButtons  = m_GameObject.transform.Find("ActionButtons");
            Transform l_PracticeButton = l_ActionButtons.Find("PracticeButton");
            Transform l_PlayButton     = l_ActionButtons.Find("ActionButton");

            /// Re-bind play button
            if (l_PlayButton.GetComponent<UnityEngine.UI.Button>())
            {
                var l_ActionButtonsRTransform = l_ActionButtons.transform as RectTransform;
                l_ActionButtonsRTransform.anchoredPosition =
                    new Vector2(-0.5f, l_ActionButtonsRTransform.anchoredPosition.y);

                Transform l_ButtonsParent = l_PlayButton.transform.parent;
                GameObject.Destroy(l_PracticeButton.gameObject);
                GameObject.Destroy(l_PlayButton.gameObject);

                m_SecondaryButton = UISystem.SecondaryButtonFactory.Create("Secondary", l_ButtonsParent);
                m_SecondaryButton.SetText("Secondary");
                m_SecondaryButton.SetHeight(8f).SetWidth(30f);
                m_SecondaryButton.OnClick(OnSecondaryButtonClicked);

                m_PrimaryButton = UISystem.PrimaryButtonFactory.Create("Primary", l_ButtonsParent);
                m_PrimaryButton.SetText("Primary");
                m_PrimaryButton.SetHeight(8f).SetWidth(30f);
                m_PrimaryButton.OnClick(OnPrimaryButtonClicked);

                SetSecondaryButtonEnabled(false);
                SetSecondaryButtonText("?");
                SetPrimaryButtonEnabled(true);
                SetPrimaryButtonText("?");
            }

            m_CharacteristicSegmentedControllerClone = m_GameObject.transform.Find("BeatmapCharacteristic")
                .Find("BeatmapCharacteristicSegmentedControl")
                .GetComponent<BeatmapCharacteristicSegmentedControlController>();
            m_SongCharacteristicSegmentedControl =
                HMUIIconSegmentedControl.Create(m_CharacteristicSegmentedControllerClone.transform as RectTransform,
                                                true);

            m_DifficultiesSegmentedControllerClone = m_GameObject.transform.Find("BeatmapDifficulty")
                .GetComponentInChildren<BeatmapDifficultySegmentedControlController>();
            m_SongDiffSegmentedControl =
                HMUITextSegmentedControl.Create(m_DifficultiesSegmentedControllerClone.transform as RectTransform,
                                                true);

            Transform l_LevelBarBig = m_GameObject.transform.Find("LevelBarBig");

            m_SongNameText = l_LevelBarBig.GetComponentsInChildren<TextMeshProUGUI>()
                .First(x => x.gameObject.name == "SongNameText");
            m_AuthorNameText = l_LevelBarBig.GetComponentsInChildren<TextMeshProUGUI>()
                .First(x => x.gameObject.name == "AuthorNameText");
            m_SongCoverImage = l_LevelBarBig.Find("SongArtwork").GetComponent<ImageView>();

            m_SongCoverImage.rectTransform.anchoredPosition =
                new Vector2(2.000f, m_SongCoverImage.rectTransform.anchoredPosition.y);
            m_SongNameText.rectTransform.anchoredPosition =
                new Vector2(-0.195f, m_SongNameText.rectTransform.anchoredPosition.y);
            m_AuthorNameText.richText = true;

            /// Disable multiline
            l_LevelBarBig.Find("MultipleLineTextContainer").gameObject.SetActive(false);

            Transform l_BeatmapParamsPanel = m_GameObject.transform.Find("BeatmapParamsPanel");
            l_BeatmapParamsPanel.transform.localPosition =
                l_BeatmapParamsPanel.transform.localPosition + (2 * Vector3.up);

            l_BeatmapParamsPanel.gameObject.AddComponent<HorizontalLayoutGroup>().childControlHeight = false;
            l_BeatmapParamsPanel.gameObject.AddComponent<LayoutElement>();

            m_SongNPSText = l_BeatmapParamsPanel.GetComponentsInChildren<TextMeshProUGUI>()
                .First(x => x.gameObject.transform.parent.name == "NPS");
            m_SongNotesText = l_BeatmapParamsPanel.GetComponentsInChildren<TextMeshProUGUI>()
                .First(x => x.gameObject.transform.parent.name == "NotesCount");
            m_SongObstaclesText = l_BeatmapParamsPanel.GetComponentsInChildren<TextMeshProUGUI>()
                .First(x => x.gameObject.transform.parent.name == "ObstaclesCount");
            m_SongBombsText = l_BeatmapParamsPanel.GetComponentsInChildren<TextMeshProUGUI>()
                .First(x => x.gameObject.transform.parent.name == "BombsCount");

            Vector2 l_SizeDelta = (m_SongNPSText.transform.parent.transform as RectTransform).sizeDelta;
            l_SizeDelta.y *= 2;

            m_SongNPSText.transform.parent.gameObject.AddComponent<VerticalLayoutGroup>().padding =
                new RectOffset(0, 0, 0, 3);
            m_SongNPSText.transform.parent.gameObject.AddComponent<LayoutElement>();
            (m_SongNPSText.transform.parent.transform as RectTransform).sizeDelta = l_SizeDelta;

            m_SongNotesText.transform.parent.gameObject.AddComponent<VerticalLayoutGroup>().padding =
                new RectOffset(0, 0, 0, 3);
            m_SongNotesText.transform.parent.gameObject.AddComponent<LayoutElement>();
            (m_SongNotesText.transform.parent.transform as RectTransform).sizeDelta = l_SizeDelta;

            m_SongObstaclesText.transform.parent.gameObject.AddComponent<VerticalLayoutGroup>().padding =
                new RectOffset(0, 0, 0, 3);
            m_SongObstaclesText.transform.parent.gameObject.AddComponent<LayoutElement>();
            (m_SongObstaclesText.transform.parent.transform as RectTransform).sizeDelta = l_SizeDelta;

            m_SongBombsText.transform.parent.gameObject.AddComponent<VerticalLayoutGroup>().padding =
                new RectOffset(0, 0, 0, 3);
            m_SongBombsText.transform.parent.gameObject.AddComponent<LayoutElement>();
            (m_SongBombsText.transform.parent.transform as RectTransform).sizeDelta = l_SizeDelta;

            /// Patch
            Texture2D l_OffsetTexture = Texture2DU.CreateFromRaw(
                CP_SDK.Misc.Resources.FromRelPath(Assembly.GetExecutingAssembly(),
                                                  "CP_SDK_BS.UI.Resources.Offset.png"));
            Sprite l_OffsetSprite = SpriteU.CreateFromTexture(l_OffsetTexture, 100f, Vector2.one * 16f);
            m_SongOffsetText = GameObject
                .Instantiate(m_SongNPSText.transform.parent.gameObject, m_SongNPSText.transform.parent.parent)
                .GetComponentInChildren<TextMeshProUGUI>();
            m_SongOffsetText.transform.parent.SetAsFirstSibling();
            m_SongOffsetText.transform.parent.GetComponentInChildren<ImageView>().sprite = l_OffsetSprite;

            Texture2D l_NJSTexture = Texture2DU.CreateFromRaw(
                CP_SDK.Misc.Resources.FromRelPath(Assembly.GetExecutingAssembly(), "CP_SDK_BS.UI.Resources.NJS.png"));
            Sprite l_NJSSprite = SpriteU.CreateFromTexture(l_NJSTexture, 100f, Vector2.one * 16f);
            m_SongNJSText = GameObject
                .Instantiate(m_SongNPSText.transform.parent.gameObject, m_SongNPSText.transform.parent.parent)
                .GetComponentInChildren<TextMeshProUGUI>();
            m_SongNJSText.transform.parent.SetAsFirstSibling();
            m_SongNJSText.transform.parent.GetComponentInChildren<ImageView>().sprite = l_NJSSprite;

            m_SongNPSText.transform.parent.SetAsFirstSibling();

            m_SongBPMText = GameObject
                .Instantiate(m_SongNPSText.transform.parent.gameObject, m_SongNPSText.transform.parent.parent)
                .GetComponentInChildren<TextMeshProUGUI>();
            m_SongBPMText.transform.parent.SetAsFirstSibling();
            m_SongBPMText.transform.parent.GetComponentInChildren<ImageView>().sprite =
                Resources.FindObjectsOfTypeAll<Sprite>().First(x => x.name == "MetronomeIcon");

            m_SongTimeText = GameObject
                .Instantiate(m_SongNPSText.transform.parent.gameObject, m_SongNPSText.transform.parent.parent)
                .GetComponentInChildren<TextMeshProUGUI>();
            m_SongTimeText.transform.parent.SetAsFirstSibling();
            m_SongTimeText.transform.parent.GetComponentInChildren<ImageView>().sprite =
                Resources.FindObjectsOfTypeAll<Sprite>().First(x => x.name == "ClockIcon");

            /// Bind events
            m_SongCharacteristicSegmentedControl.didSelectCellEvent += OnCharacteristicChanged;
            m_SongDiffSegmentedControl.didSelectCellEvent           += OnDifficultyChanged;

            try
            {
                foreach (TextMeshProUGUI l_Text in m_GameObject.GetComponentsInChildren<TextMeshProUGUI>(true))
                    l_Text.fontStyle &= ~FontStyles.Italic;

                foreach (ImageView l_Image in m_GameObject.GetComponentsInChildren<ImageView>(true))
                {
                    m_SongCoverImage._skew = 0f;
                    m_SongCoverImage.SetAllDirty();

                    Transform beatmapLevelVersions = m_SongCoverImage.transform.Find("BeatmapLevelVersions");
                    if (beatmapLevelVersions)
                        beatmapLevelVersions.gameObject.SetActive(false);
                }
            }
            catch (Exception)
            {
            }

            m_GameObject.SetActive(true);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Set if the game object is active
        /// </summary>
        /// <param name="p_Active">New state</param>
        public void SetActive(bool p_Active) => m_GameObject.SetActive(p_Active);

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Reset widget state
        /// </summary>
        public void Reset()
        {
            m_LocalBeatMap = null;
            m_BeatMap      = null;
            m_DisplayedCharacteristics.Clear();
            m_LocalDifficulties = Array.Empty<BeatmapKey>();
            ++m_SelectionVersion;
            m_LimitedBeatmapDifficulty = null;
            m_Characteristic           = null;

            SelectedBeatmapCharacteristicSO = null;
            SelectedBeatmapDifficulty       = BeatmapDifficulty.Easy;

            Name           = "--";
            AuthorNameText = "--";
            Cover          = Levels.GetDefaultPackCover();
            ClearDifficultyStats();
        }

        /// <summary>
        /// Clear difficulty stats
        /// </summary>
        private void ClearDifficultyStats()
        {
            Time      = -1f;
            NPS       = -1f;
            NJS       = -1;
            Offset    = float.NaN;
            Notes     = -1;
            Obstacles = -1;
            Bombs     = -1;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Set from game
        /// </summary>
        /// <param name="p_BeatMap">BeatMap</param>
        /// <param name="p_Cover">Cover texture</param>
        /// <param name="p_Characteristic">Game mode</param>
        /// <param name="p_Difficulty">Difficulty</param>
        /// <returns></returns>
        public bool FromGame(
            BeatmapLevel            p_BeatMap,
            Sprite                  p_Cover,
            BeatmapCharacteristicSO p_Characteristic,
            BeatmapDifficulty       p_Difficulty)
        {
            Reset();

            if (p_BeatMap == null)
            {
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.UI][LevelDetail.FromGame] Null Beatmap provided!");
                return false;
            }

            if (!Levels.BeatmapLevel_HasDifficulty(p_BeatMap, p_Characteristic, p_Difficulty))
                return false;

            /// Store beatmap
            m_LocalBeatMap = p_BeatMap;
            m_DisplayedCharacteristics.Add(p_Characteristic);
            m_LimitedBeatmapDifficulty = p_Difficulty;

            /// Display mode
            Characteristic = new IconSegmentedControl.DataItem(p_Characteristic.icon,
                                                               Localization.Get(
                                                                   p_Characteristic.descriptionLocalizationKey));

            m_SongCharacteristicSegmentedControl.SetDataNoHoverHint(new[] { Characteristic });
            m_SongCharacteristicSegmentedControl.SelectCellWithNumber(0);
            OnCharacteristicChanged(null, 0);

            Name           = p_BeatMap.songName;
            AuthorNameText = "Mapped by <b><u>" + (p_BeatMap.allMappers.FirstOrDefault() ?? "") + "</b></u>";
            Cover          = p_Cover ?? Levels.GetDefaultPackCover();
            Time           = p_BeatMap.songDuration;
            BPM            = p_BeatMap.beatsPerMinute;

            return true;
        }

        /// <summary>
        /// Set from game
        /// </summary>
        /// <param name="p_BeatMap">BeatMap</param>
        /// <param name="p_Cover">Cover texture</param>
        /// <returns></returns>
        public bool FromGame(BeatmapLevel p_BeatMap, Sprite p_Cover)
        {
            Reset();

            if (p_BeatMap == null)
            {
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.UI][LevelDetail.FromGame] Null Beatmap provided!");
                return false;
            }

            /// Display modes
            var l_Characteristics = new List<IconSegmentedControl.DataItem>();
            foreach (BeatmapCharacteristic characteristic in p_BeatMap.GetCharacteristics(GameplayType.BeatSaber)
                         .Distinct())
            {
                if (!Levels.TryGetBeatmapCharacteristicSOBySerializedName(
                        characteristic.SerializedName(), out BeatmapCharacteristicSO info))
                    continue;

                m_DisplayedCharacteristics.Add(info);
                l_Characteristics.Add(new IconSegmentedControl.DataItem(info.icon, characteristic.LocalizedHint()));
            }

            if (l_Characteristics.Count == 0)
            {
                ChatPlexSDK.Logger.Error(
                    $"[CP_SDK_BS.UI][LevelDetail.FromGame] No valid characteristics found for map \"{p_BeatMap.levelID}\"!");
                return false;
            }

            /// Store beatmap
            m_LocalBeatMap = p_BeatMap;

            m_SongCharacteristicSegmentedControl.SetDataNoHoverHint(l_Characteristics.ToArray());
            m_SongCharacteristicSegmentedControl.SelectCellWithNumber(0);
            OnCharacteristicChanged(null, 0);

            /// Display informations
            Name           = p_BeatMap.songName;
            AuthorNameText = "Mapped by <b><u>" + p_BeatMap.allMappers.FirstOrDefault() + "</b></u>";
            Cover          = p_Cover ?? Levels.GetDefaultPackCover();
            BPM            = p_BeatMap.beatsPerMinute;

            return true;
        }

        /// <summary>
        /// Set from BeatSaver
        /// </summary>
        /// <param name="p_BeatMap">BeatMap</param>
        /// <param name="p_Cover">Cover texture</param>
        /// <param name="p_Characteristic">Game mode</param>
        /// <param name="p_DifficultyRaw">Difficulty raw</param>
        /// <param name="p_CharacteristicSO">Out SO characteristic</param>
        /// <returns></returns>
        public bool FromBeatSaver(
            MapDetail                   p_BeatMap,
            Sprite                      p_Cover,
            string                      p_Characteristic,
            string                      p_DifficultyRaw,
            out BeatmapCharacteristicSO p_CharacteristicSO)
        {
            Reset();

            p_CharacteristicSO = null;

            if (p_BeatMap == null)
            {
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.UI][LevelDetail.FromBeatSaver1] Null Beatmap provided!");
                return false;
            }

            MapVersion l_Version = p_BeatMap.SelectMapVersion();
            if (l_Version == null)
            {
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.UI][LevelDetail.FromBeatSaver1] Null version provided!");
                return false;
            }

            List<MapDifficulty> l_Difficulties =
                l_Version.GetDifficultiesPerBeatmapCharacteristicSOSerializedName(p_Characteristic);
            if (l_Difficulties.Count == 0)
                return false;

            /// Display mode
            if (!Levels.TryGetBeatmapCharacteristicSOBySerializedName(p_Characteristic,
                                                                      out BeatmapCharacteristicSO
                                                                          l_CharacteristicDetails))
            {
                ChatPlexSDK.Logger.Error(
                    $"[CP_SDK_BS.UI][LevelDetail.FromBeatSaver1] Characteristic \"{p_Characteristic}\" not found in song core");
                return false;
            }

            Characteristic = new IconSegmentedControl.DataItem(l_CharacteristicDetails.icon,
                                                               Localization.Get(
                                                                   l_CharacteristicDetails.descriptionLocalizationKey));
            p_CharacteristicSO = l_CharacteristicDetails;

            /// Select difficulty
            MapDifficulty l_SelectedDifficulty = null;

            foreach (MapDifficulty l_Current in l_Difficulties)
            {
                if (l_Current.difficulty.ToLower() != p_DifficultyRaw.ToLower())
                    continue;

                l_SelectedDifficulty = l_Current;
                break;
            }

            if (l_SelectedDifficulty == null)
                return false;

            /// Display difficulty
            Difficulty = Levels.BeatmapDifficultySerializedNameToDifficultyName(p_DifficultyRaw);

            /// Display informations
            Name           = p_BeatMap.metadata.songName;
            AuthorNameText = "Mapped by <b><u>" + p_BeatMap.metadata.levelAuthorName + "</b></u>";
            Cover          = p_Cover ?? Levels.GetDefaultPackCover();
            Time           = p_BeatMap.metadata.duration;
            BPM            = p_BeatMap.metadata.bpm;
            NPS            = l_SelectedDifficulty.nps;
            NJS            = (int)l_SelectedDifficulty.njs;
            Offset         = l_SelectedDifficulty.offset;
            Notes          = l_SelectedDifficulty.notes;
            Obstacles      = l_SelectedDifficulty.obstacles;
            Bombs          = l_SelectedDifficulty.bombs;

            return true;
        }

        /// <summary>
        /// Set from BeatSaver
        /// </summary>
        /// <param name="p_BeatMap">BeatMap</param>
        /// <param name="p_Cover">Cover texture</param>
        /// <returns></returns>
        public bool FromBeatSaver(MapDetail p_BeatMap, Sprite p_Cover)
        {
            Reset();

            if (p_BeatMap == null)
            {
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.UI][LevelDetail.FromBeatSaver2] Null Beatmap provided!");
                return false;
            }

            MapVersion l_Version = p_BeatMap.SelectMapVersion();
            if (l_Version == null)
            {
                ChatPlexSDK.Logger.Error("[CP_SDK_BS.UI][LevelDetail.FromBeatSaver2] Invalid version!");
                return false;
            }

            /// Display modes
            var l_Characteristics = new List<IconSegmentedControl.DataItem>();
            foreach (string l_Current in l_Version.GetBeatmapCharacteristicSOSerializedNamesInOrder())
            {
                if (Levels.TryGetBeatmapCharacteristicSOBySerializedName(
                        l_Current, out BeatmapCharacteristicSO l_BeatmapCharacteristicSO))
                {
                    m_DisplayedCharacteristics.Add(l_BeatmapCharacteristicSO);
                    l_Characteristics.Add(new IconSegmentedControl.DataItem(
                                              l_BeatmapCharacteristicSO.icon,
                                              Localization.Get(l_BeatmapCharacteristicSO.descriptionLocalizationKey)));
                }
            }

            if (l_Characteristics.Count == 0)
            {
                ChatPlexSDK.Logger.Error(
                    $"[CP_SDK_BS.UI][LevelDetail.FromBeatSaver2] No valid characteristics found for map \"{p_BeatMap.id}\"!");
                return false;
            }

            /// Store beatmap
            m_BeatMap = p_BeatMap;

            m_SongCharacteristicSegmentedControl.SetDataNoHoverHint(l_Characteristics.ToArray());
            m_SongCharacteristicSegmentedControl.SelectCellWithNumber(0);
            OnCharacteristicChanged(null, 0);

            /// Display informations
            Name           = p_BeatMap.metadata.songName;
            AuthorNameText = "Mapped by <b><u>" + p_BeatMap.metadata.levelAuthorName + "</b></u>";
            Cover          = p_Cover ?? Levels.GetDefaultPackCover();
            BPM            = p_BeatMap.metadata.bpm;

            return true;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Set favorite toggle enabled
        /// </summary>
        /// <param name="p_Value"></param>
        public void SetFavoriteToggleEnabled(bool p_Value) => m_FavoriteToggle.SetActive(p_Value);

        /// <summary>
        /// Set favorite toggle images
        /// </summary>
        /// <param name="p_Default">Default image</param>
        /// <param name="p_Enabled">Enable image</param>
        public void SetFavoriteToggleImage(Sprite p_Default, Sprite p_Enabled)
        {
            var l_IVDefault = m_FavoriteToggle.transform.GetChild(0).GetComponent<ImageView>();
            var l_IVMarked  = m_FavoriteToggle.transform.GetChild(1).GetComponent<ImageView>();

            l_IVDefault.sprite = p_Default;
            l_IVMarked.sprite  = p_Enabled;
        }

        /// <summary>
        /// Set favorite toggle hover hint
        /// </summary>
        /// <param name="p_Hint">New hint</param>
        public void SetFavoriteToggleHoverHint(string p_Hint)
        {
            var l_HoverHint = m_FavoriteToggle.GetComponent<HoverHint>();
            if (l_HoverHint == null || !l_HoverHint)
            {
                l_HoverHint = m_FavoriteToggle.AddComponent<HoverHint>();
                l_HoverHint.SetField("_hoverHintController",
                                     Resources.FindObjectsOfTypeAll<HoverHintController>().First());
            }

            l_HoverHint.text = p_Hint;
        }

        /// <summary>
        /// Set favorite toggle value
        /// </summary>
        /// <param name="p_Value">New value</param>
        public void SetFavoriteToggleValue(bool p_Value)
            => m_FavoriteToggle.GetComponent<ToggleWithCallbacks>().isOn = p_Value;

        /// <summary>
        /// Set favorite toggle callback
        /// </summary>
        /// <param name="p_Action">New callback</param>
        public void SetFavoriteToggleCallback(Action p_Action)
        {
            m_FavoriteToggle.GetComponent<ToggleWithCallbacks>().stateDidChangeEvent += x =>
            {
                if (x == ToggleWithCallbacks.SelectionState.Pressed)
                    p_Action();
            };
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Reverse button order
        /// </summary>
        public void ReverseButtonsOrder() => m_SecondaryButton.transform.SetAsLastSibling();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Set button enabled state
        /// </summary>
        /// <param name="p_Value">New value</param>
        public void SetSecondaryButtonEnabled(bool p_Value) => m_SecondaryButton.gameObject.SetActive(p_Value);

        /// <summary>
        /// Set button enabled state
        /// </summary>
        /// <param name="p_Value">New value</param>
        public void SetPrimaryButtonEnabled(bool p_Value) => m_PrimaryButton.gameObject.SetActive(p_Value);

        /// <summary>
        /// Set button enabled interactable
        /// </summary>
        /// <param name="p_Value">New value</param>
        public void SetPracticeButtonInteractable(bool p_Value) => m_SecondaryButton.SetInteractable(p_Value);

        /// <summary>
        /// Set button enabled interactable
        /// </summary>
        /// <param name="p_Value">New value</param>
        public void SetPrimaryButtonInteractable(bool p_Value) => m_PrimaryButton.SetInteractable(p_Value);

        /// <summary>
        /// Set button text
        /// </summary>
        /// <param name="p_Value">New value</param>
        public void SetSecondaryButtonText(string p_Value) => m_SecondaryButton.SetText(p_Value);

        /// <summary>
        /// Set button text
        /// </summary>
        /// <param name="p_Value">New value</param>
        public void SetPrimaryButtonText(string p_Value) => m_PrimaryButton.SetText(p_Value);

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// When the characteristic changed
        /// </summary>
        /// <param name="segmentControl">Control instance</param>
        /// <param name="index">New selected index</param>
        private void OnCharacteristicChanged(SegmentedControl segmentControl, int index)
        {
            if (index < 0 || index >= m_DisplayedCharacteristics.Count)
                return;

            SelectedBeatmapCharacteristicSO = m_DisplayedCharacteristics[index];

            string[] l_Difficulties;
            if (m_LocalBeatMap != null)
            {
                BeatmapCharacteristic l_Characteristic = SelectedBeatmapCharacteristicSO.AsEnum();
                m_LocalDifficulties = m_LocalBeatMap.GetBeatmapKeys()
                    .Where(x => x.gameplayType == GameplayType.BeatSaber && x.characteristic == l_Characteristic
                                                                         && (!m_LimitedBeatmapDifficulty.HasValue ||
                                                                             x.difficulty == m_LimitedBeatmapDifficulty
                                                                                 .Value))
                    .ToArray();

                l_Difficulties = m_LocalDifficulties
                    .Select(x => Levels.BeatmapDifficultySerializedNameToDifficultyName(x.difficulty.SerializedName()))
                    .ToArray();
            }
            else if (m_BeatMap != null)
            {
                l_Difficulties = m_BeatMap.SelectMapVersion()
                    .GetDifficultiesPerBeatmapCharacteristicSOSerializedName(
                        SelectedBeatmapCharacteristicSO.serializedName)
                    .Select(x => Levels.BeatmapDifficultySerializedNameToDifficultyName(x.difficulty))
                    .ToArray();
            }
            else
                return;

            m_SongDiffSegmentedControl.SetTexts(l_Difficulties);
            if (l_Difficulties.Length > 0)
                m_SongDiffSegmentedControl.SelectCellWithNumber(l_Difficulties.Length - 1);

            OnDifficultyChanged(null, l_Difficulties.Length - 1);
        }

        /// <summary>
        /// When the difficulty is changed
        /// </summary>
        /// <param name="p_SegmentControl">Control instance</param>
        /// <param name="p_Index">New selected index</param>
        private void OnDifficultyChanged(SegmentedControl p_SegmentControl, int p_Index)
        {
            ++m_SelectionVersion;
            if (SelectedBeatmapCharacteristicSO == null)
                return;

            if (m_LocalBeatMap != null)
            {
                if (p_Index < 0 || p_Index >= m_LocalDifficulties.Length)
                {
                    ClearDifficultyStats();
                    return;
                }

                BeatmapKey       l_BeatmapKey        = m_LocalDifficulties[p_Index];
                BeatmapBasicData l_DifficultyBeatmap = m_LocalBeatMap.GetDifficultyBeatmapData(in l_BeatmapKey);
                if (l_DifficultyBeatmap == null)
                {
                    ClearDifficultyStats();
                    return;
                }

                SelectedBeatmapDifficulty = l_BeatmapKey.difficulty;

                Time = m_LocalBeatMap.songDuration;
                NPS = m_LocalBeatMap.songDuration > 0
                    ? l_DifficultyBeatmap.notesCount / m_LocalBeatMap.songDuration
                    : -1f;
                NJS       = (int)l_DifficultyBeatmap.noteJumpMovementSpeed;
                Offset    = l_DifficultyBeatmap.noteJumpStartBeatOffset;
                Notes     = l_DifficultyBeatmap.notesCount;
                Obstacles = l_DifficultyBeatmap.obstaclesCount;
                Bombs     = l_DifficultyBeatmap.bombsCount;

                _ = RefreshDifficultyStats(m_LocalBeatMap, l_BeatmapKey, m_SelectionVersion);

                if (OnActiveDifficultyChanged != null)
                    OnActiveDifficultyChanged.Invoke(l_BeatmapKey);
            }
            else if (m_BeatMap != null)
            {
                MapVersion l_Version = m_BeatMap.SelectMapVersion();
                List<MapDifficulty> l_Difficulties =
                    l_Version.GetDifficultiesPerBeatmapCharacteristicSOSerializedName(
                        SelectedBeatmapCharacteristicSO.serializedName);
                if (p_Index < 0 || p_Index >= l_Difficulties.Count)
                {
                    ClearDifficultyStats();
                    return;
                }

                MapDifficulty l_SelectedBeatmapCharacteristicDifficulty = l_Difficulties.ElementAt(p_Index);
                SelectedBeatmapDifficulty =
                    Levels.BeatmapDifficultySerializedNameToBeatmapDifficulty(
                        l_SelectedBeatmapCharacteristicDifficulty.difficulty);

                /// Display informations
                Time      = m_BeatMap.metadata.duration;
                NPS       = l_SelectedBeatmapCharacteristicDifficulty.nps;
                NJS       = (int)l_SelectedBeatmapCharacteristicDifficulty.njs;
                Offset    = l_SelectedBeatmapCharacteristicDifficulty.offset;
                Notes     = l_SelectedBeatmapCharacteristicDifficulty.notes;
                Obstacles = l_SelectedBeatmapCharacteristicDifficulty.obstacles;
                Bombs     = l_SelectedBeatmapCharacteristicDifficulty.bombs;

                if (OnActiveDifficultyChanged != null &&
                    Levels.TryGetLevelIDFromHash(l_Version.hash, out string l_LevelID))
                    OnActiveDifficultyChanged.Invoke(new BeatmapKey(l_LevelID, GameplayType.BeatSaber,
                                                                    SelectedBeatmapCharacteristicSO.AsEnum(),
                                                                    SelectedBeatmapDifficulty));
            }
        }

        /// <summary>
        /// Refresh difficulty stats from game data
        /// </summary>
        /// <param name="p_Level">Level for which to refresh stats</param>
        /// <param name="p_Key">Key for the beatmap</param>
        /// <param name="p_SelectionVersion">Selected version of the beatmap</param>
        private async Task RefreshDifficultyStats(BeatmapLevel p_Level, BeatmapKey p_Key, int p_SelectionVersion)
        {
            try
            {
                IBeatmapLevelData l_Data = null;
                await Levels.LoadBeatmapLevelDataByLevelID(p_Level.levelID, (_, data) => l_Data = data);
                if (l_Data == null || !m_GameObject || p_SelectionVersion != m_SelectionVersion)
                    return;

                BeatmapDataLoader l_Loader = Resources.FindObjectsOfTypeAll<StandardLevelDetailView>()
                    .FirstOrDefault(x => x._beatmapDataLoader != null)?._beatmapDataLoader;
                if (l_Loader == null)
                    return;

                BeatmapDataBasicInfo l_Info = await l_Loader.LoadBasicBeatmapDataAsync(l_Data, p_Key);
                if (l_Info == null || !m_GameObject || p_SelectionVersion != m_SelectionVersion)
                    return;

                NPS       = p_Level.songDuration > 0 ? l_Info.cuttableNotesCount / p_Level.songDuration : -1f;
                Notes     = l_Info.cuttableNotesCount;
                Obstacles = l_Info.obstaclesCount;
                Bombs     = l_Info.bombsCount;
            }
            catch (OperationCanceledException)
            {
                // A newer selection cancelled the pending level load.
            }
            catch (Exception l_Exception)
            {
                ChatPlexSDK.Logger.Error(l_Exception);
            }
        }

        /// <summary>
        /// Secondary button on click
        /// </summary>
        private void OnSecondaryButtonClicked()
            => OnSecondaryButton?.Invoke();

        /// <summary>
        /// Primary button on click
        /// </summary>
        private void OnPrimaryButtonClicked()
            => OnPrimaryButton?.Invoke();
    }
}
