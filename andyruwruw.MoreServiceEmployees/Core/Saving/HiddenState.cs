namespace GoGoTownMods.MoreServiceEmployees.Core;

/// <summary>
/// One record of a job in an extra slot, which is out of the game while it saves.
///
/// Each subclass has a static <c>TryFind</c>, which returns null when there is nothing to hide. Hiding and restoring
/// may only edit data, never run game logic.
/// </summary>
public abstract class HiddenState
{
    /// <summary>
    /// Takes the record out of the game.
    /// </summary>
    public abstract void Hide();

    /// <summary>
    /// Puts the record back. Has to work after a <see cref="Hide"/> that failed partway or never ran.
    /// </summary>
    public abstract void Restore();
}
