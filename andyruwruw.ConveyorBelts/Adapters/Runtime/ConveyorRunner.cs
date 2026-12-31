using System;
using GoGoTownMods.Shared;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Runs this mod's work every frame.
/// </summary>
public sealed class ConveyorRunner : MonoBehaviour
{
    /// <summary>
    /// How long the mod pauses after an error, in seconds.
    /// </summary>
    private const float ErrorPauseSeconds = 5f;

    /// <summary>
    /// The time when the mod runs again after an error, in seconds of Unity's unscaled time.
    /// </summary>
    private float _resumeAt;

    /// <summary>
    /// Lets Il2CppInterop create this component inside the game.
    /// </summary>
    /// <param name="pointer">The native object behind this component.</param>
    public ConveyorRunner(IntPtr pointer) : base(pointer)
    {
    }

    /// <summary>
    /// Updates the mod, and pauses for <see cref="ErrorPauseSeconds"/> after an error.
    /// </summary>
    public void Update()
    {
        if (Plugin.Mod == null || Time.unscaledTime < _resumeAt)
        {
            return;
        }

        try
        {
            Plugin.Mod.Tick();
        }
        catch (Exception ex)
        {
            _resumeAt = Time.unscaledTime + ErrorPauseSeconds;
            ModPlugin.Logger.LogError($"Tick failed, trying again in {ErrorPauseSeconds:0} seconds: {ex}");
        }
    }
}
