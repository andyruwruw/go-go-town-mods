using System;
using Core.Networking;
using Core.UI;
using Core.UI.GameMenu;
using Core.UI.Menus.Pause;
using Core.UI.Selectables;
using Core.UI.Visuals.Buttons;
using GoGoTownMods.SaveData.Sharing;
using UnityEngine;

namespace GoGoTownMods.SaveData.Towns;

/// <summary>
/// The IMPORT THIS TOWN button in a guest's pause menu, which starts the import and shows how it goes.
/// </summary>
internal sealed class ImportButton
{
    /// <summary>
    /// The name given to our copy of a button, to find it again.
    /// </summary>
    private const string ObjectName = "AndyRuwRuw_GGT_IMPORT_Button";

    /// <summary>
    /// The time between two updates of the button's text, in milliseconds.
    /// </summary>
    private const long MillisecondsBetweenChecks = 250;

    /// <summary>
    /// Does the import.
    /// </summary>
    private readonly GuestLink _guest;

    /// <summary>
    /// The button in the menu that was opened last, or null.
    /// </summary>
    private UIV_LabelButton _button;

    /// <summary>
    /// The menu that lent us <see cref="_button"/>, or null when it is our own copy.
    /// </summary>
    private UIV_GameMenu _lender;

    /// <summary>
    /// The time of the next update of the button's text.
    /// </summary>
    private long _nextCheck;

    /// <summary>
    /// Creates the logic behind the button.
    /// </summary>
    /// <param name="guest">Does the import when the button is pressed.</param>
    public ImportButton(GuestLink guest)
    {
        _guest = guest;
    }

    /// <summary>
    /// Adds the button to the pause menu with fixed buttons. The game keeps this menu, so the copy is made once.
    /// </summary>
    /// <param name="menu">The menu that has just come to the front.</param>
    public void AddTo(UIMenu_PauseMP menu)
    {
        Transform buttons = menu.m_quitButton.transform.parent;
        Transform existing = buttons.Find(ObjectName);
        bool isGuest = NetworkState.IsOnlineCoopClient;
        if (existing == null && !isGuest)
        {
            return;
        }

        GameObject button = existing == null ? Copy(
            menu,
            buttons
        ) : existing.gameObject;
        if (existing == null || button.activeSelf != isGuest)
        {
            button.SetActive(isGuest);
            UINavigationHelper.VerticalNavigation(
                buttons,
                true
            );
        }

        if (isGuest)
        {
            Show(
                button.GetComponent<UIV_LabelButton>(),
                null
            );
        }
    }

    /// <summary>
    /// Adds the button to the pause menu that builds its buttons anew each time. It is only ours while it is in the
    /// menu's list.
    /// </summary>
    /// <param name="menu">The menu that is adding its buttons.</param>
    public void AddTo(UIV_GameMenu menu)
    {
        if (!NetworkState.IsOnlineCoopClient || (_lender == menu && IsStillOurs()))
        {
            return;
        }

        // Any title of the game's will do, because Show replaces it at once.
        menu.AddButton(
            menu.m_largeButtonDefs[0].Title,
            (Action<UIV_ButtonWrapper>)OnPressed
        );
        Show(
            menu.m_buttonVisuals[menu.m_buttonVisuals.Count - 1],
            menu
        );
    }

    /// <summary>
    /// Keeps the button's text up to date while the menu is open.
    /// </summary>
    /// <param name="now">A running clock in milliseconds.</param>
    public void Tick(long now)
    {
        if (_button is null || now < _nextCheck)
        {
            return;
        }

        _nextCheck = now + MillisecondsBetweenChecks;
        try
        {
            Refresh();
        }
        catch (Exception ex)
        {
            _button = null;
            Plugin.Logger.LogError($"Updating the IMPORT THIS TOWN button failed: {ex}");
        }
    }

    /// <summary>
    /// Updates the text, or lets go of a button that is no longer ours.
    /// </summary>
    private void Refresh()
    {
        if (!IsStillOurs())
        {
            _button = null;
            _lender = null;
        }
        else if (_button.CurrentText != _guest.Import.Label)
        {
            _button.SetLabel(_guest.Import.Label);
        }
    }

    /// <summary>
    /// Copies the unstuck button and replaces its listeners.
    /// </summary>
    /// <param name="menu">The menu with the original.</param>
    /// <param name="buttons">The object the menu's buttons are arranged under.</param>
    private GameObject Copy(
        UIMenu_PauseMP menu,
        Transform buttons
    )
    {
        GameObject copy = UnityEngine.Object.Instantiate(
            menu.m_unstuckButton.gameObject,
            buttons
        );
        copy.name = ObjectName;
        copy.transform.SetSiblingIndex(menu.m_quitButton.transform.GetSiblingIndex());
        UIV_LabelButton button = copy.GetComponent<UIV_LabelButton>();
        button.RemoveAllCallbacks();
        button.Button.OnSubmitted.AddListener((Action<UIS_Button>)button.INPUT_OnSubmit);
        button.Button.OnSelected.AddListener((Action<UIS_Button, bool>)button.INPUT_OnSelected);
        button.Button.OnHover.AddListener((Action<UIS_Button, bool>)button.INPUT_OnHover);
        button.OnSubmitted.AddListener((Action<UIV_ButtonWrapper>)OnPressed);
        return copy;
    }

    /// <summary>
    /// Takes over a button in a menu that has just opened.
    /// </summary>
    /// <param name="button">The button to keep up to date from now on.</param>
    /// <param name="lender">The menu it goes back to, or null when it is our own copy.</param>
    private void Show(
        UIV_LabelButton button,
        UIV_GameMenu lender
    )
    {
        _guest.Import.ForgetResult();
        _button = button;
        _lender = lender;
        _nextCheck = 0;
        button.SetLabel(_guest.Import.Label);
    }

    /// <summary>
    /// False when the button was destroyed with its menu or given back to it.
    /// </summary>
    private bool IsStillOurs()
    {
        if (_button == null)
        {
            return false;
        }

        if (_lender is null)
        {
            return true;
        }

        if (_lender == null)
        {
            return false;
        }

        for (int i = 0; i < _lender.m_buttonVisuals.Count; i++)
        {
            if (_lender.m_buttonVisuals[i] == _button)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Starts an import when the player presses the button. Never throws, because it runs inside the game's input
    /// handling.
    /// </summary>
    /// <param name="button">The pressed button.</param>
    private void OnPressed(UIV_ButtonWrapper button)
    {
        try
        {
            _guest.StartImport();
            _nextCheck = 0;
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Importing the host's town failed: {ex}");
        }
    }
}
