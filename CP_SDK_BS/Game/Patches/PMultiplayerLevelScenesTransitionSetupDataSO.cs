using HarmonyLib;

namespace CP_SDK_BS.Game.Patches
{
    /// <summary>
    /// Level data finder
    /// </summary>
    [HarmonyPatch(typeof(MenuTransitionsHelper))]
    [HarmonyPatch(nameof(MenuTransitionsHelper.StartMultiplayerLevel))]
    public class PMultiplayerLevelScenesTransitionSetupDataSO
    {
        /// <summary>
        /// Level data cache
        /// </summary>
        private static LevelData m_LevelData;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Postfix
        /// </summary>
        internal static void Postfix(MenuTransitionsHelper __instance)
        {
            var l_LevelData = new LevelData
            {
                Type = LevelType.Multiplayer,
                Data = __instance._multiplayerLevelScenesTransitionSetupData.gameplayCoreSceneSetupData
            };

            Logic.FireLevelStarted(l_LevelData);

            m_LevelData = l_LevelData;

            __instance._multiplayerLevelScenesTransitionSetupData.didFinishEvent -= OnDidFinishEvent;
            __instance._multiplayerLevelScenesTransitionSetupData.didFinishEvent += OnDidFinishEvent;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Restore the level data (Fix for the new restart mechanic)
        /// </summary>
        /// <param name="p_LevelData">Level data to restore</param>
        internal static void RestoreLevelData(LevelData p_LevelData)
            => m_LevelData = p_LevelData;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On level finish
        /// </summary>
        /// <param name="p_Transition">Transition data</param>
        /// <param name="p_MultiplayerResultsData">Multiplayer results</param>
        private static void OnDidFinishEvent(
            MultiplayerLevelScenesTransitionSetupData p_Transition,
            MultiplayerResultsData                    p_MultiplayerResultsData)
        {
            if (m_LevelData == null)
                return;

            Logic.FireLevelEnded(
                new LevelCompletionData
                {
                    Type = LevelType.Multiplayer,
                    Data = m_LevelData.Data,
                    Results = p_MultiplayerResultsData?.localPlayerResultData?.multiplayerLevelCompletionResults
                        ?.levelCompletionResults
                }
            );
            m_LevelData = null;
        }
    }
}
