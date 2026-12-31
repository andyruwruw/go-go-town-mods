using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions.Positions;
using Core.Actors.Modules;
using Core.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.UI.Menus.ManageV2;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Finds the action that opens the game's Manage menu for a building.
/// </summary>
internal static class ManageAction
{
    /// <summary>
    /// Returns the action as the game's own buildings have it, or null when none of them does.
    /// </summary>
    public static ActionsModule.ActionDefinition Find()
    {
        ActionsModule.ActionDefinition action = Candidates().FirstOrDefault(OpensMenu);
        return action?.PositionInfo?.Positions?.Length > 0 ? WithoutPlaces(action) : action;
    }

    /// <summary>
    /// Returns a copy of an action that can be used from anywhere around an object. The places to stand in the original
    /// belong to one building.
    /// </summary>
    /// <param name="action">The action.</param>
    private static ActionsModule.ActionDefinition WithoutPlaces(ActionsModule.ActionDefinition action)
    {
        ActionsModule.ActionDefinition copy = action.MemberwiseClone().Cast<ActionsModule.ActionDefinition>();
        copy.PositionInfo = new ActionsModule.ActionPositionInfo
        {
            Positions = new Il2CppReferenceArray<ActionPositionRef>(0),
        };
        return copy;
    }

    /// <summary>
    /// Returns the game's general Manage action, and then every action of every kind of object in the game.
    /// </summary>
    private static IEnumerable<ActionsModule.ActionDefinition> Candidates()
    {
        yield return GlobalVars.Get<GlobalVars_Logic>()?.ManageAction;
        foreach (Object asset in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ActorType>()))
        {
            foreach (ActorModule module in asset.Cast<ActorType>().Modules ?? Enumerable.Empty<ActorModule>())
            {
                foreach (ActionsModule.ActionDefinition action in module?.TryCast<ActionsModule>()?.Actions ?? Enumerable.Empty<ActionsModule.ActionDefinition>())
                {
                    yield return action;
                }
            }
        }
    }

    /// <summary>
    /// Returns true when an action opens the Manage menu.
    /// </summary>
    /// <param name="action">The action, or null.</param>
    private static bool OpensMenu(ActionsModule.ActionDefinition action)
    {
        if (action == null)
        {
            return false;
        }

        if (action.Mode == ActionsModule.ActionDefinition.EMode.VariableGroup)
        {
            return OpensMenu(action.VariableGroup);
        }

        return action.Action?.Logic?.Any(logic => OpensMenu(logic?.Logic?.VariableGroup)) == true;
    }

    /// <summary>
    /// Returns true when one of the steps of an action opens the Manage menu.
    /// </summary>
    /// <param name="steps">The steps, or null.</param>
    private static bool OpensMenu(LogicGroup.VariableGroup steps)
    {
        if (steps?.Group == null)
        {
            return false;
        }

        var elements = new Il2CppSystem.Collections.Generic.List<ILogicElement>();
        steps.Group.GetAllElements(elements);
        for (int i = 0; i < elements.Count; i++)
        {
            if (elements[i]?.TryCast<LogicElement_OpenMenu>()?.m_menuType?.Type?.Name == nameof(UIMenu_ManageV2))
            {
                return true;
            }
        }

        return false;
    }
}
