using System;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// The in-match menu: a modal overlay above the table with Resume, Rules, Settings (the settings that are safe mid-game)
/// and Leave game, which asks first. The table pauses while it's open: the menu pauses the scene tree, and only this
/// overlay keeps running (<see cref="Node.ProcessModeEnum.Always"/>), so computer turns, timers, countdowns and effects
/// stop exactly where they were.
/// </summary>
public partial class TableMenu : Control
{
    /// <summary>The pages the menu can show.</summary>
    public enum Page
    {
        Home,
        Rules,
        Settings,
        ConfirmLeave,
    }

    private readonly bool _compact = Device.Phone;
    private readonly CenterContainer _home = new();
    private readonly CenterContainer _confirm = new();
    private readonly Control _sub = new();
    private Button _resume = null!, _rules = null!, _settings = null!, _leave = null!, _cancelLeave = null!;
    private SceneTree? _pausedTree;

    public TableMenu()
    {
        ProcessMode = ProcessModeEnum.Always; // runs while the table is paused
        Visible = false;
        AccessibilityName = "Game menu";
    }

    /// <summary>Raised after the menu closes and the game goes on.</summary>
    public event Action? Resumed;

    /// <summary>Raised when the player confirms leaving; the menu has already closed and unpaused.</summary>
    public event Action? LeaveConfirmed;

    /// <summary>Raised (deferred) after the text size changes; the owner rebuilds the theme and the table.</summary>
    public event Action? TextScaleChanged;

    /// <summary>Raised when the four-color deck or high-contrast setting changes, so drawn cards repaint.</summary>
    public event Action? CardLookChanged;

    /// <summary>Raised when first-time tips are turned on or off.</summary>
    public event Action? TipsChanged;

    /// <summary>Says a line to screen readers through the table's announcer (ADR 0048).</summary>
    public Action<string>? Announce { get; set; }

    public bool IsOpen => Visible;

    public Page Current { get; private set; } = Page.Home;

    /// <summary>The settings page while it is shown.</summary>
    public SettingsScreen? Settings { get; private set; }

