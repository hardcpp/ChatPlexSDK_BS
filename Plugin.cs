using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BeatSaberMarkupLanguage.MenuButtons;
using CP_SDK_BS.Game;
using CP_SDK_BS.UI;
using CP_SDK_BS.UI.DefaultFactoriesOverrides;
using CP_SDK;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.Logging;
using CP_SDK.UI;
using CP_SDK.Unity;
using HarmonyLib;
using HMUI;
using IPA;
using IPA.Loader;
using IPA.Utilities;
using TMPro;
using UnityEngine;
using VRUIControls;
using Logger = IPA.Logging.Logger;
using Screen = HMUI.Screen;
using ScreenSystem = HMUI.ScreenSystem;
using Version = Hive.Versioning.Version;

namespace ChatPlexSDK_BS
{
    /// <summary>
    /// Main plugin class
    /// </summary>
    [Plugin(RuntimeOptions.SingleStartInit)]
    public class Plugin
    {
        internal static Version Version   => PluginManager.GetPluginFromId("ChatPlexSDK_BS").HVersion;
        internal static string  HarmonyID => "com.github.hardcpp.chatplexsdk_bs";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private static Harmony             m_Harmony;
        private static BasicUIAudioManager m_BasicUIAudioManager;
        private static Material            m_UINoGlowMaterial;
        private static VRGraphicRaycaster  m_VRGraphicRaycasterCache;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private          ScreenSystem     m_HMUIScreenSystem;
        private readonly List<GameObject> m_HMUIDeactivatedScreens = new List<GameObject>();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Called when the plugin is first loaded by IPA (either when the game starts or when the plugin is enabled if it starts
        /// disabled).
        /// </summary>
        /// <param name="p_Logger">Logger instance</param>
        [Init]
        public Plugin(Logger p_Logger)
        {
            ChatPlexSDK.Configure(
                new IPALogger(p_Logger),
                "BeatSaber",
                "./",
                ERenderPipeline.BuiltIn
            );
            ChatPlexSDK.OnAssemblyLoaded();

            Service.Discrete_OnTextMessageReceived += Service_Discrete_OnTextMessageReceived;

            FontManager.Setup(p_Input =>
            {
                TMP_FontAsset l_MainFont = Resources.FindObjectsOfTypeAll<TMP_FontAsset>()
                    .FirstOrDefault(t => t.name == "Teko-Medium SDF");
                if (l_MainFont && p_Input)
                {
                    p_Input.material.shader = l_MainFont.material.shader;
                    p_Input.material.SetColor("_FaceColor", p_Input.material.GetColor("_FaceColor"));
                    p_Input.material.EnableKeyword("CURVED");
                    p_Input.material.EnableKeyword("UNITY_UI_CLIP_RECT");
                }

                return p_Input;
            });

            PatchUI();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////


        [OnStart]
        public void OnApplicationStart()
        {
            ChatPlexSDK.OnUnityReady();

            try
            {
                ChatPlexSDK.Logger.Debug("Applying Harmony patches.");

                /// Setup harmony
                m_Harmony = new Harmony(HarmonyID);
                m_Harmony.PatchAll(Assembly.GetExecutingAssembly());

                ChatPlexSDK.Logger.Debug("Init helpers.");
                BeatMapsClient.Init();
                Logic.Init();

                ChatPlexSDK.InitModules();

                /// Register mod button
                if (ChatPlexSDK.GetModules().Any(x => x.Type == EIModuleBaseType.Integrated))
                {
                    CP_SDK.UI.FlowCoordinators.MainFlowCoordinator.OverrideTitle("BeatSaberPlus");

                    ChatPlexSDK.Logger.Debug("Adding menu button.");

                    Logic.OnMenuSceneLoaded += Logic_OnMenuSceneLoaded;
                }
            }
            catch (Exception exception)
            {
                ChatPlexSDK.Logger.Error("[ChatPlexSDK_BS][Plugin.OnEnable] Error:");
                ChatPlexSDK.Logger.Error(exception);
            }
        }

        [OnExit]
        public void OnApplicationQuit()
        {
            try
            {
                ChatPlexSDK.StopModules();
                ChatPlexSDK.OnUnityExit();
                ChatPlexSDK.OnAssemblyExit();

                m_Harmony.UnpatchSelf();
            }
            catch (Exception exception)
            {
                ChatPlexSDK.Logger.Error("[ChatPlexSDK_BS][Plugin.OnEnable] Error:");
                ChatPlexSDK.Logger.Error(exception);
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On menu scene loaded
        /// </summary>
        private void Logic_OnMenuSceneLoaded()
            => MenuButtons.Instance.RegisterButton(new MenuButton("BeatSaber+", "Feel good!", OnModButtonPressed));

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// When the mod button is pressed
        /// </summary>
        private void OnModButtonPressed()
            => CP_SDK.UI.FlowCoordinators.MainFlowCoordinator.Instance().Present(true);

        /// <summary>
        /// On text message received
        /// </summary>
        /// <param name="p_Service">Source service</param>
        /// <param name="p_Message">Message</param>
        private void Service_Discrete_OnTextMessageReceived(IChatService p_Service, IChatMessage p_Message)
        {
            if (p_Message.Message.Length > 2 && p_Message.Message[0] == '!')
            {
                string l_LMessage = p_Message.Message.ToLower();

                if (l_LMessage.StartsWith("!bsplusversion"))
                {
                    p_Service.SendTextMessage(p_Message.Channel,
                                              $"! @{p_Message.Sender.DisplayName} The current BS+ version is "
                                            + $"{Version.Major}.{Version.Minor}.{Version.Patch}!"
                                            + " The game version is "
                                            + $"{Application.version}");
                }
                else if (l_LMessage.StartsWith("!bsprofile"))
                {
                    string l_Message = $"! @{p_Message.Sender.DisplayName} You can find the streamer's ";

                    if (PluginManager.GetPluginFromId("ScoreSaber") != null)
                        l_Message +=
                            $" ScoreSaber Profile at https://scoresaber.com/u/{UserPlatform.GetUserID() ?? "unk"} ";

                    if (PluginManager.GetPluginFromId("BeatLeader") != null)
                        l_Message +=
                            $" BeatLeader Profile at https://www.beatleader.xyz/u/{UserPlatform.GetUserID() ?? "unk"} ";

                    p_Service.SendTextMessage(p_Message.Channel, l_Message);
                }
                /*else if (l_LMessage.StartsWith("!score") && CP_SDK.ChatPlexSDK.ActiveGenericScene == CP_SDK.EGenericScene.Menu)
                {
                    var l_LevelCompletionData = SDK.Game.Logic.LevelCompletionData;
                    if (l_LevelCompletionData != null)
                    {
                        var l_MaxMultiplied     = l_LevelCompletionData.MaxMultipliedScore;
                        var l_MultipliedScore   = l_LevelCompletionData.Results.multipliedScore;
                        var l_Percentage        = SDK.Game.Levels.GetScorePercentage(l_MaxMultiplied, l_MultipliedScore);

                        p_Service.SendTextMessage(
                            p_Message.Channel,
                            $"! Acc: {(l_Percentage * 100):F2}"
                        );
                    }
                }*/
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Patch UI system
        /// </summary>
        private void PatchUI()
        {
            UISystem.FloatingPanelFactory = new BS_FloatingPanelFactory();

            UISystem.UILayer = LayerMask.NameToLayer("UI");

            UISystem.Override_UnityComponent_Image           = typeof(ImageView);
            UISystem.Override_UnityComponent_TextMeshProUGUI = typeof(CurvedTextMeshPro);

            UISystem.Override_GetUIMaterial = () =>
            {
                if (m_UINoGlowMaterial == null)
                {
                    m_UINoGlowMaterial = Resources.FindObjectsOfTypeAll<Material>().Where(x => x.name == "UINoGlow")
                        .FirstOrDefault();

                    if (m_UINoGlowMaterial != null)
                    {
                        m_UINoGlowMaterial      =  Material.Instantiate(m_UINoGlowMaterial);
                        m_UINoGlowMaterial.name += " (CP_SDK Clone)";
                    }
                }

                return m_UINoGlowMaterial;
            };
            UISystem.Override_OnClick = p_MonoBehavior =>
            {
                if (!m_BasicUIAudioManager || ChatPlexSDK.ActiveGenericScene != EGenericScene.Menu)
                    m_BasicUIAudioManager = Resources.FindObjectsOfTypeAll<BasicUIAudioManager>().FirstOrDefault();

                m_BasicUIAudioManager?.HandleButtonClickEvent();
            };

            UISystem.OnScreenCreated = x =>
            {
                if (x.GetComponent<VRGraphicRaycaster>())
                    return;

                if (!m_VRGraphicRaycasterCache)
                    m_VRGraphicRaycasterCache = Resources.FindObjectsOfTypeAll<VRGraphicRaycaster>()
                        .FirstOrDefault(y => y._physicsRaycaster != null);

                if (m_VRGraphicRaycasterCache)
                    x.gameObject.AddComponent<VRGraphicRaycaster>()
                        .SetField("_physicsRaycaster", m_VRGraphicRaycasterCache._physicsRaycaster);
            };

            ////////////////////////////////////////////////////////////////////////////
            ////////////////////////////////////////////////////////////////////////////

            CP_SDK.UI.ScreenSystem.OnCreated += () =>
            {
                var l_Instance = CP_SDK.UI.ScreenSystem.Instance;
                l_Instance.LeftScreen.SetTransformDirect(new Vector3(-2.47f, 0.00f,  -1.30f),
                                                         new Vector3(0.0f,   -55.0f, 0.0f));
                l_Instance.LeftScreen.SetRadius(140.0f);

                l_Instance.TopScreen.SetRadius(140.0f);
                l_Instance.MainScreen.SetRadius(140.0f);

                l_Instance.RightScreen.SetTransformDirect(new Vector3(2.47f, 0.00f, -1.30f),
                                                          new Vector3(0.0f,  55.0f, 0.0f));
                l_Instance.RightScreen.SetRadius(140.0f);
            };
            CP_SDK.UI.ScreenSystem.OnPresent += ScreenSystem_OnPresent;
            CP_SDK.UI.ScreenSystem.OnDismiss += ScreenSystem_OnDismiss;

            ////////////////////////////////////////////////////////////////////////////
            ////////////////////////////////////////////////////////////////////////////

            /// Fix Shader on menu reload
            Logic.OnMenuSceneLoaded += () =>
            {
                if (!m_UINoGlowMaterial)
                    return;

                Material l_OriginalMaterial = Resources.FindObjectsOfTypeAll<Material>()
                    .Where(x => x.name == "UINoGlow").FirstOrDefault();
                if (!l_OriginalMaterial)
                    return;

                m_UINoGlowMaterial.shader = l_OriginalMaterial.shader;
            };
        }

        /// <summary>
        /// Screen system on present
        /// </summary>
        private void ScreenSystem_OnPresent()
        {
            void DeactivateScreenSafe(Screen p_HMUIScreen)
            {
                if (!p_HMUIScreen.gameObject.activeSelf)
                    return;

                m_HMUIDeactivatedScreens.Add(p_HMUIScreen.gameObject);
                p_HMUIScreen.gameObject.SetActive(false);
            }

            if (m_HMUIScreenSystem == null || !m_HMUIScreenSystem)
            {
                m_HMUIDeactivatedScreens.Clear();
                m_HMUIScreenSystem = HMUIUIUtils.GameHMUIScreenSystem;
            }

            if (!m_HMUIScreenSystem)
                return;

            m_HMUIDeactivatedScreens.Clear();
            DeactivateScreenSafe(m_HMUIScreenSystem.leftScreen);
            DeactivateScreenSafe(m_HMUIScreenSystem.mainScreen);
            DeactivateScreenSafe(m_HMUIScreenSystem.rightScreen);
            DeactivateScreenSafe(m_HMUIScreenSystem.bottomScreen);
            DeactivateScreenSafe(m_HMUIScreenSystem.topScreen);

            CP_SDK.UI.ScreenSystem.Instance.transform.localScale = m_HMUIScreenSystem.transform.localScale;
        }

        /// <summary>
        /// Screen system on dismiss
        /// </summary>
        private void ScreenSystem_OnDismiss()
        {
            for (int l_I = 0; l_I < m_HMUIDeactivatedScreens.Count; ++l_I)
                m_HMUIDeactivatedScreens[l_I].SetActive(true);

            m_HMUIDeactivatedScreens.Clear();
        }
    }
}
