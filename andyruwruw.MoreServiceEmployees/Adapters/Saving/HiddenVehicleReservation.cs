using Core.Actors.Modules;
using GoGoTownMods.MoreServiceEmployees.Core;

namespace GoGoTownMods.MoreServiceEmployees.HoldOut;

/// <summary>
/// A courier's reservation of their building's vehicle, which both the courier and the vehicle store.
/// </summary>
public sealed class HiddenVehicleReservation : HiddenState
{
    /// <summary>
    /// The worker's actor ID.
    /// </summary>
    private readonly int _workerId;

    /// <summary>
    /// The vehicle's actor ID.
    /// </summary>
    private readonly int _vehicleId;

    /// <summary>
    /// True when the vehicle is reserved for this courier on its side too.
    /// </summary>
    private readonly bool _vehicleSide;

    /// <summary>
    /// Creates the record.
    /// </summary>
    /// <param name="workerId">The worker's actor ID.</param>
    /// <param name="vehicleId">The vehicle's actor ID.</param>
    /// <param name="vehicleSide">True when the vehicle is reserved for this courier on its side too.</param>
    private HiddenVehicleReservation(
        int workerId,
        int vehicleId,
        bool vehicleSide
    )
    {
        _workerId = workerId;
        _vehicleId = vehicleId;
        _vehicleSide = vehicleSide;
    }

    /// <summary>
    /// Finds a courier's reservation, or returns null when they have none or are already in a vehicle. Getting out of
    /// one needs game logic, which must not run during a save.
    /// </summary>
    /// <param name="workerId">The worker's actor ID.</param>
    public static HiddenVehicleReservation TryFind(int workerId)
    {
        if (!VehicleDriverModule.Components.Has(workerId))
        {
            return null;
        }

        VehicleDriverModule.Component driver = VehicleDriverModule.Components.Get(workerId);
        if (driver == null || driver.ReservedVehicleId <= 0 || driver.VehicleActorId > 0 || driver.IsDriving)
        {
            return null;
        }

        int vehicleId = driver.ReservedVehicleId;
        bool vehicleSide = VehicleModule.Components.Has(vehicleId) && VehicleModule.Components.Get(vehicleId)?.ReservedById == workerId;
        return new HiddenVehicleReservation(
            workerId,
            vehicleId,
            vehicleSide
        );
    }

    /// <summary>
    /// Removes the reservation from the courier and the vehicle.
    /// </summary>
    public override void Hide()
    {
        Reserve(
            -1,
            -1
        );
    }

    /// <summary>
    /// Reserves the vehicle for the courier again.
    /// </summary>
    public override void Restore()
    {
        Reserve(
            _vehicleId,
            _workerId
        );
    }

    /// <summary>
    /// Sets both sides of the reservation without notifying the game.
    /// </summary>
    /// <param name="vehicleId">The vehicle the courier has reserved, or -1 for none.</param>
    /// <param name="workerId">The courier the vehicle is reserved for, or -1 for none.</param>
    private void Reserve(
        int vehicleId,
        int workerId
    )
    {
        if (VehicleDriverModule.Components.Has(_workerId))
        {
            VehicleDriverModule.Component driver = VehicleDriverModule.Components.Get(_workerId);
            driver.ReservedVehicleId = vehicleId;
            driver.Commit(false);
        }

        if (_vehicleSide && VehicleModule.Components.Has(_vehicleId))
        {
            VehicleModule.Component vehicle = VehicleModule.Components.Get(_vehicleId);
            vehicle.ReservedById = workerId;
            vehicle.Commit(false);
        }
    }
}
