using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.TownInfo;
using GoGoTownMods.MoreServiceEmployees.Core;
using GoGoTownMods.Shared;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace GoGoTownMods.MoreServiceEmployees;

/// <summary>
/// Adds extra slots to service buildings, which are the maintenance and courier buildings of the game.
///
/// Only the definitions in memory change. The game's own slot arrays must stay as they are.
/// </summary>
public sealed class ServiceSlotManager
{
    /// <summary>
    /// The slots of each service building type, by the pointer of its module.
    /// </summary>
    private readonly Dictionary<IntPtr, ServiceModule> _modules = new();

    /// <summary>
    /// Returns a building type's own slots, followed by the extra ones.
    /// </summary>
    /// <param name="entry">The slots of the building type.</param>
    /// <param name="extraGuids">The GUIDs of the extra slots.</param>
    private static Il2CppReferenceArray<OwnerModule.OwnerSlot> BuildSlots(
        ServiceModule entry,
        List<int> extraGuids
    )
    {
        var slots = new Il2CppReferenceArray<OwnerModule.OwnerSlot>(entry.Vanilla.Length + extraGuids.Count);
        for (int i = 0; i < entry.Vanilla.Length; i++)
        {
            slots[i] = entry.Vanilla[i];
        }

        for (int i = 0; i < extraGuids.Count; i++)
        {
            slots[entry.Vanilla.Length + i] = new OwnerModule.OwnerSlot
            {
                GUID = extraGuids[i],
                Definition = entry.Template.Definition,
                Locked = false,
                OptionalDefaultSpawn = null,
            };
        }

        return slots;
    }

    /// <summary>
    /// Returns the names of the game's maintenance and courier building types.
    /// </summary>
    private static HashSet<string> ReadServiceTypeNames()
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (Il2CppStringArray list in new[]
        {
            TownInfoRuntimeData.ServicesData.MAINT_TYPES,
            TownInfoRuntimeData.ServicesData.COURIER_TYPES,
        })
        {
            if (list == null)
            {
                continue;
            }

            foreach (string name in list)
            {
                if (!string.IsNullOrEmpty(name))
                {
                    names.Add(name);
                }
            }
        }

