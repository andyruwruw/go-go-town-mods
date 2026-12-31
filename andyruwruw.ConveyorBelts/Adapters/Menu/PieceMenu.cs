using System;
using System.Collections.Generic;
using Core.Actors;
using Core.UI.Menus.ManageV2;
using Core.UI.Menus.ManageV2.Custom;
using Core.UI.Menus.ManageV2.Types;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.CustomPlaceables;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Makes the game's Manage menu fit the pieces, with texts that say what a setting does.
///
/// It only uses what the game sends to every player, so it works the same for guests.
/// </summary>
public sealed class PieceMenu
{
    /// <summary>
    /// The pieces as props of the game.
    /// </summary>
    private readonly ConveyorPieces _pieces;

    /// <summary>
    /// The game's items.
    /// </summary>
    private readonly ItemCatalog _items;

    /// <summary>
    /// The rows whose picture is hidden because no item is set. The game uses rows again for other buildings.
    /// </summary>
    private readonly HashSet<IntPtr> _withoutPicture = new();

    /// <summary>
    /// Creates it.
    /// </summary>
    /// <param name="pieces">The pieces as props of the game.</param>
    /// <param name="items">The game's items.</param>
    public PieceMenu(
        ConveyorPieces pieces,
        ItemCatalog items
    )
    {
        _pieces = pieces;
        _items = items;
    }

    /// <summary>
    /// Writes the heading above the items of a piece.
    /// </summary>
    /// <param name="section">The part of the menu with the items.</param>
    /// <param name="menu">The menu.</param>
    public void ShowHeading(
        UIV_ManageSectionBase section,
        UIMenu_ManageV2 menu
    )
    {
        if (_pieces.TryGetKind(
            menu.BindTarget,
            out BeltKind kind
        ))
        {
            section.m_label?.Set(CustomPlaceablesApi.Text(PieceText.Setting(kind)));
        }
    }

    /// <summary>
    /// Writes the amounts of a stacker or splitter into the picker, instead of their positions.
    /// </summary>
    /// <param name="section">The part of the menu with the picker.</param>
    public void ShowAmounts(UIV_ManageSection_Output section)
    {
        if (!_pieces.TryGetKind(
            section.BindTarget,
            out BeltKind kind
        ))
        {
            return;
        }

        UIV_ManageSection_Enum_Item picker = section.m_enum;
        int chosen = picker.m_currentIndex;
        picker.ClearLabels();
        foreach (int amount in StackSizes.For(kind))
        {
            picker.AddLabel(CustomPlaceablesApi.Text(amount.ToString()));
        }

        picker.SetIndex(chosen);
    }

    /// <summary>
    /// Writes the side and the item into a row, also when no item is set.
    /// </summary>
    /// <param name="row">The row of a slot.</param>
    public void ShowSlot(UIV_ManageSection_List_Item row)
    {
        if (_withoutPicture.Remove(row.Pointer))
        {
            row.m_equippedImage.gameObject.SetActive(true);
        }

        ManageGroup slot = row.ManageGroup;
        if (slot == null || !_pieces.TryGetKind(
            slot.ActorId,
            out BeltKind kind
        ))
        {
            return;
        }

        PieceSetup setup = _pieces.Read(
            slot.ActorId,
            kind
        );
        Side side = ItemSlots.SideOf(slot.SlotId);
        string item = setup.ItemFor(side);
        row.m_equippedContainer.SetActive(true);
        row.m_emptyContainer.SetActive(false);
        row.m_equippedLabel.Set(CustomPlaceablesApi.Text(PieceText.Slot(
            kind,
            side,
            item == null ? null : _items.Label(item),
            setup.Items.Count > 0
        )));
        if (item == null)
        {
            row.m_equippedImage.gameObject.SetActive(false);
            _withoutPicture.Add(row.Pointer);
        }
    }
}
