using HarmonyLib;

namespace CP_SDK_BS.Game.Patches
{
    /// <summary>
    /// Level data finder
    /// </summary>
    [HarmonyPatch(typeof(MenuTransitionsHelper))]
    [HarmonyPatch(nameof(MenuTransitionsHelper.StartStandardLevel))]
    public class PStandardLevelScenesTransitionSetupDataSO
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
            m_LevelData = new LevelData
            {
                Type = LevelType.Solo,
                Data = __instance._standardLevelScenesTransitionSetupData.gameplayCoreSceneSetupData
            };

            Logic.FireLevelStarted(m_LevelData);

            __instance._standardLevelScenesTransitionSetupData.didFinishEvent -= OnDidFinishEvent;
            __instance._standardLevelScenesTransitionSetupData.didFinishEvent += OnDidFinishEvent;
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
        /// <param name="p_LevelCompletionResult">Completion result</param>
        private static void OnDidFinishEvent(
            StandardLevelScenesTransitionSetupData p_Transition,
            LevelCompletionResults                 p_LevelCompletionResult)
        {
            if (m_LevelData == null)
                return;

            Logic.FireLevelEnded(new LevelCompletionData
            {
                Type    = LevelType.Solo,
                Data    = m_LevelData.Data,
                Results = p_LevelCompletionResult
            });
            m_LevelData = null;
        }
    }
}
