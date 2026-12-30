using System;
using UnityEngine;

namespace GoGoTownMods.CustomPlaceables;

/// <summary>
/// Updates the build menu and the tech packages every frame.
/// </summary>
public sealed class PlaceablesRunner : MonoBehaviour
{
    /// <summary>
    /// The pause after an error, in seconds.
    /// </summary>
    private const float ErrorPauseSeconds = 5f;

    /// <summary>
    /// The time to go on after an error, in seconds of Unity's unscaled time.
    /// </summary>
    private float _resumeAt;

    /// <summary>
    /// Lets Il2CppInterop create this component inside the game.
    /// </summary>
    /// <param name="pointer">The native object behind this component.</param>
    public PlaceablesRunner(IntPtr pointer) : base(pointer)
    {
    }

    /// <summary>
    /// Runs the mod's work, and pauses for <see cref="ErrorPauseSeconds"/> after an error.
    /// </summary>
    public void Update()
    {
        if (Time.unscaledTime < _resumeAt)
        {
            return;
        }

        try
        {
            Plugin.Service.Tick();
        }
        catch (Exception ex)
        {
            _resumeAt = Time.unscaledTime + ErrorPauseSeconds;
            Plugin.Logger.LogError($"Updating the build menu failed, trying again in {ErrorPauseSeconds:0} seconds: {ex}");
        }
    }
}
