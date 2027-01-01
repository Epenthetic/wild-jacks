using System;
using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;
using WildJacks.Core.Updates;

namespace WildJacks.Game;

/// <summary>
/// Player preferences that apply to every game, in two columns: play (pause, animation, assisted mode, orientation,
/// tips, the frame rate readout) and
/// accessibility (text size, card colors and contrast, vibration) with updates. Opened from the in-match menu
/// (<see cref="InGame"/>), it shows only the settings that are safe mid-game.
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

    /// <summary>Raised after the card colors or high-contrast setting changes, so cards on screen can repaint.</summary>
    public event Action? CardLookChanged;

    /// <summary>Raised after first-time tips are turned on or off.</summary>
    public event Action? TipsChanged;

    /// <summary>
    /// Opened from the in-match menu: hides the settings that only apply when a game is set up (assisted mode, screen
    /// orientation) and the Updates section.
    /// </summary>
    public bool InGame { get; init; }

    private OptionButton _textScale = null!;

    /// <summary>Gives focus to the text size choice (after the screen was rebuilt for a new size).</summary>
    public void FocusTextScale() => _textScale.GrabFocus();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 14);
        page.AddChild(Ui.Title("Settings", 40));
        // A phone held upright has no room for two columns side by side.
        var columns = new BoxContainer { Vertical = Device.Phone && Device.Portrait };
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
        column.AddChild(Ui.Hint(InGame
            ? "Time to follow what the computer players do, and to call a Lock. A change applies from the next game."
            : "Time to follow what the computer players do, and to call a Lock."));

        var animation = new OptionButton();
        foreach (var speed in Enum.GetValues<AnimationSpeed>())
        {
            animation.AddItem(speed.ToString(), (int)speed);
        }

        animation.Selected = (int)PlayerSettings.Animation;
        animation.ItemSelected += i => PlayerSettings.Animation = (AnimationSpeed)animation.GetItemId((int)i);
        column.AddChild(Ui.Row("Card animation", animation));

        if (Device.Phone && !InGame)
        {
            var orientation = new OptionButton();
            orientation.AddItem("Auto", (int)TableOrientation.Auto);
            orientation.AddItem("Portrait", (int)TableOrientation.Portrait);
            orientation.AddItem("Landscape", (int)TableOrientation.Landscape);
            orientation.Selected = orientation.GetItemIndex((int)PlayerSettings.TableOrientation);
            orientation.ItemSelected += i =>
            {
                PlayerSettings.TableOrientation = (TableOrientation)orientation.GetItemId((int)i);
                Device.AllowPortrait(true); // the menus follow it at once (ADR 0062)
            };
            column.AddChild(Ui.Row("Screen orientation", orientation));
            column.AddChild(Ui.Hint(OrientationHint));
        }

        if (!InGame)
        {
            var assisted = new CheckBox { Text = "Assisted mode for new games", ButtonPressed = PlayerSettings.Assisted };
            assisted.Toggled += on => PlayerSettings.Assisted = on;
            column.AddChild(assisted);
            column.AddChild(Ui.Hint("Reminds you to announce, and warns before a stack that would come back to hit you."));
        }

        var tips = new CheckBox { Text = "First-time tips", ButtonPressed = PlayerSettings.Tips };
        tips.Toggled += on =>
        {
            PlayerSettings.Tips = on;
            TipsChanged?.Invoke();
        };
        column.AddChild(tips);
        column.AddChild(Ui.Hint("Short notes the first time something comes up in a game. Turn off and on to see them all again."));

        var frameRate = new CheckBox { Text = "Show frame rate", ButtonPressed = PlayerSettings.ShowFrameRate };
        frameRate.Toggled += on => PlayerSettings.ShowFrameRate = on;
        column.AddChild(frameRate);
        column.AddChild(Ui.Hint("Frames per second and the slowest frame of the last 5 seconds, in a corner of the screen."));

        column = Column(columns, "Accessibility");
        _textScale = new OptionButton();
        var textScale = _textScale;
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

        var sample = SampleCards();
        var cardColors = new OptionButton();
        foreach (var mode in CardPalettes.Modes)
        {
            cardColors.AddItem(CardPalettes.DisplayName(mode), (int)mode);
        }

        cardColors.Selected = cardColors.GetItemIndex((int)PlayerSettings.CardColors);
        var cardColorsHint = Ui.Hint(CardPalettes.Hint(PlayerSettings.CardColors));
        cardColors.ItemSelected += i =>
        {
            Art.CardColors = PlayerSettings.CardColors = (CardColors)cardColors.GetItemId((int)i);
            cardColorsHint.Text = CardPalettes.Hint(Art.CardColors);
            Redraw(sample);
            CardLookChanged?.Invoke();
        };
        var cardColorsRow = Ui.Row("Card colors", cardColors);
        cardColorsRow.Vertical |= Device.Phone; // the longest name doesn't fit beside the label in a phone column
        column.AddChild(cardColorsRow);
        column.AddChild(cardColorsHint);

        var contrast = new CheckBox { Text = "High-contrast cards", ButtonPressed = PlayerSettings.HighContrastCards };
        contrast.Toggled += on =>
        {
            Art.HighContrastCards = PlayerSettings.HighContrastCards = on;
            Redraw(sample);
            CardLookChanged?.Invoke();
        };
        column.AddChild(contrast);
        column.AddChild(Ui.Hint("White cards with large numbers and darker suits."));
        column.AddChild(sample);

        var vibration = new OptionButton();
        foreach (var level in Enum.GetValues<Vibration>())
        {
            vibration.AddItem(level.ToString(), (int)level);
        }

        vibration.Selected = (int)PlayerSettings.Vibration;
        vibration.ItemSelected += i => PlayerSettings.Vibration = (Vibration)vibration.GetItemId((int)i);
        column.AddChild(Ui.Row("Vibration", vibration));
        column.AddChild(Ui.Hint("Phones and controllers: your turn, an attack on you, a penalty, a Lock or Slam."));

        if (!InGame)
        {
            column.AddChild(Ui.Title("Updates", 26));
            column.AddChild(Ui.Hint($"Installed version: {Updates.InstalledVersion}"));
            var updates = new HFlowContainer(); // the buttons wrap onto a second line where the column is narrow
            updates.AddThemeConstantOverride("h_separation", 12);
            updates.AddThemeConstantOverride("v_separation", 12);
            if (Updates.CheckEnabled)
            {
                AddUpdateCheck(column, updates);
            }
            else
            {
                AddTestBuildButton(updates);
            }

            updates.AddChild(Ui.Button("All versions", () => OS.ShellOpen(Updates.AllReleasesUrl), 18));
            column.AddChild(updates);
            column.AddChild(Ui.Hint("Opens GitHub in your browser. Install the download over this version."));
            if (Updates.CheckEnabled)
            {
                column.AddChild(Ui.Hint("To check for updates, the game asks GitHub which version is newest. Nothing else is sent."));
            }
        }

        page.AddChild(Ui.Button("Back", () => BackRequested?.Invoke(), 20));
        SetContent(MascotArt.Beside(Ui.PanelOf(page, Ui.Panel), 150));
    }

    /// <summary>What the orientation setting covers, for Settings and the first-launch screen.</summary>
    public static string OrientationHint =>
        $"Auto turns with the phone. This covers the menus and games of up to {Device.MaxPortraitPlayers} players; bigger tables play in landscape.";

    private void RaiseTextScaleChanged() => TextScaleChanged?.Invoke();

    /// <summary>
    /// The update check's line and single download path (a newer version, or the fallback if the check fails).
    /// Shows "Checking for updates…"
    /// until the result comes (at once when a recent one is cached); screen readers hear the result (a live region).
    /// A result that comes after this screen closed is ignored.
    /// </summary>
    private void AddUpdateCheck(VBoxContainer column, HFlowContainer buttons)
    {
        var status = Ui.Label(UpdateCheck.CheckingText, 18);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        status.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        column.AddChild(status);
        Updates.Check(this, result =>
        {
            if (!IsInstanceValid(this) || !IsInsideTree() || !IsInstanceValid(status) || !IsInstanceValid(buttons))
            {
                return; // Settings closed (or was rebuilt) before the answer came
            }

            Ui.SetText(status, UpdateCheck.Describe(result));
            if (result is UpdateResult.NewerAvailable newer)
            {
                status.AddThemeColorOverride("font_color", Ui.Highlight);
                var url = newer.Url; // Core accepts only this repository's release files, else the release page
                AddDownloadButton(buttons, UpdateCheck.DownloadLabel(newer), url);
            }
            else if (result is UpdateResult.Failed)
            {
                AddTestBuildButton(buttons);
            }
        });
    }

    private static void AddTestBuildButton(HFlowContainer buttons)
    {
        if (Updates.LatestDownloadUrl is { } latest)
        {
            AddDownloadButton(buttons, "Download newest test build", latest);
        }
    }

    private static void AddDownloadButton(HFlowContainer buttons, string title, string url)
    {
        var download = Ui.Button(title, () => OS.ShellOpen(url), 18);
        buttons.AddChild(download);
        buttons.MoveChild(download, 0); // before All versions, even when the check finishes after the page opens
    }

    /// <summary>One card of each suit, to show what the card settings do.</summary>
    private static HBoxContainer SampleCards()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        foreach (var card in new[] { Card.Of(Rank.Ten, Suit.Hearts), Card.Of(Rank.Seven, Suit.Spades), Card.Of(Rank.Queen, Suit.Diamonds), Card.Of(Rank.Four, Suit.Clubs) })
        {
            row.AddChild(new CardArt { Card = card, CustomMinimumSize = new Vector2(62, 86) });
        }

        return row;
    }

    private static void Redraw(HBoxContainer cards)
    {
        foreach (var child in cards.GetChildren())
        {
            ((CardArt)child).QueueRedraw();
        }
    }

    private static VBoxContainer Column(BoxContainer columns, string heading)
    {
        // Phones: the columns share the screen's width (or the whole width, one under the other, when upright).
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(Device.Phone ? 0 : 440, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 12);
        column.AddChild(Ui.Title(heading, 26));
        columns.AddChild(column);
        return column;
    }
}
