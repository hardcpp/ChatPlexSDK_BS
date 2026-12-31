using System.Linq;
using HMUI;
using IPA.Utilities;
using UnityEngine;
using Zenject;

namespace CP_SDK_BS.UI
{
    /// <summary>
    /// Text segmented control
    /// </summary>
    public static class HMUITextSegmentedControl
    {
        private static TextSegmentedControl m_Template;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// When the game is reloaded
        /// </summary>
        public static void OnGameSoftReload() => m_Template = null;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Create text segmented control
        /// </summary>
        /// <param name="p_Parent">Parent game object transform</param>
        /// <param name="p_HideCellBackground">Should hide cell background</param>
        /// <param name="p_Texts">Texts</param>
        /// <returns>GameObject</returns>
        public static TextSegmentedControl Create(
            RectTransform p_Parent,
            bool          p_HideCellBackground,
            string[]      p_Texts = null)
        {
            if (!m_Template)
                m_Template = Resources.FindObjectsOfTypeAll<TextSegmentedControl>()
                    .First(x => x.name == "BeatmapDifficultySegmentedControl" && x._container != null);

            TextSegmentedControl l_Control = GameObject.Instantiate(m_Template, p_Parent, false);
            l_Control.name = "BSPTextSegmentedControl";
            l_Control.SetField<SegmentedControl, DiContainer>("_container", m_Template._container);
            l_Control._hideCellBackground = p_HideCellBackground;

            var l_RectTransform = l_Control.transform as RectTransform;
            l_RectTransform.anchorMin        = Vector2.one * 0.5f;
            l_RectTransform.anchorMax        = Vector2.one * 0.5f;
            l_RectTransform.anchoredPosition = Vector2.zero;
            l_RectTransform.pivot            = Vector2.one * 0.5f;

            foreach (Transform l_Transform in l_Control.transform)
                GameObject.Destroy(l_Transform.gameObject);

            GameObject.Destroy(l_Control.GetComponent<BeatmapDifficultySegmentedControlController>());

            l_Control.SetTexts(p_Texts != null ? p_Texts : new[] { "Tab" });

            return l_Control;
        }
    }
}
