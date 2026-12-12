using System;
using Godot;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>Player preferences that apply to every game: pause length, animation speed, assisted mode by default.</summary>
public partial class SettingsScreen : FitContainer
{
    public event Action? BackRequested;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(520, 0) };
        column.AddThemeConstantOverride("separation", 14);
        column.AddChild(Ui.Title("Settings", 40));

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

        column.AddChild(Ui.Button("Back", () => BackRequested?.Invoke(), 20));
        AddChild(MascotArt.Beside(Ui.PanelOf(column, Ui.Panel), 180));
    }
}
