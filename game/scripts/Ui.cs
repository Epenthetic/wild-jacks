using System;
using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;

namespace WildJacks.Game;

/// <summary>Small helpers for building the placeholder UI in code (art direction is undecided).</summary>
public static class Ui
{
    public static readonly Color Felt = new(0.08f, 0.3f, 0.18f);
    public static readonly Color Panel = new(0.1f, 0.12f, 0.14f, 0.92f);
    public static readonly Color Highlight = new(0.95f, 0.8f, 0.2f);
    public static readonly Color CardFace = new(0.97f, 0.96f, 0.92f);
    public static readonly Color CardBack = new(0.2f, 0.25f, 0.55f);
    public static readonly Color Red = new(0.8f, 0.1f, 0.1f);
    public static readonly Color Black = new(0.08f, 0.08f, 0.1f);

    public static StyleBoxFlat Box(Color background, Color? border = null, int radius = 8, int margin = 8)
    {
        var box = new StyleBoxFlat { BgColor = background };
        box.SetCornerRadiusAll(radius);
        box.SetContentMarginAll(margin);
        if (border is { } color)
        {
            box.BorderColor = color;
            box.SetBorderWidthAll(3);
        }

        return box;
    }

    public static PanelContainer PanelOf(Control content, Color background, Color? border = null)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Box(background, border));
        panel.AddChild(content);
        return panel;
    }

    public static Label Label(string text, int size = 16, Color? color = null)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.Off };
        label.AddThemeFontSizeOverride("font_size", size);
        if (color is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }

        return label;
    }

    public static Button Button(string text, Action onPressed, int size = 16)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", size);
        button.Pressed += onPressed;
        return button;
    }

    /// <summary>A card face as a button. <paramref name="card"/> null draws a card back.</summary>
    public static Button CardButton(Card? card, string? badge = null, bool selected = false, int size = 26) =>
        StyleCard(new Button(), card, badge, selected, size);

    /// <summary>Styles an existing button (such as a <see cref="HandCard"/>) as a card face, or a card back when <paramref name="card"/> is null.</summary>
    public static T StyleCard<T>(T button, Card? card, string? badge = null, bool selected = false, int size = 26)
        where T : Button
    {
        var text = card is { } c ? CardText.Short(c) : "?";
        button.Text = badge is null ? text : $"{text}\n{badge}";
        button.CustomMinimumSize = new Vector2(card is { IsJoker: true } ? 92 : 68, 96);
        button.FocusMode = Control.FocusModeEnum.None;
        button.AddThemeFontSizeOverride("font_size", card is { IsJoker: true } ? size - 6 : size);
        var ink = card is { } face && CardText.IsRed(face) ? Red : card is null ? Colors.White : Black;
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_disabled_color" })
        {
            button.AddThemeColorOverride(state, ink);
        }

        var background = card is null ? CardBack : CardFace;
        var border = selected ? Highlight : (Color?)null;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus", "disabled" })
        {
            button.AddThemeStyleboxOverride(state, Box(state == "hover" ? background.Lightened(0.1f) : background, border, radius: 6, margin: 4));
        }

        return button;
    }

    public static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
