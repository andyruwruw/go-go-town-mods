using Core.Actors.Modules;
using Core.Actors.Permissions;
using GoGoTownMods.MoreServiceEmployees.Core;
using Il2CppSystem.Collections.Generic;

namespace GoGoTownMods.MoreServiceEmployees.HoldOut;

/// <summary>
/// A worker's permission to work in a building.
/// </summary>
public sealed class HiddenPermission : HiddenState
{
    /// <summary>
    /// The building's actor ID.
    /// </summary>
    private readonly int _buildingId;

    /// <summary>
    /// All permissions of the worker, each with the buildings it is for.
    /// </summary>
    private readonly Dictionary<PermissionsDef, HashSet<int>> _permissions;

    /// <summary>
    /// The permission of the job.
    /// </summary>
    private readonly PermissionsDef _permission;

    /// <summary>
    /// The actor IDs of the buildings the permission is for.
    /// </summary>
    private readonly HashSet<int> _owners;

    /// <summary>
    /// Creates the record.
    /// </summary>
    /// <param name="permissions">All permissions of the worker.</param>
    /// <param name="permission">The permission of the job.</param>
    /// <param name="owners">The actor IDs of the buildings the permission is for.</param>
    /// <param name="buildingId">The building's actor ID.</param>
    private HiddenPermission(
        Dictionary<PermissionsDef, HashSet<int>> permissions,
        PermissionsDef permission,
        HashSet<int> owners,
        int buildingId
    )
    {
        _permissions = permissions;
        _permission = permission;
        _owners = owners;
        _buildingId = buildingId;
    }

    /// <summary>
    /// Finds a worker's permission for a building, or returns null when they don't have it.
    /// </summary>
    /// <param name="workerId">The worker's actor ID.</param>
    /// <param name="permission">The permission of the job.</param>
    /// <param name="buildingId">The building's actor ID.</param>
    public static HiddenPermission TryFind(
        int workerId,
        PermissionsDef permission,
        int buildingId
    )
    {
        if (permission == null || !PermissionsModule.Components.Has(workerId))
        {
            return null;
        }

        Dictionary<PermissionsDef, HashSet<int>> permissions = PermissionsModule.Components.Get(workerId)?.AssignedPermissions;
        if (permissions == null
            || !permissions.TryGetValue(
                permission,
                out HashSet<int> owners
            )
            || owners == null
            || !owners.Contains(buildingId))
        {
            return null;
        }

        return new HiddenPermission(
            permissions,
            permission,
            owners,
            buildingId
        );
    }

    /// <summary>
    /// Removes the building, and the whole permission when no other building is left, like the game does.
    /// </summary>
    public override void Hide()
    {
        _owners.Remove(_buildingId);
        if (_owners.Count == 0)
        {
            _permissions.Remove(_permission);
        }
    }

    /// <summary>
    /// Adds the permission and the building again.
    /// </summary>
    public override void Restore()
    {
        _permissions[_permission] = _owners;
        _owners.Add(_buildingId);
    }
}
