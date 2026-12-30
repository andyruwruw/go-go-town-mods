using System;
using Core.Saving;
using UnityEngine;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Runs this mod's work every frame: gives mods their data after a load, retries file writes, and updates objects
/// from mods.
/// </summary>
public sealed class SaveDataRunner : MonoBehaviour
{
    /// <summary>
    /// How long objects from mods pause after an error, in seconds.
    /// </summary>
    private const float ErrorPauseSeconds = 5f;

    /// <summary>
    /// The time when objects from mods are updated again after an error, in seconds of Unity's unscaled time.
    /// </summary>
    private float _objectsResumeAt;

    /// <summary>
    /// Lets Il2CppInterop create this component inside the game.
    /// </summary>
    /// <param name="pointer">The native object behind this component.</param>
    public SaveDataRunner(IntPtr pointer) : base(pointer)
    {
    }

    /// <summary>
    /// Shares objects from mods in online co-op, until an error turns that off.
    /// </summary>
    private static void TickSharing()
    {
        try
        {
            Plugin.Sharing?.Tick();
        }
        catch (Exception ex)
        {
            Plugin.StopSharing(ex);
        }
    }

    /// <summary>
    /// Updates mod data, objects from mods, and online sharing every frame, each on its own so one error doesn't stop
    /// the others.
    /// </summary>
    public void Update()
    {
        if (Plugin.Service == null)
        {
            return;
        }

        try
        {
            Plugin.Service.Tick(LoadSaveManager.Instance);
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Save data tick failed: {ex}");
        }

        TickObjects();
        TickSharing();
    }

    /// <summary>
    /// Updates objects from mods, and pauses for <see cref="ErrorPauseSeconds"/> after an error.
    /// </summary>
    private void TickObjects()
    {
        if (Plugin.Props == null || Time.unscaledTime < _objectsResumeAt)
        {
            return;
        }

        try
        {
            Plugin.Props.Tick();
        }
        catch (Exception ex)
        {
            _objectsResumeAt = Time.unscaledTime + ErrorPauseSeconds;
            Plugin.Logger.LogError($"Updating objects from mods failed, trying again in {ErrorPauseSeconds:0} seconds: {ex}");
        }
    }
}
