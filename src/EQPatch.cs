using HarmonyLib;

namespace ADOFAIEqualizer
{
    [HarmonyPatch(typeof(scrConductor), nameof(scrConductor.Start))]
    internal static class ConductorStartPatch
    {
        private static void Postfix(scrConductor __instance)
        {
            // Start assigns song and song2 from the conductor's audio sources.
            EQController.Attach(__instance.song, __instance.song2, __instance.song3);
        }
    }

    [HarmonyPatch(typeof(PreviewSongPlayer), nameof(PreviewSongPlayer.Play))]
    internal static class PreviewSongPatch
    {
        private static void Prefix(PreviewSongPlayer __instance)
        {
            EQController.Attach(__instance.audioSource);
        }
    }
}
