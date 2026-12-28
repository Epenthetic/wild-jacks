using System;
using Godot;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>
/// The title and new-game screen. Standard games pick a length; custom games also set life points, player count up to
/// <see cref="GameOptions.MaxPlayers"/>, and the rule switches custom games allow (ADR 0030).
/// </summary>
public partial class SetupScreen : FitContainer
{
    private const int LongGameWarningAbove = 1000;
    private const int StandardMaxPlayers = 4;

    private readonly OptionButton _type = new();
    private readonly OptionButton _players = new();
    private readonly OptionButton _length = new();
    private readonly SpinBox _life = new() { MinValue = 50, MaxValue = GameOptions.MaxLifePoints, Step = 50, Value = 500 };
    private readonly Label _lifeWarning = Ui.Hint($"Games over {LongGameWarningAbove} life points may take a very long time.");
    private readonly CheckBox _mixed = new() { Text = "Allow mixed power-card stacks", ButtonPressed = true };
    private readonly CheckBox _sevenEightNine = new() { Text = "Allow 7s with 8s, and 9s to end attacks", ButtonPressed = true };
    private readonly CheckBox _reminders = new() { Text = "Remind players to announce" };
    private readonly CheckBox _sneak = new() { Text = "Sneak cards (experienced players)" };
    private readonly CheckBox _assisted = new() { Text = "Assisted mode (reminders and warnings)" };
    private readonly VBoxContainer _custom = new() { Visible = false };
    private readonly HBoxContainer _lengthRow = new();
    private readonly Label _landscapeNote = Ui.Hint($"Tables of more than {Device.MaxPortraitPlayers} players play in landscape.");

    /// <summary>Raised with the chosen options, player count, and whether assisted mode is on.</summary>
    public event Action<GameOptions, int, bool>? StartRequested;

    public event Action? RulesRequested;

    public event Action? PracticeRequested;

    public event Action? SettingsRequested;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var upright = Device.Phone && Device.Portrait;
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(upright ? 0 : 460, 0) };
        column.AddThemeConstantOverride("separation", 12);

        // Upright, the logo keeps one size whatever the text size, so it fits the width: it's the name, not text to read.
        column.AddChild(Ui.Logo(upright ? 40 * 100 / Ui.TextScale : 56));
        column.AddChild(Ui.Label("You against computer opponents", 18));
        if (upright)
        {
            foreach (var box in new[] { _mixed, _sevenEightNine, _reminders, _sneak, _assisted })
            {
                box.AutowrapMode = TextServer.AutowrapMode.WordSmart; // long labels wrap instead of widening the page
            }
        }

        _type.AddItem("Standard game", 0);
        _type.AddItem("Custom game", 1);
        _type.ItemSelected += _ => OnTypeChanged();
        column.AddChild(Ui.Row("Game", _type));
        column.AddChild(Ui.Row("Players", _players));
        _players.ItemSelected += _ => UpdateLandscapeNote();
        _landscapeNote.Visible = false;
        column.AddChild(_landscapeNote);

        _length.AddItem("Quick (250)", 0);
        _length.AddItem("Standard (500)", 1);
        _length.AddItem("Long (750)", 2);
        _length.Selected = 0;
        _lengthRow.AddChild(Ui.Row("Life points", _length));
        _lengthRow.GetChild<Control>(0).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        column.AddChild(_lengthRow);

        _custom.AddThemeConstantOverride("separation", 8);
        _custom.AddChild(Ui.Row("Life points", _life));
        _life.ValueChanged += _ => _lifeWarning.Visible = _life.Value > LongGameWarningAbove;
        _lifeWarning.Visible = false;
        _lifeWarning.AddThemeColorOverride("font_color", Ui.Warning);
        _custom.AddChild(_lifeWarning);
        _custom.AddChild(_mixed);
        _custom.AddChild(_sevenEightNine);
        _custom.AddChild(_reminders);
        _custom.AddChild(_sneak);
        column.AddChild(_custom);

        _assisted.ButtonPressed = PlayerSettings.Assisted;
        column.AddChild(_assisted);
        column.AddChild(Ui.Button("Start game", Start, 22));

        var links = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        links.AddThemeConstantOverride("separation", 12);
        links.AddChild(Ui.Button("Practice round", () => PracticeRequested?.Invoke(), 18));
        links.AddChild(Ui.Button("Rules", () => RulesRequested?.Invoke(), 18));
        links.AddChild(Ui.Button("Settings", () => SettingsRequested?.Invoke(), 18));
        column.AddChild(links);
        if (!PlayerSettings.PracticeDone)
        {
            var hint = Ui.Hint("New here? Play the practice round first: one short round, one step at a time.");
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            column.AddChild(hint);
        }

        FillPlayers(StandardMaxPlayers, selected: 4);

        SetContent(MascotArt.Beside(Ui.PanelOf(column, Ui.Panel), says: GameInfo.Greeting));
    }

    /// <summary>
    /// Phones: tables bigger than <see cref="Device.MaxPortraitPlayers"/> always play in landscape, so say so when one is
    /// picked and the screen otherwise follows the phone or stands upright (ADR 0062).
    /// </summary>
    private void UpdateLandscapeNote() =>
        _landscapeNote.Visible = Device.Phone && _players.GetSelectedId() > Device.MaxPortraitPlayers
            && PlayerSettings.TableOrientation != TableOrientation.Landscape;

    private bool IsCustom => _type.GetSelectedId() == 1;

    /// <summary>Switches to the custom-game options (also used by the screenshot tool).</summary>
    public void ShowCustom()
    {
        _type.Selected = 1;
        OnTypeChanged();
    }

    private void OnTypeChanged()
    {
        _custom.Visible = IsCustom;
        _lengthRow.Visible = !IsCustom;
        var current = _players.GetSelectedId();
        FillPlayers(IsCustom ? GameOptions.MaxPlayers : StandardMaxPlayers, Math.Min(current, IsCustom ? GameOptions.MaxPlayers : StandardMaxPlayers));
    }

    private void FillPlayers(int max, int selected)
    {
        _players.Clear();
        for (var n = 2; n <= max; n++)
        {
            _players.AddItem($"{n} players", n);
        }

        _players.Selected = _players.GetItemIndex(selected);
        UpdateLandscapeNote();
    }

    private void Start()
    {
        GameOptions options;
        if (IsCustom)
        {
            options = GameOptions.Custom((int)_life.Value) with
            {
                AllowMixedPowerStacks = _mixed.ButtonPressed,
                AllowSevenEightNineStacks = _sevenEightNine.ButtonPressed,
                AnnouncementReminders = _reminders.ButtonPressed,
                SneakCardsAllowed = _sneak.ButtonPressed,
            };
        }
        else
        {
            options = _length.GetSelectedId() switch
            {
                0 => GameOptions.Quick,
                2 => GameOptions.Long,
                _ => GameOptions.Standard,
            };
        }

        if (_assisted.ButtonPressed)
        {
            options = options with { AnnouncementReminders = true };
        }

        options = options with { TurnReactionDelay = TimeSpan.FromSeconds(PlayerSettings.PauseSeconds) };
        StartRequested?.Invoke(options, _players.GetSelectedId(), _assisted.ButtonPressed);
    }
}
