using System;
using GoGoTownMods.Shared;
using UnityEngine;

namespace GoGoTownMods.MoreServiceEmployees;

/// <summary>
/// Runs the mod from Unity's update loop, four times a second.
/// </summary>
public sealed class SlotRunner : MonoBehaviour
{
    /// <summary>
    /// Seconds between two runs.
    /// </summary>
    private const float IntervalSeconds = 0.25f;

    /// <summary>
    /// When to run next, in seconds since the game started.
    /// </summary>
    private float _nextTick;

    /// <summary>
    /// Lets Il2CppInterop create this component inside the game.
    /// </summary>
    /// <param name="pointer">The native object behind this component.</param>
    public SlotRunner(IntPtr pointer) : base(pointer)
    {
    }

    /// <summary>
    /// Runs the mod when it is time. Unity calls it every frame.
    /// </summary>
    public void Update()
    {
        float now = Time.unscaledTime;
        if (now < _nextTick || Plugin.Mod == null)
        {
            return;
        }

        _nextTick = now + IntervalSeconds;
        try
        {
            Plugin.Mod.Tick();
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"Tick failed: {ex}");
        }
    }
}
