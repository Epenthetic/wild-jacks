using System;
using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;

namespace WildJacks.Game;

/// <summary>Helpers for building the UI in code, in the look set by <see cref="Art"/> (ADR 0028).</summary>
public static class Ui
{
    public static readonly Color Panel = new(Art.Walnut, 0.94f);
    public static readonly Color Highlight = Art.Brass;
    public static readonly Color Warning = new("f0a080");

    public static StyleBoxFlat Box(Color background, Color? border = null, int radius = 12, int margin = 10, int borderWidth = 3)
    {
        var box = new StyleBoxFlat { BgColor = background, AntiAliasing = true };
        box.SetCornerRadiusAll(radius);
        box.SetContentMarginAll(margin);
        if (border is { } color)
        {
            box.BorderColor = color;
            box.SetBorderWidthAll(borderWidth);
        }

        return box;
    }

    /// <summary>A walnut panel with a faint rope-colored edge, or a brass one when <paramref name="border"/> is given.</summary>
    public static PanelContainer PanelOf(Control content, Color background, Color? border = null)
    {
        var panel = new PanelContainer();
        var box = border is null ? Box(background, new Color(Art.Rope, 0.4f), borderWidth: 2) : Box(background, border);
        box.ShadowColor = new Color(0, 0, 0, 0.35f);
        box.ShadowSize = 6;
        panel.AddThemeStyleboxOverride("panel", box);
        panel.AddChild(content);
        return panel;
    }

    /// <summary>The felt playing area, edged with rope.</summary>
    public static PanelContainer FeltOf(Control content)
    {
        var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var box = Box(Art.Felt, Art.Rope, radius: 36, margin: 18, borderWidth: 6);
        box.ShadowColor = new Color(0, 0, 0, 0.5f);
        box.ShadowSize = 14;
        panel.AddThemeStyleboxOverride("panel", box);
        panel.AddChild(content);
        return panel;
    }

