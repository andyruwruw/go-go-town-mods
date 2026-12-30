using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Options.UI;
using Core.UI.Visuals;
using LaernuTrades.GGTModMenu;
using UnityEngine;

namespace GoGoTownMods.Shared;

/// <summary>
/// Adds headings to a mod's page in the Mod Menu, and leaves out the title the game repeats above the first setting.
///
/// The Mod Menu has no headings, so <see cref="AddHeading"/> adds a switch that does nothing, and
/// <see cref="Arrange"/> shows its label as a heading instead. Call that in a postfix on
/// <see cref="UIV_Options.SetGroup"/>.
/// </summary>
internal static class SettingsSections
{
    /// <summary>
    /// How the keys of headings start.
    /// </summary>
    private const string HeadingKey = "heading_";

    /// <summary>
    /// The text size of a heading, between a setting (20) and the page's title (25). The game's own headings have 40.
    /// </summary>
    private const float TextSize = 22f;

    /// <summary>
    /// The height of a heading, a little more than a setting (40). The game's own headings have 60.
    /// </summary>
    private const float Height = 44f;

    /// <summary>
    /// The setting behind every heading, which is never written to a file.
    /// </summary>
    private static readonly ConfigEntry<bool> Nothing = new ConfigFile(
        Path.Combine(
            Paths.CachePath,
            "no-settings.cfg"
        ),
        false
    )
    {
        SaveOnConfigSet = false,
    }.Bind(
        "None",
        "Nothing",
        false
    );

    /// <summary>
    /// Adds a heading above the settings that are added after it.
    /// </summary>
    /// <param name="page">The mod's page.</param>
    /// <param name="title">The heading, different from the others on the page.</param>
    public static ModPage AddHeading(
        this ModPage page,
        string title
    )
    {
        return page.AddToggle(
            HeadingKey + title.Replace(
                ' ',
                '_'
            ),
            title,
            Nothing
        );
    }

    /// <summary>
    /// Fills the options again after the game did, with headings and without the repeated title. On the pages of others
    /// it only gives headings back the game's size, because the game uses the same labels for every page.
    /// </summary>
    /// <param name="panel">The game's options.</param>
    /// <param name="group">The page the game shows.</param>
    /// <param name="pageId">The ID of the mod's page.</param>
    public static void Arrange(
        UIV_Options panel,
        OptionParamGroup group,
        string pageId
    )
    {
        if (group == null)
        {
            return;
        }

        if (string.Equals(
            group.Name,
            pageId,
            StringComparison.OrdinalIgnoreCase
        ))
        {
            Fill(
                panel,
                group
            );
        }
        else if (!HasHeadings(group))
        {
            RestoreSize(panel);
        }
    }

    /// <summary>
    /// Fills the options with a page.
    /// </summary>
    /// <param name="panel">The game's options.</param>
    /// <param name="group">The page.</param>
    private static void Fill(
        UIV_Options panel,
        OptionParamGroup group
    )
    {
        panel.Clear();
        for (int i = 0; i < group.m_params.Count; i++)
        {
            OptionParamBase row = group.m_params[i];
            if (IsHeading(
                group,
                row
            ))
            {
                panel.AddHeading(row.DisplayText);
                Resize(
                    panel.m_activeLabels[panel.m_activeLabels.Count - 1],
                    TextSize,
                    Height
                );
            }
            else
            {
                panel.AddControl(row);
            }
        }

        panel.OnAddComplete();
    }

    /// <summary>
    /// Whether a page has headings made here, by this mod or another one.
    /// </summary>
    /// <param name="group">The page.</param>
    private static bool HasHeadings(OptionParamGroup group)
    {
        for (int i = 0; group.m_params != null && i < group.m_params.Count; i++)
        {
            if (IsHeading(
                group,
                group.m_params[i]
            ))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether a setting stands for a heading.
    /// </summary>
    /// <param name="group">The page.</param>
    /// <param name="row">The setting.</param>
    private static bool IsHeading(
        OptionParamGroup group,
        OptionParamBase row
    )
    {
        return row?.StringKey?.StartsWith(
            $"{group.Name}.{HeadingKey}",
            StringComparison.OrdinalIgnoreCase
        ) == true;
    }

    /// <summary>
    /// Gives the headings of a page the game's size again.
    /// </summary>
    /// <param name="panel">The game's options.</param>
    private static void RestoreSize(UIV_Options panel)
    {
        float textSize = panel.m_subheadingPrefab.m_textComponent.Label.fontSize;
        float height = panel.m_subheadingPrefab.GetComponent<RectTransform>().sizeDelta.y;
        bool isChanged = false;
        for (int i = 0; i < panel.m_activeLabels.Count; i++)
        {
            isChanged |= Resize(
                panel.m_activeLabels[i],
                textSize,
                height
            );
        }

        if (isChanged)
        {
            panel.OnAddComplete();
        }
    }

    /// <summary>
    /// Sets the size of a heading, and returns whether it had another one.
    /// </summary>
    /// <param name="heading">The heading.</param>
    /// <param name="textSize">Its text size.</param>
    /// <param name="height">Its height.</param>
    private static bool Resize(
        UIV_Label heading,
        float textSize,
        float height
    )
    {
        if (Mathf.Approximately(
            heading.m_textComponent.Label.fontSize,
            textSize
        ))
        {
            return false;
        }

        RectTransform area = heading.GetComponent<RectTransform>();
        heading.m_textComponent.Label.fontSize = textSize;
        area.sizeDelta = new Vector2(
            area.sizeDelta.x,
            height
        );
        return true;
    }
}