    /// <summary>After the table is rebuilt for a new text size, focus goes back to the text size choice.</summary>
    public bool FocusTextScaleOnOpen { get; set; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop; // modal: the table underneath takes no clicks or taps
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.6f), MouseFilter = MouseFilterEnum.Ignore };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(shade);

        _home.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _home.AddChild(BuildHome());
        AddChild(_home);

        _confirm.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _confirm.AddChild(BuildConfirm());
        AddChild(_confirm);

        _sub.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_sub);
        ShowPage(Current);
    }

    public override void _ExitTree()
    {
        Unpause(); // leaving the table (or rebuilding it) must never leave the rest of the game paused
    }

    private Control BuildHome()
    {
        var font = _compact ? 22 : 20;
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(_compact ? 340 : 300, 0) };
        column.AddThemeConstantOverride("separation", 10);
        column.AddChild(Ui.Title("Menu", _compact ? 34 : 32));
        column.AddChild(Ui.Label("The game is paused.", _compact ? 18 : 16, new Color(Art.Cream, 0.8f)));
        _resume = Touch(Ui.Button("Resume", Close, font));
        _rules = Touch(Ui.Button("Rules", () => ShowPage(Page.Rules), font));
        _settings = Touch(Ui.Button("Settings", () => ShowPage(Page.Settings), font));
        _leave = Touch(Ui.Button("Leave game", () => ShowPage(Page.ConfirmLeave), font));
        foreach (var button in new[] { _resume, _rules, _settings, _leave })
        {
            column.AddChild(button);
        }

        var panel = Ui.PanelOf(column, Ui.Panel, Ui.Highlight);
        panel.AccessibilityName = "Game menu";
        ((StyleBoxFlat)panel.GetThemeStylebox("panel")).SetContentMarginAll(_compact ? 18 : 22);
        return panel;
    }

    private Control BuildConfirm()
    {
        var font = _compact ? 22 : 20;
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 14);
        column.AddChild(Ui.Label("Leave this game? It can't be resumed.", _compact ? 22 : 20, Ui.Highlight));
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        var leave = Touch(Ui.Button("Leave", ConfirmLeave, font));
        _cancelLeave = Touch(Ui.Button("Cancel", () => ShowPage(Page.Home, _leave), font));
        foreach (var button in new[] { leave, _cancelLeave })
        {
            button.CustomMinimumSize = new Vector2(140, button.CustomMinimumSize.Y);
            buttons.AddChild(button);
        }

        column.AddChild(buttons);
        var panel = Ui.PanelOf(column, Ui.Panel, Ui.Highlight);
        panel.AccessibilityName = "Leave this game?";
        ((StyleBoxFlat)panel.GetThemeStylebox("panel")).SetContentMarginAll(_compact ? 18 : 22);
        return panel;
    }

    /// <summary>Opens the menu (on <paramref name="page"/>) and pauses the table.</summary>
    public void Open(Page page = Page.Home)
    {
        if (!IsOpen)
        {
            Visible = true;
            Pause();
            Announce?.Invoke("Game menu. The game is paused.");
        }

        ShowPage(page);
    }

    /// <summary>Closes the menu and lets the game go on exactly where it stopped.</summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        HideMenu(); // before Resumed, so focus can go back to the table
        Unpause();
        Announce?.Invoke("Game resumed.");
        Resumed?.Invoke();
    }

    private void ConfirmLeave()
    {
        HideMenu();
        Unpause();
        LeaveConfirmed?.Invoke();
    }

    private void HideMenu()
    {
        ShowSub(null);
        Current = Page.Home;
        Visible = false;
    }

    private void Pause()
    {
        if (IsInsideTree())
        {
            _pausedTree = GetTree();
            _pausedTree.Paused = true;
        }
    }

    private void Unpause()
    {
        if (_pausedTree is not null)
        {
            _pausedTree.Paused = false;
            _pausedTree = null;
        }
    }

    /// <summary>Shows one page of the menu and moves focus onto it (Resume on the home page, unless told otherwise).</summary>
    public void ShowPage(Page page, Control? focus = null)
    {
        Current = page;
        _home.Visible = page == Page.Home;
        _confirm.Visible = page == Page.ConfirmLeave;
        switch (page)
        {
            case Page.Rules:
                var rules = new RulesScreen();
                rules.BackRequested += () => ShowPage(Page.Home, _rules);
                ShowSub(rules);
                break;
            case Page.Settings:
                var settings = new SettingsScreen { InGame = true };
                settings.BackRequested += () => ShowPage(Page.Home, _settings);
                settings.TextScaleChanged += () => TextScaleChanged?.Invoke();
                settings.CardLookChanged += () => CardLookChanged?.Invoke();
                settings.TipsChanged += () => TipsChanged?.Invoke();
                ShowSub(settings);
                Settings = settings;
                break;
            default:
                ShowSub(null);
                break;
        }

        if (IsOpen && IsInsideTree())
        {
            Callable.From(() => FocusPage(focus)).CallDeferred(); // after the page is laid out
            if (page == Page.ConfirmLeave)
            {
                Announce?.Invoke("Leave this game? It can't be resumed.");
            }
        }
    }

    private void ShowSub(Control? page)
    {
        Settings = null;
        Ui.Clear(_sub);
        _sub.Visible = page is not null;
        if (page is not null)
        {
            _sub.AddChild(page);
        }
    }

    /// <summary>Gives focus to the current page's starting control.</summary>
    public void FocusDefault() => FocusPage(null);

    /// <summary>The phone turned: the Rules and Settings pages are built for one orientation, so build them again.</summary>
    public void Relayout()
    {
        if (IsOpen && Current is Page.Rules or Page.Settings)
        {
            ShowPage(Current);
        }
    }

    private void FocusPage(Control? preferred)
    {
        if (!IsOpen)
        {
            return;
        }

        switch (Current)
        {
            case Page.Home:
                Controller.Focus(preferred is not null && IsInstanceValid(preferred) ? preferred : _resume, _home);
                break;
            case Page.ConfirmLeave:
                Controller.Focus(_cancelLeave, _confirm); // the safe choice first
                break;
            case Page.Settings when FocusTextScaleOnOpen && Settings is { } settings:
                FocusTextScaleOnOpen = false;
                settings.FocusTextScale();
                break;
            default:
                Controller.FocusFirst(_sub);
                break;
        }
    }

    /// <summary>The table is paused, so it doesn't see input: the menu keeps noting which kind of input is in use (ADR 0043).</summary>
    public override void _Input(InputEvent e)
    {
        if (IsOpen && GetTree().Paused)
        {
            Controller.Observe(e); // Main, which normally does this, is paused too
        }
    }

    /// <summary>Esc or B steps back a page or closes the menu; the controller's Start button closes it from any page.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (!IsOpen)
        {
            return;
        }

        var start = e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Start };
        if (!start && !e.IsActionPressed("ui_cancel"))
        {
            return;
        }

        // The rules and settings pages see Esc and B first and go back here themselves.
        if (Current == Page.ConfirmLeave && !start)
        {
            ShowPage(Page.Home, _leave);
        }
        else
        {
            Close();
        }

        AcceptEvent();
    }

    /// <summary>On phones, buttons get a fingertip-sized minimum height (at least 58 logical pixels).</summary>
    private T Touch<T>(T button) where T : Control
    {
        if (_compact)
        {
            button.CustomMinimumSize = new Vector2(button.CustomMinimumSize.X, Math.Max(button.CustomMinimumSize.Y, 58));
        }

        return button;
    }
}