    /// <summary>The theme every screen inherits: leather buttons, cream text, walnut popups.</summary>
    public static Theme CreateTheme()
    {
        var theme = new Theme { DefaultFontSize = FontSize(16) };
        theme.SetColor("font_color", "Label", Art.Cream);
        theme.SetColor("default_color", "RichTextLabel", Art.Cream);

        foreach (var type in new[] { "Button", "OptionButton", "MenuButton" })
        {
            theme.SetStylebox("normal", type, Box(Art.Leather, Art.LeatherDark, radius: 10, margin: 8, borderWidth: 2));
            theme.SetStylebox("hover", type, Box(Art.Leather.Lightened(0.12f), Art.Rope, radius: 10, margin: 8, borderWidth: 2));
            theme.SetStylebox("pressed", type, Box(Art.LeatherDark, Art.Brass, radius: 10, margin: 8, borderWidth: 2));
            theme.SetStylebox("disabled", type, Box(new Color(Art.Leather, 0.35f), new Color(Art.LeatherDark, 0.35f), radius: 10, margin: 8, borderWidth: 2));
            theme.SetStylebox("focus", type, FocusRing());
            theme.SetColor("font_color", type, Art.Cream);
            theme.SetColor("font_hover_color", type, Art.Paper);
            theme.SetColor("font_pressed_color", type, Art.Brass);
            theme.SetColor("font_focus_color", type, Art.Cream);
            theme.SetColor("font_disabled_color", type, new Color(Art.Cream, 0.4f));
        }

        foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "hover_pressed" })
        {
            theme.SetStylebox(state, "CheckBox", new StyleBoxEmpty());
        }

        theme.SetStylebox("focus", "CheckBox", FocusRing());

        theme.SetColor("font_color", "CheckBox", Art.Cream);
        theme.SetColor("font_hover_color", "CheckBox", Art.Paper);
        theme.SetColor("font_pressed_color", "CheckBox", Art.Brass);
        theme.SetColor("font_hover_pressed_color", "CheckBox", Art.Brass);

        theme.SetStylebox("panel", "PopupMenu", Box(Art.Walnut, Art.Rope, radius: 8, margin: 6, borderWidth: 2));
        theme.SetStylebox("hover", "PopupMenu", Box(Art.Leather, radius: 6, margin: 4));
        theme.SetColor("font_color", "PopupMenu", Art.Cream);
        theme.SetColor("font_hover_color", "PopupMenu", Art.Paper);
        if (Device.Phone)
        {
            // Dropdowns open as separate popups that don't scale with the screen: give them fingertip-sized rows.
            theme.SetFontSize("font_size", "PopupMenu", FontSize(26));
            theme.SetConstant("v_separation", "PopupMenu", 30);
            theme.SetConstant("h_separation", "PopupMenu", 16);
            theme.SetStylebox("panel", "PopupMenu", Box(Art.Walnut, Art.Rope, radius: 10, margin: 14, borderWidth: 2));
        }

        theme.SetStylebox("panel", "TooltipPanel", Box(Art.Walnut, Art.Rope, radius: 6, margin: 6, borderWidth: 1));
        theme.SetColor("font_color", "TooltipLabel", Art.Cream);
        // The built-in unchecked box is dark, so it disappears on the dark panels.
        theme.SetIcon("unchecked", "CheckBox", CheckIcon(false, 1));
        theme.SetIcon("checked", "CheckBox", CheckIcon(true, 1));
        theme.SetIcon("unchecked_disabled", "CheckBox", CheckIcon(false, 0.4f));
        theme.SetIcon("checked_disabled", "CheckBox", CheckIcon(true, 0.4f));
        return theme;
    }

    /// <summary>
    /// The focus ring: a bright outline while a controller or keyboard is in use, nothing for mouse and touch (ADR 0043).
    /// Not color alone: the ring is a thick outline around the control.
    /// </summary>
    private static StyleBox FocusRing()
    {
        if (!Controller.Active)
        {
            return new StyleBoxEmpty();
        }

        var ring = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Art.Paper, DrawCenter = false };
        ring.SetBorderWidthAll(3);
        ring.SetCornerRadiusAll(12);
        ring.SetExpandMarginAll(3);
        return ring;
    }

    /// <summary>
    /// A label and a control side by side, the control filling the rest of the row. On a phone held upright the label
    /// goes above the control instead, so neither has to squeeze (ADR 0062).
    /// </summary>
    public static BoxContainer Row(string label, Control control)
    {
        var stacked = Device.Phone && Device.Portrait;
        var row = new BoxContainer { Vertical = stacked, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var text = Label(label, 18);
        text.CustomMinimumSize = new Vector2(stacked ? 0 : 190, 0);
        row.AddChild(text);
        control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(control);
        return row;
    }

    /// <summary>Small explanatory text under a setting.</summary>
    public static Label Hint(string text)
    {
        var label = Label(text, 14, new Color(Art.Cream, 0.7f));
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(360, 0);
        return label;
    }

    /// <summary>A heading in the slab serif.</summary>
    /// <summary>The game's logo: the title, with "Jack's" small at its top left and "Card Game" small at its bottom right, so neither reads as part of the name.</summary>
    public static Control Logo(int size)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", size / 6);
        var prefix = Title(GameInfo.LogoPrefix, size * 2 / 5, Art.Cream);
        prefix.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        row.AddChild(prefix);
        row.AddChild(Title(GameInfo.Title, size));
        var suffix = Title(GameInfo.LogoSuffix, size * 2 / 5, Art.Cream);
        suffix.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        row.AddChild(suffix);
        return row;
    }

    public static Label Title(string text, int size, Color? color = null)
    {
        var label = Label(text, size, color ?? Art.Brass);
        label.AddThemeFontOverride("font", Art.Slab);
        return label;
    }

    /// <summary>The player's text size in percent (ADR 0042); set from <see cref="PlayerSettings.TextScale"/>.</summary>
    public static int TextScale { get; set; } = 100;

    /// <summary>Every font size goes through here, so the text size setting reaches all text (ADR 0033).</summary>
    public static int FontSize(int size) => (int)Math.Round(size * TextScale / 100f);

    /// <summary>
    /// Text as a screen reader should say it (ADR 0048): card labels and suit symbols as words,
    /// controller glyphs as letters, decorative arrows and icons dropped.
    /// </summary>
    public static string Spoken(string text)
    {
        var spoken = CardText.Speakable(text);
        foreach (var (symbol, word) in SpokenSymbols)
        {
            spoken = spoken.Replace(symbol, word);
        }

        return string.Join(' ', spoken.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Replace(" ,", ",");
    }

    private static readonly (string Symbol, string Word)[] SpokenSymbols =
    {
        ("↻", ""), ("↺", ""), ("→", ""), ("☰", ""), ("✕", ""), ("◀", ""), ("▶", ""), ("·", ","),
        ("Ⓐ", "A"), ("Ⓧ", "X"), ("Ⓨ", "Y"),
    };

    /// <summary>Sets a control's text, and the name screen readers use when the text holds symbols.</summary>
    public static void SetText(Label label, string text)
    {
        label.Text = text;
        label.AccessibilityName = SpokenName(text);
    }

    /// <summary>The screen reader name for a text: empty (Godot then reads the text itself) when nothing needs rewording.</summary>
    private static string SpokenName(string text) => Spoken(text) is var spoken && spoken != text ? spoken : "";

    public static Label Label(string text, int size = 16, Color? color = null)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.Off, AccessibilityName = SpokenName(text) };
        label.AddThemeFontSizeOverride("font_size", FontSize(size));
        if (color is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }

        return label;
    }

    public static Button Button(string text, Action onPressed, int size = 16)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.All, AccessibilityName = SpokenName(text) }; // controllers navigate by focus
        button.AddThemeFontSizeOverride("font_size", FontSize(size));
        button.Pressed += onPressed;
        return button;
    }

    /// <summary>A card face as a button. <paramref name="card"/> null draws a card back.</summary>
    public static Button CardButton(Card? card, string? badge = null, bool selected = false, int size = 26) =>
        StyleCard(new Button(), card, badge, selected, size);

    /// <summary>
    /// Turns a button (such as a <see cref="HandCard"/>) into a drawn card: a face, or the back when <paramref name="card"/> is null.
    /// The button keeps handling clicks; a <see cref="CardArt"/> child does the drawing and lifts on hover.
    /// </summary>
    public static T StyleCard<T>(T button, Card? card, string? badge = null, bool selected = false, int size = 26, string? caption = null)
        where T : Button
    {
        button.Text = "";
        button.TooltipText = button.TooltipText.Length > 0 ? button.TooltipText : card is { } c0 ? CardText.Short(c0) : "";
        button.CustomMinimumSize = new Vector2(size * 2.8f, size * 3.9f);
        button.AccessibilityName = card is { } spoken ? CardText.Spoken(spoken) : caption ?? "Face-down card"; // the face is drawn, so name it
        button.AccessibilityDescription = selected ? badge is null ? "Selected" : $"Selected, number {badge} to play" : "";
        button.FocusMode = Control.FocusModeEnum.All;
        foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "focus", "hover_pressed" })
        {
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        var art = new CardArt { Card = card, Badge = badge, Selected = selected, Caption = caption };
        art.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        button.AddChild(art);
        button.MouseEntered += () => art.Hovered = !button.Disabled;
        button.MouseExited += () => art.Hovered = false;
        button.FocusEntered += () => art.Focused = Controller.Active;
        button.FocusExited += () => art.Focused = false;
        return button;
    }

    private static ImageTexture CheckIcon(bool on, float opacity)
    {
        var size = FontSize(18);
        var line = Art.Cream.ToHtml(false);
        var fill = on ? Art.Brass.ToHtml(false) : Art.Walnut.ToHtml(false);
        var tick = on ? $"<path d='M4.5 9.5 L8 13 L14 5.5' fill='none' stroke='#{Art.Ink.ToHtml(false)}' stroke-width='2.5'/>" : "";
        var image = new Image();
        image.LoadSvgFromString(
            $"<svg xmlns='http://www.w3.org/2000/svg' width='18' height='18'><g opacity='{opacity.ToString(System.Globalization.CultureInfo.InvariantCulture)}'>"
            + $"<rect x='1.5' y='1.5' width='15' height='15' rx='3' fill='#{fill}' stroke='#{line}' stroke-width='2'/>{tick}</g></svg>",
            size / 18f);
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>The <see cref="CardArt"/> inside a button made by <see cref="StyleCard{T}"/>.</summary>
    public static CardArt? ArtOf(Button button) => button.GetChildCount() > 0 ? button.GetChild(0) as CardArt : null;

    public static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
