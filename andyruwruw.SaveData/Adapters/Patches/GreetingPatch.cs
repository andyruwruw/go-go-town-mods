using System;
using Core.Networking.Chat;
using HarmonyLib;

namespace GoGoTownMods.SaveData.Patches;

/// <summary>
/// Runs when a chat line arrives, and hides the host's greeting from a guest who has the mod.
/// </summary>
[HarmonyPatch(typeof(ChatHistory), nameof(ChatHistory.ProcessChatMessage))]
internal static class GreetingPatch
{
    /// <summary>
    /// Looks at a chat line before the game shows it, and returns false to hide a greeting this mod has understood.
    /// </summary>
    /// <param name="a_sourcePlayerId">The player who wrote the line.</param>
    /// <param name="a_message">The line.</param>
    private static bool Prefix(
        int a_sourcePlayerId,
        string a_message
    )
    {
        try
        {
            return Plugin.Sharing?.Guest.TryRecognise(
                a_sourcePlayerId,
                a_message
            ) != true;
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Reading a chat message failed: {ex}");
            return true;
        }
    }
}