        return names;
    }

    /// <summary>
    /// Finds the loaded building types with one of these names.
    /// </summary>
    /// <param name="names">The names to look for.</param>
    private static List<ActorType> FindActorTypes(HashSet<string> names)
    {
        var found = new List<ActorType>();
        foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ActorType>()))
        {
            ActorType actorType = obj?.TryCast<ActorType>();
            if (actorType != null && (names.Contains(actorType.name) || names.Contains(actorType.GetIl2CppType().Name)))
            {
                found.Add(actorType);
            }
        }

        if (found.Count > 0)
        {
            ModPlugin.Logger.LogInfo($"Service building types: {string.Join(", ", found.Select(t => t.name))} (from {string.Join(", ", names)}).");
        }

        return found;
    }

    /// <summary>
    /// Returns the modules of a building type that hold its worker slots.
    /// </summary>
    /// <param name="actorType">The building type.</param>
    private static IEnumerable<OwnerModule> OwnerModulesOf(ActorType actorType)
    {
        Il2CppReferenceArray<ActorModule> modules = actorType.Modules;
        if (modules == null)
        {
            yield break;
        }

        foreach (ActorModule module in modules)
        {
            OwnerModule owner = module?.TryCast<OwnerModule>();
            if (owner != null)
            {
                yield return owner;
            }
        }
    }

    /// <summary>
    /// True once the service buildings have been found.
    /// </summary>
    public bool IsDiscovered { get; private set; }

    /// <summary>
    /// The number of extra slots each service building has now.
    /// </summary>
    public int CurrentCount { get; private set; }

    /// <summary>
    /// Whether a slot is one of the extra slots a building has now.
    /// </summary>
    /// <param name="module">The building's slot module.</param>
    /// <param name="slotGuid">The GUID of the slot.</param>
    public bool IsExtraSlot(
        OwnerModule module,
        int slotGuid
    )
    {
        return module != null
            && _modules.TryGetValue(
                module.Pointer,
                out ServiceModule entry
            )
            && entry.ExtraGuids.Contains(slotGuid);
    }

    /// <summary>
    /// Returns the GUIDs of a building's extra slots, or none when it is not a service building.
    /// </summary>
    /// <param name="module">The building's slot module.</param>
    public IReadOnlyCollection<int> ExtraGuidsFor(OwnerModule module)
    {
        return module != null && _modules.TryGetValue(
            module.Pointer,
            out ServiceModule entry
        )
            ? entry.ExtraGuids
            : Array.Empty<int>();
    }

    /// <summary>
    /// Returns the job of a building's extra slots, or null when it is not a service building.
    /// </summary>
    /// <param name="module">The building's slot module.</param>
    public OwnerSlotDef ExtraDefinitionFor(OwnerModule module)
    {
        return module != null && _modules.TryGetValue(
            module.Pointer,
            out ServiceModule entry
        )
            ? entry.Template?.Definition
            : null;
    }

    /// <summary>
    /// Finds the service buildings, or returns false while the game has not loaded them.
    /// </summary>
    public bool TryDiscover()
    {
        if (IsDiscovered)
        {
            return true;
        }

        HashSet<string> serviceNames = ReadServiceTypeNames();
        if (serviceNames.Count == 0)
        {
            return false;
        }

        List<ActorType> serviceTypes = FindActorTypes(serviceNames);
        if (serviceTypes.Count == 0)
        {
            return false;
        }

        foreach (ActorType actorType in serviceTypes)
        {
            foreach (OwnerModule module in OwnerModulesOf(actorType))
            {
                Track(
                    actorType,
                    module
                );
            }
        }

        IsDiscovered = true;
        ModPlugin.Logger.LogInfo($"Tracking {_modules.Count} service slot lists.");
        return true;
    }

    /// <summary>
    /// Gives every service building this many extra slots. Workers in removed slots are unassigned first.
    /// </summary>
    /// <param name="count">Extra slots per building.</param>
    /// <param name="assignments">Unassigns the workers.</param>
    public void ApplyCount(
        int count,
        ExtraSlotAssignments assignments
    )
    {
        if (!IsDiscovered || count == CurrentCount)
        {
            return;
        }

        int cleared = 0;
        foreach (ServiceModule entry in _modules.Values)
        {
            List<int> wanted = ExtraSlotGuids.Create(
                entry.VanillaGuids,
                count
            );
            List<int> removed = entry.ExtraGuids.Where(guid => !wanted.Contains(guid)).ToList();
            if (removed.Count > 0)
            {
                cleared += assignments.ClearSlots(
                    entry.Module,
                    removed
                );
            }

            entry.Module.AssignableSlots = BuildSlots(
                entry,
                wanted
            );
            entry.ExtraGuids = new HashSet<int>(wanted);
        }

        ModPlugin.Logger.LogInfo($"Extra slots per service building: {CurrentCount} -> {count}. Unassigned {cleared} workers from removed slots.");
        CurrentCount = count;
    }

    /// <summary>
    /// Remembers the slots of a building type, unless none of them is a job.
    /// </summary>
    /// <param name="actorType">The building type.</param>
    /// <param name="module">Its slot module.</param>
    private void Track(
        ActorType actorType,
        OwnerModule module
    )
    {
        if (_modules.ContainsKey(module.Pointer))
        {
            return;
        }

        Il2CppReferenceArray<OwnerModule.OwnerSlot> vanilla = module.AssignableSlots;
        OwnerModule.OwnerSlot template = vanilla?.FirstOrDefault(slot => slot?.Definition?.Value?.IsJob == true);
        if (template == null)
        {
            return;
        }

        _modules[module.Pointer] = new ServiceModule
        {
            Module = module,
            Vanilla = vanilla,
            Template = template,
            VanillaGuids = vanilla.Select(slot => slot.GUID).ToList(),
            ExtraGuids = new HashSet<int>(),
        };
        ModPlugin.Logger.LogInfo($"{actorType.name}: {vanilla.Length} vanilla slots (GUIDs {string.Join(", ", vanilla.Select(slot => slot.GUID))}), extra slots use {template.Definition.name}.");
    }

    /// <summary>
    /// The slots of one service building type.
    /// </summary>
    private sealed class ServiceModule
    {
        /// <summary>
        /// The module that holds the slots.
        /// </summary>
        public OwnerModule Module { get; init; }

        /// <summary>
        /// The building type's own slots.
        /// </summary>
        public Il2CppReferenceArray<OwnerModule.OwnerSlot> Vanilla { get; init; }

        /// <summary>
        /// The slot that extra ones copy their job from.
        /// </summary>
        public OwnerModule.OwnerSlot Template { get; init; }

        /// <summary>
        /// The GUIDs of the building type's own slots.
        /// </summary>
        public List<int> VanillaGuids { get; init; }

        /// <summary>
        /// The GUIDs of the extra slots it has now.
        /// </summary>
        public HashSet<int> ExtraGuids { get; set; }
    }
}
