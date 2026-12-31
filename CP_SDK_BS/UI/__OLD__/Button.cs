using System;
using System.Linq;
using BeatSaberMarkupLanguage.Tags;
using HMUI;
using IPA.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CP_SDK_BS.UI
{
    /// <summary>
    /// Button helper class
    /// </summary>
    public class Button
    {
        /// <summary>
        /// Button creator
        /// </summary>
        private static ButtonTag m_ButtonCreator;

        /// <summary>
        /// Button creator
        /// </summary>
        private static PrimaryButtonTag m_PrimaryButtonCreator;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Create a button
        /// </summary>
        /// <param name="p_Parent">Parent transform</param>
        /// <param name="p_Text">Button caption</param>
        /// <param name="p_Action">Button callback</param>
        /// <param name="p_HoverHint">Hover hint text</param>
        /// <param name="p_PreferedWidth">Prefered width</param>
        /// <param name="p_PreferedHeight">Prefered height</param>
        public static UnityEngine.UI.Button Create(
            Transform p_Parent,
            string    p_Text,
            Action    p_Action,
            string    p_HoverHint      = null,
            float?    p_PreferedWidth  = null,
            float?    p_PreferedHeight = null)
        {
            if (m_ButtonCreator == null)
                m_ButtonCreator = new ButtonTag();

            GameObject l_ButtonObject = m_ButtonCreator.CreateObject(p_Parent);
            l_ButtonObject.SetActive(false);

            l_ButtonObject.GetComponentInChildren<TextMeshProUGUI>().text = p_Text;

            var l_Button = l_ButtonObject.GetComponent<UnityEngine.UI.Button>();
            l_Button.onClick.RemoveAllListeners();
            l_Button.onClick.AddListener(() => p_Action());

            if (p_PreferedWidth.HasValue)
                l_ButtonObject.GetComponent<LayoutElement>().preferredWidth = p_PreferedWidth.Value;
            if (p_PreferedHeight.HasValue)
                l_ButtonObject.GetComponent<LayoutElement>().preferredHeight = p_PreferedHeight.Value;

            if (!string.IsNullOrEmpty(p_HoverHint))
            {
                HoverHint l_HoverHint = l_ButtonObject.GetComponent<HoverHint>() ??
                                        l_ButtonObject.AddComponent<HoverHint>();
                l_HoverHint.text = p_HoverHint;
                l_HoverHint.SetField("_hoverHintController",
                                     Resources.FindObjectsOfTypeAll<HoverHintController>().First());
            }

            l_ButtonObject.SetActive(true);
            return l_ButtonObject.GetComponent<UnityEngine.UI.Button>();
        }

        /// <summary>
        /// Create a primary button
        /// </summary>
        /// <param name="p_Parent">Parent transform</param>
        /// <param name="p_Text">Button caption</param>
        /// <param name="p_Action">Button callback</param>
        /// <param name="p_HoverHint">Hover hint text</param>
        /// <param name="p_PreferedWidth">Prefered width</param>
        /// <param name="p_PreferedHeight">Prefered height</param>
        public static UnityEngine.UI.Button CreatePrimary(
            Transform p_Parent,
            string    p_Text,
            Action    p_Action,
            string    p_HoverHint      = null,
            float?    p_PreferedWidth  = null,
            float?    p_PreferedHeight = null)
        {
            if (m_PrimaryButtonCreator == null)
                m_PrimaryButtonCreator = new PrimaryButtonTag();

            GameObject l_ButtonObject = m_PrimaryButtonCreator.CreateObject(p_Parent);
            l_ButtonObject.SetActive(false);

            l_ButtonObject.GetComponentInChildren<TextMeshProUGUI>().text = p_Text;

            var l_Button = l_ButtonObject.GetComponent<UnityEngine.UI.Button>();
            l_Button.onClick.RemoveAllListeners();
            l_Button.onClick.AddListener(() => p_Action());

            if (p_PreferedWidth.HasValue)
                l_ButtonObject.GetComponent<LayoutElement>().preferredWidth = p_PreferedWidth.Value;
            if (p_PreferedHeight.HasValue)
                l_ButtonObject.GetComponent<LayoutElement>().preferredHeight = p_PreferedHeight.Value;

            if (!string.IsNullOrEmpty(p_HoverHint))
            {
                HoverHint l_HoverHint = l_ButtonObject.GetComponent<HoverHint>() ??
                                        l_ButtonObject.AddComponent<HoverHint>();
                l_HoverHint.text = p_HoverHint;
                l_HoverHint.SetField("_hoverHintController",
                                     Resources.FindObjectsOfTypeAll<HoverHintController>().First());
            }

            l_ButtonObject.SetActive(true);
            return l_ButtonObject.GetComponent<UnityEngine.UI.Button>();
        }
    }
}
