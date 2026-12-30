using System;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using LaernuTrades.GGTModMenu;

namespace GoGoTownMods.Shared;

/// <summary>
/// Base class for every mod in this repo. Runs the load sequence in a fixed order
/// (config, Native Mod Menu page, patches, mod startup) and patches each Harmony class
/// separately, so a target renamed by a game update disables one patch instead of the mod.
/// </summary>
public abstract class ModPlugin : BasePlugin
{
    private Harmony _harmony;

    public static ManualLogSource Logger { get; private set; }

    public sealed override void Load()
    {
        Logger = Log;
        BindConfig(Config);
        RegisterMenu(ModMenuApi.RegisterPage(Guid, MenuTitle));
        WarnIfUnverifiedBuild();
        ApplyPatches();
        OnLoaded();
    }

    public override bool Unload()
    {
        OnUnloading();
        _harmony?.UnpatchSelf();
        return true;
    }

    protected abstract string Guid { get; }

    protected abstract string MenuTitle { get; }

    protected abstract void BindConfig(ConfigFile config);

    protected abstract void RegisterMenu(ModPage page);

    protected virtual void OnLoaded()
    {
    }

    protected virtual void OnUnloading()
    {
    }

    private void WarnIfUnverifiedBuild()
    {
        if (!LaernuTrades.GGTModCore.Plugin.IsVerifiedBuild)
        {
            Log.LogWarning("Game build differs from the framework's tested build. Patch results are logged below.");
        }
    }

    private void ApplyPatches()
    {
        _harmony = new Harmony(Guid);
        Type[] patchClasses = GetType().Assembly.GetTypes()
            .Where(type => type.GetCustomAttributes<HarmonyPatch>().Any())
            .ToArray();

        int failed = 0;
        foreach (Type patchClass in patchClasses)
        {
            try
            {
                _harmony.CreateClassProcessor(patchClass).Patch();
            }
            catch (Exception ex)
            {
                failed++;
                Log.LogError($"Patch {patchClass.Name} failed and is disabled: {ex.GetBaseException().Message}");
            }
        }

        Log.LogInfo($"Applied {patchClasses.Length - failed} of {patchClasses.Length} patch classes.");
    }
}
