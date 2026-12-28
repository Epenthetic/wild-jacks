using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// "Before you play": shown once, on a fresh install, before the main menu (ADR 0062; the rule is in
/// <see cref="WildJacks.Core.Play.FirstLaunch"/>). Picks the text size, which the screen previews at once by being
/// rebuilt at that size, and on phones the screen orientation, which applies at once. Start saves that it's done.
/// </summary>
public partial class FirstRunScreen : FitContainer
{
    /// <summary>Raised by Start.</summary>
    public event Action? Finished;

    /// <summary>Raised (deferred) after the text size changes; the owner rebuilds the theme and this screen.</summary>
    public event Action? TextScaleChanged;

    private readonly List<Button> _sizes = new();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(Device.Phone && Device.Portrait ? 0 : 480, 0) };
        column.AddThemeConstantOverride("separation", 12);
        column.AddChild(Ui.Title("Before you play", 40));

        column.AddChild(Ui.Title("Text size", 26));
        foreach (var button in Choices(PlayerSettings.TextScales.Select(p => ($"{p}%", p)), PlayerSettings.TextScale, "Text size", column))
        {
            _sizes.Add(button.Button);
            var percent = button.Value;
            button.Button.Pressed += () =>
            {
                if (PlayerSettings.TextScale != percent)
                {
                    PlayerSettings.TextScale = percent;
                    CallDeferred(MethodName.RaiseTextScaleChanged); // not while the button is still handling the press
                }
            };
        }

        column.AddChild(Ui.Hint("This screen shows the size you pick."));

        if (Device.Phone)
        {
            column.AddChild(Ui.Title("Screen orientation", 26));
            var options = new[] { ("Auto", (int)TableOrientation.Auto), ("Portrait", (int)TableOrientation.Portrait), ("Landscape", (int)TableOrientation.Landscape) };
            foreach (var button in Choices(options, (int)PlayerSettings.TableOrientation, "Screen orientation", column))
            {
                var orientation = (TableOrientation)button.Value;
                button.Button.Pressed += () =>
                {
                    PlayerSettings.TableOrientation = orientation;
                    Device.AllowPortrait(true); // applies at once
                };
            }

            column.AddChild(Ui.Hint(SettingsScreen.OrientationHint));
        }

        column.AddChild(Ui.Hint("You can change these any time in Settings."));
        var start = Ui.Button("Start", () => Finished?.Invoke(), 22);
        Touch(start);
        column.AddChild(start);
        SetContent(MascotArt.Beside(Ui.PanelOf(column, Ui.Panel), 150));
    }

    /// <summary>Focus starts on the chosen text size (also after the screen is rebuilt for a new size).</summary>
    public void FocusDefault()
    {
        if (_sizes.FirstOrDefault(b => b.ButtonPressed) is { } chosen)
        {
            chosen.GrabFocus();
        }
    }

    private void RaiseTextScaleChanged() => TextScaleChanged?.Invoke();

    /// <summary>A row of toggle buttons, one pressed at a time: a choice that shows every option at once.</summary>
    private static List<(Button Button, int Value)> Choices(IEnumerable<(string Text, int Value)> options, int selected, string name, VBoxContainer column)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        var group = new ButtonGroup();
        var buttons = new List<(Button, int)>();
        foreach (var (text, value) in options)
        {
            var button = Ui.Button(text, () => { }, 20);
            button.ToggleMode = true;
            button.ButtonGroup = group;
            button.ButtonPressed = value == selected;
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.AccessibilityName = $"{name} {Ui.Spoken(text)}";
            Touch(button);
            row.AddChild(button);
            buttons.Add((button, value));
        }

        column.AddChild(row);
        return buttons;
    }

    /// <summary>On phones, buttons get a fingertip-sized minimum height (ADR 0036).</summary>
    private static void Touch(Control button)
    {
        if (Device.Phone)
        {
            button.CustomMinimumSize = new Vector2(button.CustomMinimumSize.X, Math.Max(button.CustomMinimumSize.Y, 58));
        }
    }
}
