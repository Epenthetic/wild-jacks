using System;
using Godot;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>
/// Player preferences that apply to every game, in two columns: play (pause, animation, assisted mode, orientation) and
/// accessibility (text size, four-color deck, vibration) with updates.
/// </summary>
public partial class SettingsScreen : FitContainer
{
    public event Action? BackRequested;

    /// <summary>B on a controller (or Escape) goes back, like the Back button.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel"))
        {
            AcceptEvent();
            BackRequested?.Invoke();
        }
    }

    /// <summary>Raised after the text size changes; the owner rebuilds the theme and this screen.</summary>
    public event Action? TextScaleChanged;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 14);
        page.AddChild(Ui.Title("Settings", 40));
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 32);
        page.AddChild(columns);
        var column = Column(columns, "Play");

        var pause = new OptionButton();
        for (var s = (int)GameOptions.MinTurnReactionDelay.TotalSeconds; s <= (int)GameOptions.MaxTurnReactionDelay.TotalSeconds; s++)
        {
            pause.AddItem($"{s} seconds", s);
        }

        pause.Selected = pause.GetItemIndex(PlayerSettings.PauseSeconds);
        pause.ItemSelected += i => PlayerSettings.PauseSeconds = pause.GetItemId((int)i);
        column.AddChild(Ui.Row("Pause between plays", pause));
        column.AddChild(Ui.Hint("Time to follow what the computer players do, and to call a Lock."));

        var animation = new OptionButton();
        foreach (var speed in Enum.GetValues<AnimationSpeed>())
        {
            animation.AddItem(speed.ToString(), (int)speed);
        }

        animation.Selected = (int)PlayerSettings.Animation;
        animation.ItemSelected += i => PlayerSettings.Animation = (AnimationSpeed)animation.GetItemId((int)i);
        column.AddChild(Ui.Row("Card animation", animation));

        if (Device.Phone)
        {
            var orientation = new OptionButton();
            orientation.AddItem("Turn with the phone", (int)TableOrientation.Auto);
            orientation.AddItem("Always landscape", (int)TableOrientation.Landscape);
            orientation.AddItem("Always portrait", (int)TableOrientation.Portrait);
            orientation.Selected = orientation.GetItemIndex((int)PlayerSettings.TableOrientation);
            orientation.ItemSelected += i => PlayerSettings.TableOrientation = (TableOrientation)orientation.GetItemId((int)i);
            column.AddChild(Ui.Row("Table orientation", orientation));
            column.AddChild(Ui.Hint($"For games of up to {Device.MaxPortraitPlayers} players. Bigger tables and the menus stay landscape."));
        }

        var assisted = new CheckBox { Text = "Assisted mode for new games", ButtonPressed = PlayerSettings.Assisted };
        assisted.Toggled += on => PlayerSettings.Assisted = on;
        column.AddChild(assisted);
        column.AddChild(Ui.Hint("Reminds you to announce, and warns before a stack that would come back to hit you."));

        var tips = new CheckBox { Text = "First-time tips", ButtonPressed = PlayerSettings.Tips };
        tips.Toggled += on => PlayerSettings.Tips = on;
        column.AddChild(tips);
        column.AddChild(Ui.Hint("Short notes the first time something comes up in a game. Turn off and on to see them all again."));

        column = Column(columns, "Accessibility");
        var textScale = new OptionButton();
        foreach (var percent in PlayerSettings.TextScales)
        {
            textScale.AddItem($"{percent}%", percent);
        }

        textScale.Selected = textScale.GetItemIndex(PlayerSettings.TextScale);
        textScale.ItemSelected += i =>
        {
            PlayerSettings.TextScale = textScale.GetItemId((int)i);
            CallDeferred(MethodName.RaiseTextScaleChanged); // not while the dropdown is still handling the click
        };
        column.AddChild(Ui.Row("Text size", textScale));

        var fourColor = new CheckBox { Text = "Four-color deck", ButtonPressed = PlayerSettings.FourColorDeck };
        fourColor.Toggled += on => Art.FourColorDeck = PlayerSettings.FourColorDeck = on;
        column.AddChild(fourColor);
        column.AddChild(Ui.Hint("Diamonds blue and clubs green, so no two suits share a color."));

        var vibration = new OptionButton();
        foreach (var level in Enum.GetValues<Vibration>())
        {
            vibration.AddItem(level.ToString(), (int)level);
        }

        vibration.Selected = (int)PlayerSettings.Vibration;
        vibration.ItemSelected += i => PlayerSettings.Vibration = (Vibration)vibration.GetItemId((int)i);
        column.AddChild(Ui.Row("Vibration", vibration));
        column.AddChild(Ui.Hint("Phones and controllers: your turn, an attack on you, a penalty, a Lock or Slam."));

        column.AddChild(Ui.Title("Updates", 26));
        column.AddChild(Ui.Hint($"Installed version: {Updates.InstalledVersion}"));
        var updates = new HBoxContainer();
        updates.AddThemeConstantOverride("separation", 12);
        if (Updates.LatestDownloadUrl is { } latest)
        {
            updates.AddChild(Ui.Button("Download latest", () => OS.ShellOpen(latest), 18));
        }

        updates.AddChild(Ui.Button("All versions", () => OS.ShellOpen(Updates.AllReleasesUrl), 18));
        column.AddChild(updates);
        column.AddChild(Ui.Hint("Opens GitHub in your browser (sign in first). Install the download over this version."));

        page.AddChild(Ui.Button("Back", () => BackRequested?.Invoke(), 20));
        AddChild(MascotArt.Beside(Ui.PanelOf(page, Ui.Panel), 150));
    }

    private void RaiseTextScaleChanged() => TextScaleChanged?.Invoke();

    private static VBoxContainer Column(HBoxContainer columns, string heading)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(440, 0) };
        column.AddThemeConstantOverride("separation", 12);
        column.AddChild(Ui.Title(heading, 26));
        columns.AddChild(column);
        return column;
    }
}
