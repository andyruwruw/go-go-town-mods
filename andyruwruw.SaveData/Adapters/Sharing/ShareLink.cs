using System;
using System.Collections.Generic;
using System.Linq;
using Core.Commands;
using GoGoTownMods.SaveData.Core.Sharing;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace GoGoTownMods.SaveData.Sharing;

/// <summary>
/// Base class for <see cref="HostLink"/> and <see cref="GuestLink"/>, the two sides of online co-op. It opens and
/// closes the connection with the online game.
///
/// Messages travel as the text of the game's rename command, under a message number of our own. They are only read,
/// never executed, and players without the mod never get one.
/// </summary>
internal abstract class ShareLink
{
    /// <summary>
    /// The message number this mod sends under. The game's own end at 156, and Storage Plus uses NET_VERIFY.
    /// </summary>
    protected const NetworkMessage.MessageType Channel = (NetworkMessage.MessageType)213;

    /// <summary>
    /// True while arriving messages are taken in. Volatile, because the game may deliver them on another thread.
    /// </summary>
    private volatile bool _running;

    /// <summary>
    /// True while a session lasts, to notice when it ends.
    /// </summary>
    private bool _inSession;

    /// <summary>
    /// True while this end listens.
    /// </summary>
    private bool _open;

    /// <summary>
    /// True after an error, which turns this end off until the session ends.
    /// </summary>
    private bool _failed;

    /// <summary>
    /// Creates a closed link.
    /// </summary>
    /// <param name="log">The log to write problems to.</param>
    protected ShareLink(ISaveDataLog log)
    {
        Log = log;
    }

    /// <summary>
    /// Turns a message into the bytes of rename commands, to be sent in this order.
    /// </summary>
    /// <param name="playerId">A player on this machine, because the game refuses commands without a real one.</param>
    /// <param name="message">The message.</param>
    protected static List<Il2CppStructArray<byte>> Pack<T>(
        int playerId,
        T message
    )
    {
        return ShareText.Write(message).Select(piece => new CMD_SetCustomName
        {
            PlayerId = playerId,
            m_target = playerId,
            m_name = piece,
        }.Serialize()).ToList();
    }

    /// <summary>
    /// Opens, runs, or closes this end every frame. A failure turns it off until the session ends.
    /// </summary>
    /// <param name="now">A running clock in milliseconds.</param>
    public void Update(long now)
    {
        if (!IsInSession)
        {
            EndSession();
            return;
        }

        _inSession = true;
        if (!IsWanted)
        {
            Pause();
            return;
        }

        if (_failed || (!_open && !ShouldOpen))
        {
            return;
        }

        try
        {
            if (!_open)
            {
                Open();
            }

            _running = true;
            Run(now);
        }
        catch (Exception ex)
        {
            _failed = true;
            Log.Error($"Sharing objects from mods and towns with other players failed and is off for this session. Mod data is not affected. {ex}");
            Close();
        }
    }

    /// <summary>
    /// The log to write problems to.
    /// </summary>
    protected ISaveDataLog Log { get; }

    /// <summary>
    /// True when the player's settings leave this end something to do.
    /// </summary>
    protected abstract bool IsWanted { get; }

    /// <summary>
    /// True while this machine is on this end of an online game.
    /// </summary>
    protected abstract bool IsInSession { get; }

    /// <summary>
    /// True when this end has a reason to start listening.
    /// </summary>
    protected abstract bool ShouldOpen { get; }

    /// <summary>
    /// True after an error, which turns this end off until the session ends.
    /// </summary>
    protected bool HasFailed => _failed;

    /// <summary>
    /// True while arriving messages are taken in.
    /// </summary>
    protected bool IsRunning => _running;

    /// <summary>
    /// Starts listening on <see cref="Channel"/>.
    /// </summary>
    protected abstract void Listen();

    /// <summary>
    /// Stops listening on <see cref="Channel"/>.
    /// </summary>
    protected abstract void StopListening();

    /// <summary>
    /// Takes in what has arrived and sends what is due, every frame while the link is open.
    /// </summary>
    /// <param name="now">A running clock in milliseconds.</param>
    protected abstract void Run(long now);

    /// <summary>
    /// Drops everything known about the other side.
    /// </summary>
    protected abstract void Forget();

    /// <summary>
    /// Forgets what must not reach the next session.
    /// </summary>
    protected virtual void OnSessionEnded()
    {
    }

    /// <summary>
    /// Starts listening, or throws when another mod uses the same message number.
    /// </summary>
    private void Open()
    {
        if (NetworkMessage.Listener.m_listeners.ContainsKey(Channel))
        {
            throw new InvalidOperationException($"Message number {(int)Channel} is already in use by the game or another mod.");
        }

        _open = true;
        Listen();
    }

    /// <summary>
    /// Closes the link once when the online game is over.
    /// </summary>
    private void EndSession()
    {
        if (_inSession)
        {
            _inSession = false;
            _failed = false;
            Close();
            OnSessionEnded();
        }
    }

    /// <summary>
    /// Stops taking messages in, but keeps listening, because the other side may still send something.
    /// </summary>
    private void Pause()
    {
        if (_running)
        {
            _running = false;
            Forget();
        }
    }

    /// <summary>
    /// Stops listening, and removes the game's record of our message number.
    /// </summary>
    private void Close()
    {
        _running = false;
        if (_open)
        {
            _open = false;
            try
            {
                StopListening();
                NetworkMessage.Listener?.m_listeners?.Remove(Channel);
            }
            catch (Exception ex)
            {
                Log.Warning($"Could not stop listening to other players: {ex.GetBaseException().Message}");
            }
        }

        Forget();
    }
}
