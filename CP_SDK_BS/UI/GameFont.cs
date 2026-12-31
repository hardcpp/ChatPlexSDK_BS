using System.Linq;
using CP_SDK;
using TMPro;
using UnityEngine;

namespace CP_SDK_BS.UI
{
    /// <summary>
    /// Helpers for game font
    /// </summary>
    public static class GameFont
    {
        private static TMP_FontAsset m_BaseGameFont;
        private static Material      m_BaseGameFontSharedMaterial;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get main game font
        /// </summary>
        /// <returns></returns>
        public static TMP_FontAsset GetGameFont()
        {
            if (m_BaseGameFont || ChatPlexSDK.ActiveGenericScene != EGenericScene.Menu)
                return m_BaseGameFont;

            m_BaseGameFont = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().Where(t => t.name == "Teko-Medium SDF")
                .FirstOrDefault();
            return m_BaseGameFont;
        }

        /// <summary>
        /// Get main game font curved material
        /// </summary>
        /// <returns></returns>
        public static Material GetGameFontSharedMaterial()
        {
            if (m_BaseGameFontSharedMaterial || ChatPlexSDK.ActiveGenericScene != EGenericScene.Menu)
                return m_BaseGameFontSharedMaterial;

            m_BaseGameFontSharedMaterial = Material.Instantiate(
                Resources.FindObjectsOfTypeAll<Material>().Where(t => t.name == "Teko-Medium SDF Curved Softer")
                    .Last());
            return m_BaseGameFontSharedMaterial;
        }
    }
}
