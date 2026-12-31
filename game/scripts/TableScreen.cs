using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>
/// The playing table for one human against computer players. Draws a <see cref="TableView"/> (hidden information is
/// already filtered there) and sends the human's choices to <see cref="LocalTable"/>. Rebuilds only when the game changes.
/// </summary>
public partial class TableScreen : Control
{
    private readonly LocalTable _table = null!;
    private readonly List<Card> _selected = new(); // in click order: the order cards are played
    private int _selectionVersion;
    private int _signature = int.MinValue;
    private IReadOnlyList<Card>? _awaitingSuitFor;

    private readonly HFlowContainer _seats = new();
    private readonly CardArt _pileCard = new() { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _tableInfo = Ui.Label("", 16);
    private readonly Label _turnInfo = Ui.Label("", 20, Ui.Highlight);
    private readonly Label _status = Ui.Label("", 16, Ui.Warning);

    /// <summary>
    /// Says new table log lines and turn changes to screen readers (ADR 0048). Invisible: the log already shows them.
    /// </summary>
    private readonly Label _announcer = new() { Modulate = Colors.Transparent, MouseFilter = MouseFilterEnum.Ignore, AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite };

    /// <summary>The last turn situation announced, so countdowns in the turn line don't repeat it.</summary>
    private string _announcedTurn = "";
    private readonly HBoxContainer _hand = new();
    private readonly ScrollContainer _handScroll = new() { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly HBoxContainer _suitRow = new() { Visible = false };
    private readonly VBoxContainer _plays = new();
    private readonly RichTextLabel _log = new() { ScrollFollowing = true, SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly CheckBox _withLastCard = new() { Text = "Say \"Last card\" with this play" };
    private readonly CheckBox _withLock = new() { Text = "Call \"Lock\" with this play" };
    private readonly MenuButton _callOut = new() { Text = "Call out ▾", Flat = false };
    private readonly MenuButton _display = new() { Text = "Hand display ▾", Flat = false };
    private readonly CenterContainer _overlay = new() { Visible = false };
    private readonly CenterContainer _outPrompt = new() { Visible = false };
    private readonly Label _nextRound = Ui.Label("", 16, Ui.Highlight);
    private bool _keepWatching;

    // Animation (ADR 0031): effects read new log events; the pile keeps its old card until flying cards land.
    private readonly TableFx _fx = new();
    private readonly Dictionary<int, Control> _seatPanels = new();
    private readonly Dictionary<Card, (double Start, double End)> _flips = new();
    private Round? _fxRound;
    private int _fxIndex;
    private int _pileFlights;
    private Card? _pileTarget;
    private double _clock;
    private double _busyUntil; // effects queue behind each other, so a deal finishes before the first play flies
    private Button _play = null!, _draw = null!, _endTurn = null!, _accept = null!;

    // Phone layout (ADR 0036): no side panel; plays, log and hand tools move to a drawer opened from "More".
    private readonly bool _compact = Device.Phone;
    private readonly Label _lastPlay = Ui.Label("", 16, new Color(Art.Cream, 0.85f));
    private readonly Control _drawer = new() { Visible = false };
    private Button _sayLastCard = null!, _sayLock = null!, _more = null!;

    // The in-match menu: "☰ Menu" heads the side column on wide screens and the More drawer on phones.
    private readonly TableMenu _menu = new();
    private Button _menuButton = null!;

    // Looking back at the pile: tapping the pile offers Check/Cancel; Check opens the view of the last plays, and an eye
    // above the seat shows everyone who is looking (Round.IsReviewing).
    private readonly PileReview _review = new();
    private PanelContainer _pileChoice = null!;
    private Button _pileCheck = null!, _pileCancel = null!;
    private readonly Control _eyes = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Dictionary<int, ViewerEye> _eyeOf = new();
    private readonly Dictionary<int, (string Name, bool Reviewing)> _seatLooks = new();
    private bool _carriedReview;

    /// <summary>
    /// Whether looking back at the pile pauses the table. Off by default: like a glance at a real table, computer players
    /// keep their pace and the view refreshes live. The author may change this later; this is the only switch.
    /// </summary>
    public static bool LookingBackPausesTable { get; set; }

    // Cues that make computer plays and the starting card easy to notice. They sit on top of the pause between plays.
    private const double StartingCardHold = 1.5; // seconds the starting-card banner shows before a computer player may act
    private const float StartingCardBannerSeconds = 3.0f;
    private const float PlayNoteSeconds = 1.2f;
    private double _holdUntil;
    private Round? _cueRound;
    private EventText? _cueText;

    private readonly MarginContainer _margin = new();
    private (float, float, float, float) _insets = (-1, -1, -1, -1);
    private double _insetCheck;

    /// <summary>Keeps the table clear of camera notches and rounded corners; rechecked as the phone turns.</summary>
    private void UpdateSafeMargins()
    {
        var insets = Device.SafeInsets(GetViewport());
        if (insets == _insets)
        {
            return;
        }

        _insets = insets;
        var gap = _compact ? 8 : 16;
        _margin.AddThemeConstantOverride("margin_left", gap + (int)insets.Left);
        _margin.AddThemeConstantOverride("margin_top", gap + (int)insets.Top);
        _margin.AddThemeConstantOverride("margin_right", gap + (int)insets.Right);
        _margin.AddThemeConstantOverride("margin_bottom", gap + (int)insets.Bottom);
    }

    /// <summary>Hand card size (see <see cref="Ui.StyleCard{T}"/>): larger on phones, for fingertips.</summary>
    private int CardSize => !_compact ? 26 : Device.Portrait ? 46 : 38; // portrait has height to spare

    /// <summary>The smallest strip of an overlapped hand card left showing: enough for its corner and a tap.</summary>
    private int MinCardStrip => _compact ? 46 : 40;

    public TableScreen()
    {
        // Godot needs a parameterless constructor; tables are always created with one below.
    }

    public TableScreen(LocalTable table) => _table = table;

    /// <summary>Speeds up the clock (used by the headless smoke test).</summary>
    public double TimeScale { get; set; } = 1;

    /// <summary>Assisted mode: announcement reminders and a warning before a stack that comes back to you.</summary>
    public bool Assisted { get; set; }

    private readonly Label _assist = Ui.Label("", 16, Art.Brass);

    public event Action? BackToMenu;

    /// <summary>Raised after the text size changes in the in-match menu: the owner rebuilds the theme and swaps in <see cref="Rebuild"/>.</summary>
    public event Action<TableScreen>? TextScaleChanged;

    /// <summary>Opens the phone drawer (for screenshots; players use the More button).</summary>
    public void OpenDrawer() => SetDrawer(_compact);

    /// <summary>The in-match menu (also for the headless menu check).</summary>
    public TableMenu Menu => _menu;

    /// <summary>Opens the in-match menu; the table pauses until it closes.</summary>
    public void OpenMenu() => _menu.Open();

    /// <summary>The view of the last plays (also for the headless pile check).</summary>
    public PileReview Review => _review;

    /// <summary>The effects layer, with the notes it has shown (for the headless pile check).</summary>
    public TableFx Fx => _fx;

    /// <summary>True while the Check/Cancel choice beside the pile is showing.</summary>
    public bool PileChoiceOpen => _pileChoice.Visible;

    /// <summary>True while the pile has its highlight ring.</summary>
    public bool PileHighlighted => _pileCard.Selected;

    /// <summary>Seconds of real time computer players still wait for the starting-card banner.</summary>
    public double HoldRemaining => Math.Max(0, _holdUntil - _clock);

    /// <summary>True when the eye above <paramref name="player"/>'s seat is shown (or fading in).</summary>
    public bool EyeShowing(int player) => _eyeOf.TryGetValue(player, out var eye) && eye.Showing;

    /// <summary>The name screen readers give the eye above <paramref name="player"/>'s seat.</summary>
    public string EyeName(int player) => _eyeOf.TryGetValue(player, out var eye) ? eye.AccessibilityName : "";

    private void OnMenuResumed()
    {
        // Back to the button that opened the menu; on phones it's in the drawer, which may be closed (Esc or Start opened it).
        if (_menuButton.IsVisibleInTree())
        {
            _menuButton.GrabFocus();
        }
        else if (Controller.Active)
        {
            FocusDefault();
        }

        _signature = int.MinValue; // catch up on anything a setting changed
    }

    /// <summary>The card colors or high-contrast setting changed: repaint every card on the table now, behind the menu.</summary>
    private void RedrawCards()
    {
        void Walk(Node node)
        {
            foreach (var child in node.GetChildren())
            {
                if (child is CanvasItem item)
                {
                    item.QueueRedraw();
                }

                Walk(child);
            }
        }

        Walk(this);
    }

    /// <summary>First-time tips turned on (from the start again) or off mid-game.</summary>
    private void OnTipsChanged()
    {
        if (_table.Lesson is not null)
        {
            return; // the practice round has its own notes
        }

        SeenTips = PlayerSettings.Tips ? PlayerSettings.SeenTips.ToHashSet() : null;
        if (!PlayerSettings.Tips)
        {
            _tip = null;
        }
    }

    private string? _carriedLog;
    private bool _carriedDrawer;
    private bool _carriedSettings;

    /// <summary>For the layout check (<see cref="LayoutCheck"/>): the pile card, the hand's strip and the seats row.</summary>
    public (Control Pile, Control Hand, Control Seats) LayoutParts => (_pileCard, _handScroll, _seats);

    /// <summary>
    /// A new table screen for the same game, after the text size changed: sizes are fixed when controls are built, so the
    /// table is built again. It keeps the log, the selection, tips, the watching choice, the drawer and the menu on its
    /// Settings page, and skips effects for events already shown. Events are handed over, so the owner's handlers stay.
    /// </summary>
    public TableScreen Rebuild()
    {
        var next = new TableScreen(_table) { TimeScale = TimeScale, Assisted = Assisted, SeenTips = SeenTips };
        next.BackToMenu = BackToMenu;
        next.TextScaleChanged = TextScaleChanged;
        next.PracticeFinished = PracticeFinished;
        next.PracticeAgain = PracticeAgain;
        next.TipShown = TipShown;
        next._carriedLog = _log.GetParsedText();
        next._carriedDrawer = _drawer.Visible;
        next._carriedSettings = _menu.IsOpen && _menu.Current == TableMenu.Page.Settings;
        next._selected.AddRange(_selected);
        next._awaitingSuitFor = _awaitingSuitFor;
        next._keepWatching = _keepWatching;
        (next._tip, next._tipTurn, next._tipRound) = (_tip, _tipTurn, _tipRound);
        (next._fxRound, next._fxIndex, next._clock, next._busyUntil) = (_fxRound, _fxIndex, _clock, _busyUntil);
        (next._holdUntil, next._cueRound, next._carriedReview) = (_holdUntil, _cueRound, _review.IsOpen);
        next._announcedTurn = _announcedTurn;
        next._withLastCard.ButtonPressed = _withLastCard.ButtonPressed;
        next._withLock.ButtonPressed = _withLock.ButtonPressed;
        return next;
    }

    // ------------------------------------------------------------------ practice round and tips (ADR 0046)

    /// <summary>Raised when the practice round has been played to its end.</summary>
    public event Action? PracticeFinished;

    public event Action? PracticeAgain;

    /// <summary>Raised when a first-time tip is shown, so it can be remembered.</summary>
    public event Action<Tip>? TipShown;

    /// <summary>Tips the player has already seen; null turns tips off.</summary>
    public HashSet<Tip>? SeenTips { get; set; }

    private readonly Label _coachText = Ui.Label("", 18);
    private Button _coachButton = null!;
    private PanelContainer _coach = null!;
    private BoxContainer _coachBox = null!;
    private string? _coachNote;
    private Tip? _tip;
    private int _tipTurn = -1;
    private Round? _tipRound;

    /// <summary>The note beside the pile: the practice round's current step, or a first-time tip. Never covers the table.</summary>
    private void CreateCoach()
    {
        _coachText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _coachText.CustomMinimumSize = new Vector2(_compact ? 300 : 400, 0);
        _coachButton = Touch(Ui.Button("Continue", OnCoachButton, 18));
        _coachButton.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _coachButton.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        _coachText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _coachBox = new BoxContainer { Vertical = true };
        _coachBox.AddThemeConstantOverride("separation", 6);
        _coachBox.AddChild(_coachText);
        _coachBox.AddChild(_coachButton);
        _coach = Ui.PanelOf(_coachBox, Ui.Panel, Ui.Highlight);
        _coach.Visible = false;
    }

    /// <summary>
    /// A phone on its side has little height: the button goes beside the note, and a note that needs reading replaces the
    /// turn and last-play lines, so large text never pushes the hand off the screen.
    /// </summary>
    private void ArrangeCoach()
    {
        var low = _compact && !Device.Portrait;
        var reading = _tip is not null || _table.Lesson?.Current is not null;
        _coachBox.Vertical = !low;
        _coachText.CustomMinimumSize = new Vector2(low ? 200 : _compact ? 300 : 400, 0);
        _turnInfo.Visible = _lastPlay.Visible = !(low && _coach.Visible && reading);
    }

    private void OnCoachButton()
    {
        if (_table.Lesson is not null)
        {
            _table.ContinueLesson();
        }
        else
        {
            _tip = null;
        }
    }

    private void UpdateCoach()
    {
        var playing = _table.Stage == TableStage.Playing;
        var (note, button) = (_table.Lesson, _tip) switch
        {
            _ when !playing => (null, null),
            ({ Finished: true }, _) => (null, null),
            ({ Current: { } step }, _) => (step.Text, step.Expected is null ? "Continue" : null),
            ({ }, _) => ("Watch the other players...", null),
            (_, { } tip) => ("Tip: " + Tips.Text(tip, _table.Options, _table.Round, _table.HumanSeat), "Got it"),
            _ => ((string?)null, (string?)null),
        };
        if (note == _coachNote)
        {
            return;
        }

        _coachNote = note;
        _coach.Visible = note is not null;
        Ui.SetText(_coachText, note ?? "");
        var hadFocus = _coachButton.HasFocus();
        _coachButton.Visible = button is not null;
        _coachButton.Text = button ?? "";
        ArrangeCoach();
        _selectionVersion++; // the practice round dims the cards it isn't asking for
        if (Controller.Active && _table.Lesson is not null && button is not null)
        {
            _coachButton.GrabFocus(); // the table waits for this button
        }
        else if (Controller.Active && hadFocus && button is null)
        {
            FocusDefault();
        }
    }

    /// <summary>Picks a tip when the game has moved on: at most one each turn, so they don't pile up.</summary>
    private void FindTip()
    {
        if (SeenTips is null || _table.Lesson is not null || _table.Stage != TableStage.Playing || _table.Round is not { } round)
        {
            return;
        }

        if (_tipRound != round)
        {
            (_tipRound, _tipTurn, _tip) = (round, -1, null);
        }

        var turn = round.Log.OfType<TurnStarted>().Count(e => e.Player == _table.HumanSeat) + (round.Phase == TurnPhase.Cooldown ? 1 : 0);
        if (_tip is null && turn != _tipTurn && Tips.Next(round, _table.Options, _table.HumanSeat, SeenTips) is { } tip)
        {
            (_tip, _tipTurn) = (tip, turn);
            SeenTips.Add(tip);
            TipShown?.Invoke(tip);
        }
    }

    private Button _drawerClose = null!;

    /// <summary>Opens or closes the phone drawer; with a controller, focus moves into it and back out.</summary>
    private void SetDrawer(bool open)
    {
        _drawer.Visible = open;
        if (Controller.Active)
        {
            if (open)
            {
                _drawerClose.GrabFocus();
            }
            else
            {
                FocusDefault();
            }
        }
    }

    // ------------------------------------------------------------------ controller (ADR 0043)

    private readonly Label _padHints = Ui.Label("Ⓐ select · Ⓧ play · Ⓨ draw, end turn or accept · LB/RB move card · Back sort · Start menu", 14, new Color(Art.Cream, 0.75f));

    /// <summary>Where controller focus starts: the drawer when open, else the hand, else the first button that can be used.</summary>
    public void FocusDefault()
    {
        if (_menu.IsOpen)
        {
            _menu.FocusDefault();
            return;
        }

        if (_review.IsOpen)
        {
            _review.Done.GrabFocus();
            return;
        }

        if (_pileChoice.Visible)
        {
            _pileCheck.GrabFocus();
            return;
        }

        if (_drawer.Visible)
        {
            Controller.Focus(_drawerClose, _drawer);
            return;
        }

        if (_hand.GetChildCount() > 0)
        {
            _hand.GetChild<Control>(0).GrabFocus();
            return;
        }

        var ready = new Control[] { _draw, _play, _accept, _endTurn }.FirstOrDefault(b => b is BaseButton { Disabled: false });
        Controller.Focus(ready, this);
    }

    private void OnInputModeChanged() => _padHints.Visible = Controller.Active;

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventJoypadButton { Pressed: true } pad)
        {
            switch (pad.ButtonIndex)
            {
                case JoyButton.X when !_play.Disabled:
                    PlaySelected(null);
                    break;
                case JoyButton.Y:
                    var next = new[] { _draw, _endTurn, _accept }.FirstOrDefault(b => !b.Disabled);
                    next?.EmitSignal(BaseButton.SignalName.Pressed);
                    break;
                case JoyButton.LeftShoulder:
                    MoveSelected(-1);
                    break;
                case JoyButton.RightShoulder:
                    MoveSelected(1);
                    break;
                case JoyButton.Back:
                    SortHand();
                    break;
                case JoyButton.Start when _drawer.Visible:
                    SetDrawer(false); // close the drawer first, like Esc
                    break;
                case JoyButton.Start:
                    OpenMenu(); // the menu closes itself while open: the table is paused then
                    break;
                default:
                    return;
            }

            AcceptEvent();
        }
        else if (e.IsActionPressed("ui_cancel"))
        {
            if (_review.IsOpen)
            {
                CloseReview();
            }
            else if (_pileChoice.Visible)
            {
                CancelPile();
            }
            else if (_drawer.Visible)
            {
                SetDrawer(false);
            }
            else if (_awaitingSuitFor is not null)
            {
                _awaitingSuitFor = null;
                _selectionVersion++;
            }
            else
            {
                OpenMenu();
            }

            AcceptEvent();
        }
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var margin = _margin;
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        UpdateSafeMargins();
        AddChild(margin);
        CreateControls();
        CreateCoach();
        if (_compact)
        {
            Arrange();
            Device.OrientationChanged += OnOrientationChanged;
        }
        else
        {
            var columns = new HBoxContainer();
            columns.AddThemeConstantOverride("separation", 16);
            margin.AddChild(columns);
            columns.AddChild(Ui.FeltOf(BuildMain()));
            columns.AddChild(BuildSide());
        }

        _overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _eyes.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_eyes); // above the seats, below the round-over panel
        AddChild(_overlay);
        AddChild(BuildOutPrompt());
        AddChild(_fx);
        AddChild(_pileChoice); // above the effects, so notes never cover Check or Cancel
        AddChild(_announcer);
        _status.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Assertive; // a refused move needs hearing at once
        _coachText.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        if (_compact)
        {
            AddChild(BuildDrawer()); // above the effects, so flying cards don't cross it
            ArrangeDrawer();
        }

        // The view of the last plays sits above the drawer and below the menu; the game goes on behind it.
        _review.CloseRequested += CloseReview;
        AddChild(_review);

        // The menu goes above everything, the drawer included (ADR 0048: it has a name and is announced when it opens).
        _menu.Announce = Announce;
        _menu.Resumed += OnMenuResumed;
        _menu.LeaveConfirmed += () => BackToMenu?.Invoke();
        _menu.TextScaleChanged += () => TextScaleChanged?.Invoke(this);
        _menu.CardLookChanged += RedrawCards;
        _menu.TipsChanged += OnTipsChanged;
        AddChild(_menu);
        if (_carriedLog is { Length: > 0 } carried)
        {
            _log.AddText(carried);
        }

        if (_carriedDrawer)
        {
            _drawer.Visible = true;
        }

        if (_carriedReview)
        {
            _review.Open(); // still looking back: the round state says so, and the next refresh fills the rows
            RefreshPileHighlight();
        }

        if (_carriedSettings)
        {
            _menu.FocusTextScaleOnOpen = true;
            _menu.Open(TableMenu.Page.Settings);
        }

        _padHints.AutowrapMode = TextServer.AutowrapMode.WordSmart; // never widens the table
        _padHints.CustomMinimumSize = new Vector2(280, 0);
        Controller.ModeChanged += OnInputModeChanged;
        OnInputModeChanged();
        _callOut.GetPopup().IdPressed += id => Send(new CallOut(_table.HumanSeat, (int)id));
        _display.GetPopup().IdPressed += OnDisplayChosen;
        Refresh();
    }

    public override void _ExitTree()
    {
        Device.OrientationChanged -= OnOrientationChanged;
        Controller.ModeChanged -= OnInputModeChanged;
        if (_nextRound.GetParent() is null)
        {
            _nextRound.QueueFree();
        }
    }

    public override void _Process(double delta)
    {
        NoticeNewRound();
        var holding = _clock < _holdUntil || (LookingBackPausesTable && _review.IsOpen);
        if (!holding)
        {
            _table.Update(TimeSpan.FromSeconds(delta * TimeScale));
        }

        var lines = _table.ReadNewLines().ToList();
        foreach (var line in lines)
        {
            _log.AddText(line + "\n");
        }

        if (lines.Count > 0)
        {
            Announce(string.Join(" ", lines));
        }

        UpdateCoach();
        _clock += delta;
        if ((_insetCheck -= delta) <= 0)
        {
            _insetCheck = 0.5;
            UpdateSafeMargins();
        }

        _fx.TimeScale = TimeScale;
        ScanForEffects();
        KeepPileViewValid();
        PlacePileChoice();
        UpdateEyes();

        if (HandCard.IsDragging)
        {
            UpdateTurnInfo();
            return; // rebuilding the hand mid-drag would pull the card out from under the cursor; catch up after the drop
        }

        var signature = HashCode.Combine(_table.Stage, _table.Round?.Log.Count ?? -1, _selectionVersion, _awaitingSuitFor is null);
        if (signature != _signature)
        {
            _signature = signature;
            FindTip();
            Refresh();
        }

        UpdateTurnInfo();
        _outPrompt.Visible = _table.HumanEliminated && !_keepWatching && _table.Stage != TableStage.GameOver;
        _nextRound.Text = _table.NextRoundIn is { } wait ? $"Next round starts in {Math.Max(0, wait.TotalSeconds):0}s" : "";
    }

    /// <summary>Shown once the human is eliminated: watching has already started; they can keep watching or end the game.</summary>
    private Control BuildOutPrompt()
    {
        _outPrompt.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        _outPrompt.OffsetTop = _compact ? 90 : 130;
        _outPrompt.OffsetBottom = _compact ? 250 : 290;
        _outPrompt.OffsetRight = _compact ? 0 : -360; // centered over the table, clear of the side panel
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        column.AddChild(Ui.Label("You're out of the game and can't rejoin.", 22, Ui.Highlight));
        column.AddChild(Ui.Label("The game goes on without you. Keep watching, or end the game?", 16));
        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 12);
        buttons.AddChild(Ui.Button("Keep watching", () => _keepWatching = true, 18));
        buttons.AddChild(Ui.Button("End game", () => BackToMenu?.Invoke(), 18));
        column.AddChild(buttons);
        _outPrompt.AddChild(Ui.PanelOf(column, Ui.Panel, Ui.Highlight));
        return _outPrompt;
    }

    // ------------------------------------------------------------------ layout

    /// <summary>Creates the controls both layouts share; the layout methods only arrange them.</summary>
    private void CreateControls()
    {
        var buttonFont = _compact ? 20 : 18;
        _pileCard.CustomMinimumSize = new Vector2(124, 172);
        CreatePileChoice(buttonFont);
        _draw = Ui.StyleCard(new Button { TooltipText = "Draw a card" }, null, size: _compact ? 36 : 40, caption: "Draw");
        _draw.Pressed += () => Send(new DrawCard(_table.HumanSeat));
        _draw.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        foreach (var suit in Enum.GetValues<Suit>())
        {
            _suitRow.AddChild(Touch(Ui.Button($"Call {CardText.SuitSymbol(suit)}", () => PlaySelected(suit), 20)));
        }

        _suitRow.AddChild(Touch(Ui.Button("Cancel", () => { _awaitingSuitFor = null; _selectionVersion++; })));
        _suitRow.AddThemeConstantOverride("separation", 8);

        _handScroll.CustomMinimumSize = new Vector2(0, CardSize * 3.9f + 4);
        _hand.AddThemeConstantOverride("separation", 6);
        _hand.Alignment = BoxContainer.AlignmentMode.Center;
        _hand.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _handScroll.AddChild(_hand);
        _handScroll.Resized += FitHand;

        _play = Touch(Ui.Button("Play selected", () => PlaySelected(null), buttonFont));
        _accept = Touch(Ui.Button("Accept attack", () => Send(new AcceptAttack(_table.HumanSeat)), buttonFont));
        _endTurn = Touch(Ui.Button("End turn", () => Send(new EndTurn(_table.HumanSeat)), buttonFont));
        _sayLastCard = Touch(Ui.Button("\"Last card!\"", () => Send(new Announce(_table.HumanSeat, Announcement.LastCard)), _compact ? 20 : 16));
        _sayLock = Touch(Ui.Button("\"Lock!\"", () => Send(new Announce(_table.HumanSeat, Announcement.Lock)), _compact ? 20 : 16));
        Touch(_callOut);
        Touch(_display);
        _menuButton = Named(Touch(Ui.Button("☰ Menu", OpenMenu, _compact ? 20 : 18)), "Menu");
        if (_compact)
        {
            _callOut.AddThemeFontSizeOverride("font_size", Ui.FontSize(20));
            foreach (var box in new[] { _withLastCard, _withLock })
            {
                // A pill with a clear on/off look: the bare check icon is too small to see or tap on a phone.
                box.AddThemeFontSizeOverride("font_size", Ui.FontSize(17));
                box.CustomMinimumSize = new Vector2(0, 48);
                box.AddThemeStyleboxOverride("normal", Ui.Box(new Color(Art.LeatherDark, 0.6f), new Color(Art.Rope, 0.5f), radius: 10, margin: 8, borderWidth: 2));
                box.AddThemeStyleboxOverride("hover", Ui.Box(new Color(Art.LeatherDark, 0.6f), Art.Rope, radius: 10, margin: 8, borderWidth: 2));
                box.AddThemeStyleboxOverride("pressed", Ui.Box(Art.Leather, Art.Brass, radius: 10, margin: 8, borderWidth: 3));
                box.AddThemeStyleboxOverride("hover_pressed", Ui.Box(Art.Leather, Art.Brass, radius: 10, margin: 8, borderWidth: 3));
            }

            _withLastCard.Text = "Say \"Last card\" with play";
            _withLock.Text = "Call \"Lock\" with play";
            _more = Touch(Ui.Button("☰ More", () => SetDrawer(!_drawer.Visible), 20));
            foreach (var label in new[] { _turnInfo, _status, _assist, _lastPlay, _padHints })
            {
                label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                label.CustomMinimumSize = new Vector2(280, 0);
            }
        }
    }

    // ------------------------------------------------------------------ phone layouts

    private Control? _phoneLayout;
    private PanelContainer _drawerPanel = null!;

    /// <summary>The controls the phone layouts arrange; they live on when the phone turns and the layout is rebuilt.</summary>
    private IEnumerable<Control> PhoneControls() => new Control[]
    {
        _seats, _more, _coach, _sayLastCard, _sayLock, _callOut, _draw, _pileCard, _tableInfo, _turnInfo, _lastPlay, _status, _assist,
        _suitRow, _play, _accept, _endTurn, _withLastCard, _withLock, _handScroll, _padHints,
    };

    /// <summary>Phones: lays the table out for the way the phone is held (ADR 0036, 0041).</summary>
    private void Arrange()
    {
        foreach (var control in PhoneControls())
        {
            control.GetParent()?.RemoveChild(control);
        }

        if (_phoneLayout is not null)
        {
            _margin.RemoveChild(_phoneLayout);
            _phoneLayout.QueueFree();
        }

        var upright = Device.Portrait;
        _pileCard.CustomMinimumSize = upright ? new Vector2(156, 216) : new Vector2(124, 172);
        var drawSize = upright ? 50 : 36;
        _draw.CustomMinimumSize = new Vector2(drawSize * 2.8f, drawSize * 3.9f);
        _handScroll.CustomMinimumSize = new Vector2(0, CardSize * 3.9f + 4);
        var felt = Ui.FeltOf(upright ? BuildPortrait() : BuildCompact());
        ((StyleBoxFlat)felt.GetThemeStylebox("panel")).SetContentMarginAll(10);
        _phoneLayout = felt;
        _margin.AddChild(felt);
    }

    private void OnOrientationChanged()
    {
        Arrange();
        ArrangeCoach();
        ArrangeDrawer();
        _menu.Relayout();
        _signature = int.MinValue; // refresh, so the hand refits its new width
    }

    /// <summary>The drawer covers the right side in landscape and nearly the whole screen in portrait.</summary>
    private void ArrangeDrawer()
    {
        _drawerPanel.SetAnchorsAndOffsetsPreset(Device.Portrait ? LayoutPreset.FullRect : LayoutPreset.RightWide);
        _drawerPanel.OffsetLeft = Device.Portrait ? 8 : -460;
        _drawerPanel.OffsetTop = Device.Portrait ? 40 : 8;
        _drawerPanel.OffsetBottom = -8;
        _drawerPanel.OffsetRight = -8;
    }

    /// <summary>On phones, buttons get a fingertip-sized minimum height.</summary>
    private T Touch<T>(T button) where T : Control
    {
        if (_compact)
        {
            button.CustomMinimumSize = new Vector2(button.CustomMinimumSize.X, Math.Max(button.CustomMinimumSize.Y, 58));
        }

        return button;
    }

    /// <summary>Gives a control the name screen readers say, for buttons whose text is mostly symbols.</summary>
    private static T Named<T>(T control, string name) where T : Control
    {
        control.AccessibilityName = name;
        return control;
    }

    private Control BuildMain()
    {
        var main = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        main.AddThemeConstantOverride("separation", 12);

        _seats.AddThemeConstantOverride("h_separation", 12);
        _seats.AddThemeConstantOverride("v_separation", 8);
        _seats.Alignment = FlowContainer.AlignmentMode.Center;
        main.AddChild(_seats);

        var center = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsVertical = SizeFlags.ExpandFill };
        center.AddThemeConstantOverride("separation", 24);
        center.AddChild(_draw);
        center.AddChild(_pileCard);
        var info = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        info.AddChild(_tableInfo);
        info.AddChild(_turnInfo);
        info.AddChild(_coach);
        center.AddChild(info);
        main.AddChild(center);

        main.AddChild(_status);
        main.AddChild(_assist);
        main.AddChild(_suitRow);
        main.AddChild(_handScroll);

        // Rows wrap, so larger text sizes (ADR 0042) don't push the side panel off screen.
        var turnActions = new HFlowContainer();
        turnActions.AddThemeConstantOverride("h_separation", 8);
        turnActions.AddThemeConstantOverride("v_separation", 8);
        turnActions.AddChild(_play);
        turnActions.AddChild(_accept);
        turnActions.AddChild(_endTurn);
        turnActions.AddChild(_withLastCard);
        turnActions.AddChild(_withLock);
        main.AddChild(turnActions);

        var anyTime = new HFlowContainer();
        anyTime.AddThemeConstantOverride("h_separation", 8);
        anyTime.AddThemeConstantOverride("v_separation", 8);
        anyTime.AddChild(_sayLastCard);
        anyTime.AddChild(_sayLock);
        anyTime.AddChild(_callOut);
        foreach (var tool in HandTools())
        {
            anyTime.AddChild(tool);
        }

        main.AddChild(anyTime);
        main.AddChild(_padHints);
        return main;
    }

    /// <summary>Hand display, moving and sorting: in the bottom row on wide screens, in the drawer on phones.</summary>
    private IEnumerable<Control> HandTools()
    {
        yield return _display;
        yield return Named(Touch(Ui.Button("◀ Move", () => MoveSelected(-1), _compact ? 20 : 16)), "Move card left");
        yield return Named(Touch(Ui.Button("Move ▶", () => MoveSelected(1), _compact ? 20 : 16)), "Move card right");
        yield return Touch(Ui.Button("Sort", SortHand, _compact ? 20 : 16));
    }

    /// <summary>
    /// The phone layout: seats across the top, announcements under the left thumb, turn actions under the right thumb,
    /// the pile and table info between them, and the hand along the bottom (ADR 0036).
    /// </summary>
    private Control BuildCompact()
    {
        var main = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        main.AddThemeConstantOverride("separation", 8);

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 8);
        _seats.AddThemeConstantOverride("h_separation", 8);
        _seats.AddThemeConstantOverride("v_separation", 6);
        _seats.Alignment = FlowContainer.AlignmentMode.Center;
        _seats.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(_seats);
        _more.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        top.AddChild(_more);
        main.AddChild(top);

        var middle = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        middle.AddThemeConstantOverride("separation", 16);
        middle.AddChild(ThumbColumn(_sayLastCard, _sayLock, _callOut));

        var center = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        center.AddThemeConstantOverride("separation", 16);
        center.AddChild(_draw);
        center.AddChild(_pileCard);
        var info = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        info.AddThemeConstantOverride("separation", 4);
        foreach (var control in new Control[] { _tableInfo, _turnInfo, _coach, _lastPlay, _status, _assist, _suitRow, _padHints })
        {
            info.AddChild(control);
        }

        foreach (var label in new[] { _tableInfo, _turnInfo, _lastPlay, _status, _assist, _padHints })
        {
            label.HorizontalAlignment = HorizontalAlignment.Left; // the portrait layout centers them
        }

        _suitRow.Alignment = BoxContainer.AlignmentMode.Begin;

        center.AddChild(info);
        middle.AddChild(center);
        middle.AddChild(ThumbColumn(_play, _accept, _endTurn, _withLastCard, _withLock));
        main.AddChild(middle);
        main.AddChild(_handScroll);
        return main;
    }

    /// <summary>
    /// The phone held upright, for tables of up to <see cref="Device.MaxPortraitPlayers"/> players: seats on top, the pile
    /// and table info in the middle, then the "with play" toggles, two rows of buttons within thumb reach, and the hand
    /// along the bottom (ADR 0041).
    /// </summary>
    private Control BuildPortrait()
    {
        var main = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        main.AddThemeConstantOverride("separation", 10);

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 8);
        _seats.AddThemeConstantOverride("h_separation", 8);
        _seats.AddThemeConstantOverride("v_separation", 6);
        _seats.Alignment = FlowContainer.AlignmentMode.Center;
        _seats.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(_seats);
        _more.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        top.AddChild(_more);
        main.AddChild(top);

        var table = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        table.AddThemeConstantOverride("separation", 12);
        var pile = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        pile.AddThemeConstantOverride("separation", 32);
        pile.AddChild(_draw);
        pile.AddChild(_pileCard);
        table.AddChild(pile);
        foreach (var label in new[] { _tableInfo, _turnInfo, _lastPlay, _status, _assist, _padHints })
        {
            label.HorizontalAlignment = HorizontalAlignment.Center;
            table.AddChild(label);
        }

        table.AddChild(_coach);

        main.AddChild(table);
        _suitRow.Alignment = BoxContainer.AlignmentMode.Center;
        main.AddChild(_suitRow);
        main.AddChild(ButtonRow(_withLastCard, _withLock));
        main.AddChild(ButtonRow(_sayLastCard, _sayLock, _callOut));
        main.AddChild(ButtonRow(_play, _accept, _endTurn));
        main.AddChild(_handScroll);
        return main;
    }

    private static HBoxContainer ButtonRow(params Control[] controls)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        foreach (var control in controls)
        {
            control.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(control);
        }

        return row;
    }

    private static VBoxContainer ThumbColumn(params Control[] controls)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(210, 0), Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 8);
        foreach (var control in controls)
        {
            column.AddChild(control);
        }

        return column;
    }

    private Control BuildSide()
    {
        var side = new VBoxContainer { CustomMinimumSize = new Vector2(_compact ? 0 : 340, 0) };
        if (!_compact)
        {
            side.AddChild(_menuButton); // phones have it in the drawer header instead
        }
        else
        {
            side.AddChild(Ui.Label("Tip: tap the pile to look back.", 15, new Color(Art.Cream, 0.75f)));
        }

        side.AddChild(Ui.Label("Last plays", 18, Ui.Highlight));
        side.AddChild(_plays);
        side.AddChild(Ui.Label("Table log", 18, Ui.Highlight));
        _log.AddThemeFontSizeOverride("normal_font_size", Ui.FontSize(_compact ? 16 : 14));
        side.AddChild(Ui.PanelOf(_log, Ui.Panel));
        side.GetChild<PanelContainer>(side.GetChildCount() - 1).SizeFlagsVertical = SizeFlags.ExpandFill;
        return side;
    }

    /// <summary>Phones: a panel sliding over the right of the table with the plays, the log and the hand tools. Tapping outside closes it.</summary>
    private Control BuildDrawer()
    {
        _drawer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.45f) };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        shade.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true })
            {
                SetDrawer(false);
            }
        };
        _drawer.AddChild(shade);

        // Close stays at the top; everything else scrolls, so a long list of plays never pushes it off screen.
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        var header = new HBoxContainer();
        var heading = Ui.Label("Your hand", 18, Ui.Highlight);
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        heading.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        header.AddChild(heading);
        // The menu sits here on phones: the top row is already full with seats, and the drawer opens in both orientations.
        header.AddThemeConstantOverride("separation", 8);
        header.AddChild(_menuButton);
        _drawerClose = Touch(Ui.Button("Close ✕", () => SetDrawer(false), 20));
        header.AddChild(_drawerClose);
        column.AddChild(header);

        var tools = new HFlowContainer();
        tools.AddThemeConstantOverride("h_separation", 8);
        tools.AddThemeConstantOverride("v_separation", 8);
        foreach (var tool in HandTools())
        {
            tools.AddChild(tool);
        }

        column.AddChild(tools);
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var side = BuildSide();
        side.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        side.SizeFlagsVertical = SizeFlags.ExpandFill;
        side.AddThemeConstantOverride("separation", 8);
        _log.CustomMinimumSize = new Vector2(0, 200);
        scroll.AddChild(side);
        column.AddChild(scroll);

        _drawerPanel = Ui.PanelOf(column, Ui.Panel, Ui.Highlight);
        _drawer.AddChild(_drawerPanel); // placed by ArrangeDrawer
        return _drawer;
    }

    // ------------------------------------------------------------------ looking back at the pile

    /// <summary>The pile takes taps, clicks, Enter and controller A; the Check/Cancel choice floats beside it.</summary>
    private void CreatePileChoice(int font)
    {
        _pileCard.MouseFilter = MouseFilterEnum.Stop;
        _pileCard.FocusMode = FocusModeEnum.All;
        _pileCard.TooltipText = "Look back at the last plays";
        _pileCard.GuiInput += OnPileInput;
        _pileCard.FocusEntered += () => _pileCard.Focused = Controller.Active;
        _pileCard.FocusExited += () => _pileCard.Focused = false;

        _pileCheck = Ui.Button("Check", CheckPile, font);
        _pileCancel = Ui.Button("Cancel", CancelPile, font);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        foreach (var button in new[] { _pileCheck, _pileCancel })
        {
            button.CustomMinimumSize = new Vector2(120, 58); // a fingertip-sized target on every layout
            column.AddChild(button);
        }

        _pileChoice = Ui.PanelOf(column, Ui.Panel, Ui.Highlight);
        _pileChoice.Visible = false;
        _pileChoice.AccessibilityName = "Look back at the last plays?";
        ((StyleBoxFlat)_pileChoice.GetThemeStylebox("panel")).SetContentMarginAll(8);
    }

    private void OnPileInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed("ui_accept"))
        {
            _pileCard.AcceptEvent();
            PressPile();
        }
    }

    /// <summary>True while the human may look back: in the round, still playing, and the round not over.</summary>
    private bool CanLookBack =>
        _table.Stage == TableStage.Playing
        && _table.HumanInRound
        && _table.Round is { Phase: not TurnPhase.Finished } round
        && round.StatusOf(_table.HumanSeat) == PlayerStatus.Active;

    /// <summary>What a tap on the pile does: highlight it and offer Check or Cancel (a second tap cancels).</summary>
    public void PressPile()
    {
        if (_pileChoice.Visible)
        {
            CancelPile();
            return;
        }

        if (_review.IsOpen)
        {
            return;
        }

        if (!CanLookBack)
        {
            Ui.SetText(_status, "You can look back at the pile while you're playing in the round.");
            return;
        }

        _pileChoice.Visible = true;
        PlacePileChoice();
        RefreshPileHighlight();
        Announce("Look back at the last plays? Check or Cancel.");
        if (Controller.Active)
        {
            _pileCheck.GrabFocus();
        }
    }

    public void CancelPile()
    {
        _pileChoice.Visible = false;
        RefreshPileHighlight();
        if (Controller.Active)
        {
            _pileCard.GrabFocus();
        }
    }

    /// <summary>Check: everyone now sees the eye above your seat, and the view of the last plays opens.</summary>
    public void CheckPile()
    {
        _pileChoice.Visible = false;
        if (_table.Round?.IsReviewing(_table.HumanSeat) != true)
        {
            var result = _table.Apply(new ReviewPlays(_table.HumanSeat));
            if (!result.Succeeded)
            {
                Ui.SetText(_status, result.Error ?? "You can't look back right now.");
                RefreshPileHighlight();
                return;
            }
        }

        _review.Open();
        if (_table.View() is { } view)
        {
            RefreshReview(view);
        }

        RefreshPileHighlight();
        _selectionVersion++; // the seats show the eye on the next refresh
        if (Controller.Active)
        {
            _review.Done.GrabFocus();
        }
    }

    /// <summary>Done, Esc, B or a tap outside: the view closes and the eye goes away.</summary>
    public void CloseReview()
    {
        if (!_review.IsOpen)
        {
            return;
        }

        _review.Close();
        if (CanLookBack && _table.Round?.IsReviewing(_table.HumanSeat) == true)
        {
            _table.Apply(new StopReviewing(_table.HumanSeat));
        }

        RefreshPileHighlight();
        _selectionVersion++;
        if (Controller.Active)
        {
            Controller.Focus(_pileCard, this);
        }
    }

    /// <summary>Closes the choice and the view without a word to the round once looking back no longer applies (round over, forfeited).</summary>
    private void KeepPileViewValid()
    {
        var reviewing = CanLookBack && _table.Round?.IsReviewing(_table.HumanSeat) == true;
        if (_review.IsOpen && !reviewing)
        {
            _review.Close();
            RefreshPileHighlight();
        }

        if (_pileChoice.Visible && !CanLookBack)
        {
            _pileChoice.Visible = false;
            RefreshPileHighlight();
        }
    }

    private void RefreshPileHighlight() => _pileCard.Selected = _pileChoice.Visible || _review.IsOpen;

    /// <summary>Keeps the Check/Cancel choice beside the pile, on whichever side has room.</summary>
    private void PlacePileChoice()
    {
        if (!_pileChoice.Visible)
        {
            return;
        }

        var pile = _pileCard.GetGlobalRect();
        var size = _pileChoice.GetCombinedMinimumSize();
        var screen = GetViewportRect().Size;
        var x = pile.End.X + 10;
        if (x + size.X > screen.X - 8)
        {
            x = pile.Position.X - size.X - 10;
        }

        var y = Math.Clamp(pile.GetCenter().Y - size.Y / 2, 8, Math.Max(8, screen.Y - size.Y - 8));
        _pileChoice.Size = size;
        _pileChoice.GlobalPosition = new Vector2(Math.Max(8, x), y);
    }

    /// <summary>The rows of the view: the last plays newest first (at most <c>ReviewablePlays</c>, ADR 0014), refreshed live.</summary>
    private void RefreshReview(TableView view)
    {
        if (!_review.IsOpen)
        {
            return;
        }

        var inspecting = _table.HumanInRound ? _table.Round?.InspectingOf(_table.HumanSeat) : null;
        var rows = new List<Control>();
        if (_table.Options.SneakCardsAllowed && view.RecentPlays.Count > 0)
        {
            rows.Add(StackHint());
        }

        foreach (var play in view.RecentPlays.Reverse())
        {
            rows.Add(PlayRow(play, inspecting, out _));
        }

        if (view.RecentPlays.Count == 0)
        {
            var none = Ui.Label($"No plays yet this round. The starting card is {CardText.Short(view.TopCard)}.", _compact ? 18 : 16);
            none.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            none.CustomMinimumSize = new Vector2(300, 0);
            rows.Add(none);
        }

        _review.SetRows(rows, view.RecentPlays.Count);
    }

    /// <summary>Shows or hides the eye above each seat, following the round's public viewing state, and keeps it in place.</summary>
    private void UpdateEyes()
    {
        var playing = _table.Stage == TableStage.Playing;
        foreach (var (player, look) in _seatLooks)
        {
            if (!_eyeOf.TryGetValue(player, out var eye))
            {
                eye = new ViewerEye { Player = player };
                _eyes.AddChild(eye);
                _eyeOf[player] = eye;
            }

            var rect = SeatPanelRect(player);
            var show = playing && look.Reviewing && rect is not null;
            if (show != eye.Showing)
            {
                eye.AccessibilityName = $"{look.Name} {(player == _table.HumanSeat ? "are" : "is")} looking at the pile";
            }

            eye.SetShowing(show, _fx.Enabled ? 0.25f : 0);
            if (rect is { } panel)
            {
                var top = Math.Max(2, panel.Position.Y - eye.Size.Y * 0.6f);
                eye.Position = new Vector2(panel.GetCenter().X - eye.Size.X / 2, top) - _eyes.GlobalPosition;
            }
        }
    }

    // ------------------------------------------------------------------ cues for computer plays and the starting card

    /// <summary>
    /// The banner before the first play when the starting card changes how the round opens: a wild card (any suit) or a 9
    /// (play reverses, so the dealer goes first). It names who goes first. Null for other starting cards.
    /// </summary>
    public static string? StartingCue(Round round, Func<int, string> name)
    {
        if (round.Log.Count == 0 || round.Log[0] is not RoundStarted started)
        {
            return null;
        }

        var card = started.StartingCard;
        var effect = card.IsWild ? "Any suit may be played." : card.Rank == Rank.Nine ? "Play goes counterclockwise." : null;
        if (effect is null || round.Log.OfType<TurnStarted>().FirstOrDefault() is not { } first)
        {
            return null;
        }

        var who = name(first.Player);
        return $"Starting card: {CardText.Short(card)}. {effect} {who} {(who == "You" ? "go" : "goes")} first.";
    }

    /// <summary>A new round with a starting-card banner holds computer players back from the first frame.</summary>
    private void NoticeNewRound()
    {
        if (_table.Round is not { } round || ReferenceEquals(round, _cueRound) || _table.Stage != TableStage.Playing)
        {
            return;
        }

        _cueRound = round;
        if (StartingCue(round, _table.NameOf) is not null)
        {
            _holdUntil = Math.Max(_holdUntil, _clock + StartingCardHold / TimeScale); // extended once the banner is placed
        }
    }

    /// <summary>
    /// Notes over the pile for events the human might miss: the starting-card banner (computer players wait until it has
    /// been up for <see cref="StartingCardHold"/> seconds), and "Bot 2 played 5♦" for each computer play.
    /// <paramref name="landed"/> is when the event's cards land (0 with animation off).
    /// </summary>
    private void Cue(Round round, GameEvent e, float landed)
    {
        switch (e)
        {
            case RoundStarted when StartingCue(round, _table.NameOf) is { } banner:
                var at = Math.Max(landed, 0.1f); // a frame later, so screen readers hear it after the deal's log line
                _holdUntil = Math.Max(_holdUntil, _clock + at + StartingCardHold / TimeScale);
                _fx.Note("pile", banner, () => _pileCard.GetGlobalRect(), Ui.Highlight, 24, at, StartingCardBannerSeconds, () => Announce(banner));
                break;
            case CardsPlayed played when played.Player != _table.HumanSeat:
                _cueText ??= new EventText(_table.HumanSeat, _table.NameOf, showOthersStacks: !_table.Options.SneakCardsAllowed);
                if (_cueText.Describe(played) is { } line)
                {
                    _fx.Note("pile", line.TrimEnd('.'), () => _pileCard.GetGlobalRect(), Art.Cream, 20, landed, PlayNoteSeconds);
                }

                break;
        }
    }

    // ------------------------------------------------------------------ animation

    private static readonly Vector2 SmallCard = new(28, 40);

    /// <summary>Starts effects for log events added since the last frame. Runs before <see cref="Refresh"/>, so the hand still shows played cards.</summary>
    private void ScanForEffects()
    {
        var round = _table.Round;
        if (!ReferenceEquals(round, _fxRound))
        {
            _fxRound = round;
            _fxIndex = 0;
        }

        if (round is null)
        {
            return;
        }

        if (_fxIndex >= round.Log.Count)
        {
            return;
        }

        var flipsBefore = _flips.Count;
        var stagger = (float)Math.Max(0, _busyUntil - _clock);
        for (; _fxIndex < round.Log.Count; _fxIndex++)
        {
            var e = round.Log[_fxIndex];
            Haptics.Play(GetTree(), e, _table.HumanSeat); // also when animation is off
            if (_fx.Enabled)
            {
                stagger = Animate(round, e, stagger);
            }

            // Cues show with animation off too; with it on, when the cards land (a play's last card lands 0.7 flights after the stagger).
            Cue(round, e, !_fx.Enabled ? 0 : e is CardsPlayed ? stagger + _fx.Flight * 0.7f : stagger);
        }

        _busyUntil = _clock + stagger;
        if (_flips.Count != flipsBefore)
        {
            _signature = int.MinValue; // rebuild the hand now so new cards start face down
        }
    }

    /// <summary>Animates one event. <paramref name="delay"/> spaces out events from the same frame; returns the next delay.</summary>
    private float Animate(Round round, GameEvent e, float delay)
    {
        var flight = _fx.Flight;
        switch (e)
        {
            case RoundStarted started:
                return Deal(round, started, flight, delay);
            case CardDrawn drawn:
                FlyToSeat(drawn.Player, drawn.Card, delay);
                return delay + flight * 0.35f;
            case TurnStarted:
                return delay;
            case CardsPlayed played:
                var shown = _table.View()?.RecentPlays.LastOrDefault(p => p.Player == played.Player)?.Shown;
                foreach (var card in played.Cards)
                {
                    var face = played.Player == _table.HumanSeat || shown?.Contains(card) == true ? card : (Card?)null;
                    var from = played.Player == _table.HumanSeat ? HandRectOf(card) ?? SeatRect(played.Player) : SeatRect(played.Player);
                    FlyToPile(face, from, delay);
                    delay += flight * 0.3f;
                }

                return delay;
            case Announced announced:
                var text = announced.Kind == Announcement.Lock ? "Lock!" : "Last card!";
                _fx.Banner(text, () => SeatPanelRect(announced.Player), Ui.Highlight, 26, delay, 0.8f);
                return delay;
            case RoundEnded ended:
                var flourish = ended.Result.Reason switch
                {
                    RoundEndReason.Lock => "LOCK!",
                    RoundEndReason.Slam => "SLAM!",
                    RoundEndReason.SlamReversal => "SLAM REVERSED!",
                    _ => null,
                };
                var land = delay + flight;
                if (flourish is not null)
                {
                    _fx.Banner(flourish, () => _pileCard.GetGlobalRect(), Art.Brass, 84, land, 1.4f);
                    _fx.Shake(_pileCard, land);
                }
                else if (ended.Result.Winner is { } winner)
                {
                    _fx.Banner("Out!", () => SeatPanelRect(winner), Art.Brass, 34, land, 1.0f);
                }

                return delay;
            default:
                return delay;
        }
    }

    /// <summary>Deals card backs around the table from the dealer's left, then turns the starting card onto the pile.</summary>
    private float Deal(Round round, RoundStarted started, float flight, float start)
    {
        var players = round.Players;
        var first = (players.ToList().IndexOf(started.Dealer) + 1) % players.Count;
        var total = started.DealSize * players.Count;
        var step = Math.Min(flight * 0.25f, (float)(1.0 / _fx.TimeScale) / Math.Max(1, total));
        var delay = Math.Max(start, 0.05f);
        for (var k = 0; k < started.DealSize; k++)
        {
            for (var i = 0; i < players.Count; i++)
            {
                FlyToSeat(players[(first + i) % players.Count], null, delay);
                delay += step;
            }
        }

        var mine = round.Players.Contains(_table.HumanSeat) ? round.HandOf(_table.HumanSeat) : Array.Empty<Card>();
        var turnAt = _clock + delay + flight;
        foreach (var card in mine)
        {
            _flips[card] = (turnAt, turnAt + flight * 0.5);
            turnAt += flight * 0.1;
        }

        _pileCard.Modulate = Colors.Transparent; // the pile is empty until the starting card lands
        FlyToPile(started.StartingCard, () => _draw.GetGlobalRect(), delay + flight * 0.5f);
        return delay + flight * 1.5f;
    }

    /// <summary>A card back from the draw pile to a seat; the human's own card then turns face up in the hand.</summary>
    private void FlyToSeat(int player, Card? drawn, float delay)
    {
        var human = player == _table.HumanSeat;
        Func<Rect2?> to = human ? HandLandingRect : SeatRect(player);
        _fx.Fly(null, () => _draw.GetGlobalRect(), to, delay);
        if (human && drawn is { } card)
        {
            var start = _clock + delay + _fx.Flight;
            _flips[card] = (start, start + _fx.Flight * 0.6);
        }
    }

    private void FlyToPile(Card? face, Func<Rect2?> from, float delay)
    {
        _pileFlights++;
        _fx.Fly(face, from, () => _pileCard.GetGlobalRect(), delay, () =>
        {
            _pileCard.Modulate = Colors.White;
            if (--_pileFlights == 0)
            {
                _pileCard.Card = _pileTarget;
            }
        });
    }

    /// <summary>Hides a hand card that is still in flight, then turns it face up (its art scales on x) when its card lands.</summary>
    private void FlipIn(Button button, Card card)
    {
        if (!_flips.TryGetValue(card, out var flip))
        {
            return;
        }

        if (_clock >= flip.End || !_fx.Enabled)
        {
            _flips.Remove(card);
            return;
        }

        // Scale the art, not the button: containers reset their children's scale on every layout pass.
        if (Ui.ArtOf(button) is not { } art)
        {
            return;
        }

        art.PivotOffset = button.CustomMinimumSize / 2;
        var progress = (float)Math.Clamp((_clock - flip.Start) / (flip.End - flip.Start), 0, 1);
        art.Scale = new Vector2(progress, 1);
        var tween = art.CreateTween();
        tween.TweenInterval(Math.Max(0, flip.Start - _clock));
        tween.TweenProperty(art, "scale", Vector2.One, (float)(flip.End - Math.Max(_clock, flip.Start)))
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
    }

    private Func<Rect2?> SeatRect(int player) => () =>
        SeatPanelRect(player) is { } panel ? new Rect2(panel.GetCenter() - SmallCard / 2, SmallCard) : null;

    private Rect2? SeatPanelRect(int player) =>
        _seatPanels.TryGetValue(player, out var panel) && IsInstanceValid(panel) && panel.IsInsideTree() ? panel.GetGlobalRect() : null;

    private Func<Rect2?>? HandRectOf(Card card)
    {
        var button = _hand.GetChildren().OfType<HandCard>().FirstOrDefault(b => b.Card == card);
        if (button is null)
        {
            return null;
        }

        var rect = button.GetGlobalRect(); // captured now: the button is replaced on the next refresh
        return () => rect;
    }

    private Rect2? HandLandingRect()
    {
        var size = new Vector2(CardSize * 2.8f, CardSize * 3.9f);
        var area = ((Control)_hand.GetParent()).GetGlobalRect();
        return new Rect2(area.GetCenter() - size / 2, size);
    }

    // ------------------------------------------------------------------ refresh

    private void Refresh()
    {
        RefreshOverlay();
        var view = _table.View();
        if (view is null)
        {
            return;
        }

        _selected.RemoveAll(card => !view.MyHand.Any(slot => slot.Card == card));
        RefreshSeats(view);
        RefreshPile(view);
        RefreshHand(view);
        RefreshPlays(view);
        RefreshReview(view);
        RefreshActions(view);
        if (Controller.Active && GetViewport().GuiGetFocusOwner() is null)
        {
            FocusDefault(); // the focused control was rebuilt away
        }
    }

    private void RefreshSeats(TableView view)
    {
        Ui.Clear(_seats);
        foreach (var seat in view.Seats)
        {
            var box = new VBoxContainer { CustomMinimumSize = new Vector2(_compact ? 150 : 170, 0) };
            box.AddThemeConstantOverride("separation", _compact ? 2 : 4);
            // The turn marker shows the current player by shape too, not only by the highlight color (ADR 0033).
            var title = (seat.IsCurrent ? "▶ " : "") + seat.Name + (seat.IsDealer ? (_compact ? " (D)" : "  (dealer)") : "");
            box.AddChild(Ui.Title(title, _compact ? 18 : 19, seat.IsCurrent ? Ui.Highlight : Art.Cream));

            // No card counts: players see each hand only as it's displayed, and keep track themselves (hand displays).
            var detail = new HBoxContainer();
            detail.AddThemeConstantOverride("separation", 10);
            if (seat.InGame && seat.Status is null or PlayerStatus.Active)
            {
                detail.AddChild(HandBacks(seat));
            }

            var status = !seat.InGame ? "Out of the game"
                : seat.Status is { } s && s != PlayerStatus.Active ? s.ToString()
                : "";
            var life = Ui.Label($"Life {seat.LifePoints}" + (status.Length > 0 ? $" · {status}" : ""), 15);
            life.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            detail.AddChild(life);
            box.AddChild(detail);

            if (seat.IsInspecting)
            {
                box.AddChild(Ui.Label("Inspecting a play", 14, Ui.Highlight)); // everyone sees who is inspecting
            }

            var panel = Ui.PanelOf(box, new Color(Art.LeatherDark, 0.95f), seat.IsCurrent ? Ui.Highlight : null);
            if (_compact)
            {
                ((StyleBoxFlat)panel.GetThemeStylebox("panel")).SetContentMarginAll(7);
            }

            _seatPanels[seat.Player] = panel;
            _seatLooks[seat.Player] = (seat.Name, seat.IsReviewing); // the eye above the seat follows this (UpdateEyes)
            _seats.AddChild(panel);
        }
    }

    /// <summary>
    /// A hand as everyone sees it: spread cards as a fan of backs, a stack as one card with a thick edge, and an
    /// oversized hand (Overflow) as the same standard fan whatever its size.
    /// </summary>
    private Control HandBacks(SeatView seat)
    {
        var size = _compact ? new Vector2(16, 23) : new Vector2(18, 26);
        var row = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        row.AddThemeConstantOverride("separation", 4);
        if (seat.HasStack)
        {
            row.AddChild(StackOfBacks(size));
        }

        var spread = seat.Display == HandDisplay.Overflow ? _table.Options.OverflowHandSize : seat.SpreadCards;
        if (spread > 0)
        {
            var fan = new HBoxContainer();
            fan.AddThemeConstantOverride("separation", -(int)(size.X * 0.45f));
            for (var i = 0; i < spread; i++)
            {
                fan.AddChild(new CardArt { CustomMinimumSize = size });
            }

            row.AddChild(fan);
        }

        return row;
    }

    /// <summary>Stacked cards look like a single card, with a slightly thicker edge.</summary>
    private static Control StackOfBacks(Vector2 size)
    {
        var holder = new Control { CustomMinimumSize = size + new Vector2(3, 3) };
        for (var i = 2; i >= 0; i--)
        {
            var card = new CardArt { Position = new Vector2(i, 3 - i * 1.5f), Size = size };
            holder.AddChild(card);
        }

        return holder;
    }

    private void RefreshPile(TableView view)
    {
        _pileTarget = view.TopCard;
        if (_pileFlights == 0)
        {
            _pileCard.Card = view.TopCard;
        }
        var suit = view.ChosenSuit is { } chosen ? $"Suit called: {CardText.SuitSymbol(chosen)}\n" : view.TopCard.IsWild ? "Any suit may be played\n" : "";
        var direction = view.Direction == Direction.Clockwise ? "clockwise ↻" : "counterclockwise ↺";
        var attack = view.PendingAttack is { Count: > 0 } pending
            ? $"\nAttack: {string.Join(", ", pending.Select(a => a.Kind == AttackKind.Draw ? $"draw {a.DrawCount}" : "skip"))}"
            : "";
        // No card count: players judge the pile by eye, like at a real table (ADR 0038).
        var tableText = _compact && !Device.Portrait && suit != "" && attack != ""
            ? $"{suit.Trim()}  ·  {attack.Trim()}\nPlay goes {direction}" // a phone on its side has little height
            : $"{suit}Play goes {direction}{attack}";
        Ui.SetText(_tableInfo, tableText);
        _pileCard.AccessibilityName = $"Pile: {CardText.Spoken(view.TopCard)}. Press to look back at the last plays.";
        Ui.ArtOf(_draw)!.Caption = view.DrawPileCount == 0 ? "Draw (empty)" : "Draw";
        _draw.AccessibilityName = view.DrawPileCount == 0 ? "Draw pile, empty" : "Draw pile";
    }

    private void RefreshHand(TableView view)
    {
        // Keep controller focus on the same card (or the same place) across the rebuild.
        var focused = GetViewport().GuiGetFocusOwner();
        var focusedCard = focused is HandCard held && held.GetParent() == _hand ? held.Card : (Card?)null;
        var focusedIndex = focusedCard is not null ? focused!.GetIndex() : -1;
        Ui.Clear(_hand);
        foreach (var slot in view.MyHand)
        {
            var order = _selected.IndexOf(slot.Card);
            var button = Ui.StyleCard(
                new HandCard { Card = slot.Card, FaceVisible = slot.Visible, Moved = MoveCard, TooltipText = "Click to select, drag to move" },
                slot.Visible ? slot.Card : null,
                order >= 0 ? $"{order + 1}" : null,
                selected: order >= 0,
                size: CardSize);
            var card = slot.Card;
            button.Pressed += () => ToggleSelected(card);
            if (_table.Lesson is { CardsToPlay: { Count: > 0 } wanted } && !wanted.Contains(card))
            {
                button.Modulate = new Color(0.5f, 0.5f, 0.5f); // the practice round asks for other cards; not see-through, as cards overlap
            }

            _hand.AddChild(button);
            FlipIn(button, card);
            if (focusedCard == card)
            {
                button.GrabFocus();
            }
        }

        if (focusedIndex >= 0 && GetViewport().GuiGetFocusOwner() is null && _hand.GetChildCount() > 0)
        {
            _hand.GetChild<Control>(Math.Min(focusedIndex, _hand.GetChildCount() - 1)).GrabFocus();
        }

        FitHand();
    }

    /// <summary>Overlaps the hand cards when they don't fit side by side, keeping a tappable strip of each; scrolls past that.</summary>
    private void FitHand()
    {
        var count = _hand.GetChildCount();
        var width = _handScroll.Size.X > 0 ? _handScroll.Size.X : GetViewportRect().Size.X - 80;
        var card = CardSize * 2.8f;
        var separation = count <= 1 ? 6 : (width - 4 - count * card) / (count - 1);
        _hand.AddThemeConstantOverride("separation", (int)Math.Clamp(separation, MinCardStrip - card, 6));
        _handScroll.ClipContents = separation < MinCardStrip - card; // only when it scrolls, so lifted cards keep their tops
    }

    private void RefreshPlays(TableView view)
    {
        Ui.Clear(_plays);
        _plays.AddThemeConstantOverride("separation", 6);
        var challengeable = false;
        if (view.RecentPlays.LastOrDefault() is { } latest)
        {
            var unseen = latest.CardCount - latest.Shown.Count;
            Ui.SetText(_lastPlay, $"Last play: {_table.NameOf(latest.Player)}, {CardText.Short(latest.Shown)}" + (unseen > 0 ? $" (+{unseen} hidden)" : ""));
        }
        else
        {
            Ui.SetText(_lastPlay, "");
        }

        var inspecting = _table.HumanInRound ? _table.Round?.InspectingOf(_table.HumanSeat) : null;
        if (_table.Options.SneakCardsAllowed && view.RecentPlays.Count > 0)
        {
            _plays.AddChild(StackHint());
        }

        foreach (var play in view.RecentPlays.Reverse())
        {
            _plays.AddChild(PlayRow(play, inspecting, out var canChallenge));
            challengeable |= canChallenge;
        }

        if (_compact)
        {
            _more.Text = challengeable ? "☰ More •" : "☰ More"; // a challenge can be made from the drawer
        }
    }

    private Label StackHint()
    {
        var hint = Ui.Label("A stack shows only its top card. Inspect it to see every card; everyone sees that you're looking.", _compact ? 15 : 13, new Color(Art.Cream, 0.7f));
        hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        hint.CustomMinimumSize = new Vector2(300, 0);
        return hint;
    }

    /// <summary>One reviewable play: who played it, what was shown, a called suit, and Inspect/Hide/Challenge in sneak games.</summary>
    private Control PlayRow(PlayView play, int? inspecting, out bool challengeable)
    {
        challengeable = false;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var name = Ui.Label(_table.NameOf(play.Player), _compact ? 17 : 15);
        name.CustomMinimumSize = new Vector2(_compact ? 70 : 60, 0);
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(name);
        row.AddChild(PlayCards(play));
        if (play.ChosenSuit is { } suit)
        {
            var called = Ui.Label($"→ {CardText.SuitSymbol(suit)}", _compact ? 20 : 17);
            called.AccessibilityName = $"called {suit}";
            called.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(called);
        }

        var spacer = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        row.AddChild(spacer);
        if (_table.Options.SneakCardsAllowed && play.Player != _table.HumanSeat && _table.HumanInRound)
        {
            var back = play.PlaysBack;
            var font = _compact ? 17 : 13;
            if (inspecting == back)
            {
                row.AddChild(Center(Touch(Ui.Button("Hide", () => Send(new StopInspecting(_table.HumanSeat)), font))));
            }
            else if (play.CardCount > 1)
            {
                row.AddChild(Center(Touch(Ui.Button("Inspect", () => Send(new InspectPlay(_table.HumanSeat, back)), font))));
            }

            if (_table.Round?.CanChallenge(_table.HumanSeat, back) == true)
            {
                challengeable = true;
                row.AddChild(Center(Touch(Ui.Button("Challenge", () => Send(new Challenge(_table.HumanSeat, back)), font))));
            }
        }

        return row;
    }

    private static T Center<T>(T control) where T : Control
    {
        control.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return control;
    }

    /// <summary>
    /// A play drawn as cards: shown cards face up in play order; cards still hidden (an uninspected stack) as backs tucked
    /// under the top card, so it looks like a stack.
    /// </summary>
    private Control PlayCards(PlayView play)
    {
        var size = _compact ? new Vector2(40, 56) : new Vector2(32, 45);
        var cards = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var hidden = play.CardCount - play.Shown.Count;
        cards.AddThemeConstantOverride("separation", hidden > 0 ? -(int)(size.X * 0.65f) : -(int)(size.X * 0.25f));
        for (var i = 0; i < hidden; i++)
        {
            cards.AddChild(new CardArt { CustomMinimumSize = size });
        }

        foreach (var card in play.Shown)
        {
            cards.AddChild(new CardArt { Card = card, CustomMinimumSize = size });
        }

        return cards;
    }

    private void RefreshActions(TableView view)
    {
        var playing = _table.Stage == TableStage.Playing;
        var myTurn = playing && view.IsMyTurn;
        _play.Disabled = !myTurn || _selected.Count == 0;
        _draw.Disabled = !myTurn || view.Phase != TurnPhase.AwaitingPlay || view.HasDrawnThisTurn;
        _draw.Modulate = _draw.Disabled ? new Color(1, 1, 1, 0.55f) : Colors.White;
        _endTurn.Disabled = !myTurn || view.Phase != TurnPhase.AwaitingPlay || !view.HasDrawnThisTurn;
        _accept.Disabled = !myTurn || view.Phase != TurnPhase.AwaitingAnswer;
        _suitRow.Visible = _awaitingSuitFor is not null;

        var callOut = _callOut.GetPopup();
        callOut.Clear();
        foreach (var seat in view.Seats.Where(s => !s.IsViewer && s.Status == PlayerStatus.Active))
        {
            callOut.AddItem($"Call out {seat.Name} (missed \"Last card\")", seat.Player);
        }

        var display = _display.GetPopup();
        display.Clear();
        display.AddItem("Standard (all cards shown)", 0);
        display.AddItem("Stacked (only the top card shows)", 1);
        for (var k = 1; k < view.MyHand.Count && k <= 8; k++)
        {
            display.AddItem($"Split: stack the first {k}", 100 + k);
        }
    }

    private void RefreshOverlay()
    {
        _nextRound.GetParent()?.RemoveChild(_nextRound); // keep the reusable label alive
        Ui.Clear(_overlay);
        if (_table.Stage == TableStage.Playing)
        {
            _overlay.Visible = false;
            return;
        }

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        switch (_table.Stage)
        {
            case TableStage.ChoosingDealSize:
                column.AddChild(Ui.Label("You deal. How many cards each?", 22, Ui.Highlight));
                foreach (var size in _table.Game.AllowedDealSizes)
                {
                    var cards = size;
                    column.AddChild(Ui.Button($"{size}  {DealSizes.Name(size)}", () => _table.ChooseDealSize(cards), 18));
                }

                break;
            case TableStage.RoundOver when _table.Lesson is not null:
                PracticeFinished?.Invoke();
                column.AddChild(Ui.Title("Nicely done!", 30));
                column.AddChild(Ui.Label("You know the basics. The Rules screen has the rest,\nand tips come up in your first games.", 18));
                column.AddChild(Ui.Label(Summary(), 16));
                column.AddChild(Ui.Button("Back to menu", () => BackToMenu?.Invoke(), 20));
                column.AddChild(Ui.Button("Practice again", () => PracticeAgain?.Invoke(), 18));
                break;
            case TableStage.RoundOver:
            case TableStage.GameOver:
                column.AddChild(Ui.Label(Summary(), 18));
                if (_table.Stage == TableStage.GameOver)
                {
                    column.AddChild(Ui.Button("Back to menu", () => BackToMenu?.Invoke(), 20));
                }
                else if (_table.HumanEliminated)
                {
                    column.AddChild(_nextRound); // rounds start by themselves while watching
                }
                else
                {
                    column.AddChild(Ui.Button("Next round", () => { _log.AddText("\n— next round —\n"); _table.NextRound(); }, 20));
                }
                break;
            default:
                _overlay.Visible = false;
                return;
        }

        _overlay.AddChild(Ui.PanelOf(column, Ui.Panel, Ui.Highlight));
        _overlay.Visible = true;
    }

    private string Summary()
    {
        if (_table.LastSummary is not { } summary)
        {
            return "";
        }

        var result = summary.Result;
        var lines = new List<string>
        {
            result.Winner is { } winner ? $"{_table.NameOf(winner)} won the round {EventText.HowWon(result.Reason)}." : "The round was cancelled.",
            "",
        };
        foreach (var (player, lost) in result.PointsLost.OrderBy(kv => kv.Key))
        {
            lines.Add($"{_table.NameOf(player)}: lost {lost}, life now {_table.Game.LifePoints[player]}");
        }

        lines.AddRange(summary.Eliminated.Select(p => $"{_table.NameOf(p)} is eliminated."));
        lines.AddRange(summary.Expelled.Select(p => $"{_table.NameOf(p)} is expelled for hoarding."));
        if (summary.GameWinner is { } champion)
        {
            lines.Add("");
            lines.Add(champion == _table.HumanSeat ? "You win the game!" : $"{_table.NameOf(champion)} wins the game.");
        }

        return string.Join("\n", lines);
    }

    /// <summary>Assisted-mode hints, refreshed every frame. Empty in standard play.</summary>
    private void UpdateAssist()
    {
        if (!Assisted || _table.Round is not { } round || !_table.HumanInRound || _table.Stage != TableStage.Playing)
        {
            _assist.Text = "";
            return;
        }

        var hints = new List<string>();
        var reminders = round.Reminders(_table.HumanSeat);
        if (reminders.HasFlag(Announcement.Lock))
        {
            hints.Add("There's a Lock on the pile: call \"Lock!\"");
        }

        if (reminders.HasFlag(Announcement.LastCard))
        {
            hints.Add("Remember to say \"Last card\".");
        }

        var cards = _awaitingSuitFor ?? _selected;
        if (cards.Count > 0 && round.CurrentPlayer == _table.HumanSeat && round.Phase == TurnPhase.AwaitingPlay)
        {
            var preview = round.PreviewEffects(_table.HumanSeat, cards);
            var own = preview.Where(e => e.Target == _table.HumanSeat).ToList();
            if (own.Count > 0)
            {
                var drawn = own.Where(e => e.Kind == AttackKind.Draw).Sum(e => e.DrawCount);
                hints.Add(drawn > 0
                    ? $"Careful: this stack comes back around to you. You'd draw {drawn}."
                    : "Careful: this stack comes back around and skips you.");
            }

            // Ending 9s reverse play and hand the turn to the last player hit (RULES.md "Stacking power cards").
            var endingNines = Round.EndingNines(cards);
            if (preview.Count > 0 && endingNines % 2 == 1 && round.CheckStack(cards) is null
                && preview[^1].Target != _table.HumanSeat && round.Players.Count(p => round.StatusOf(p) == PlayerStatus.Active) >= 3)
            {
                var nines = endingNines == 1 ? "your 9 gives" : "your 9s give";
                hints.Add($"Careful: {nines} the turn to {_table.NameOf(preview[^1].Target)}, and play goes the other way.");
            }
        }

        _assist.Text = string.Join("   ", hints);
    }

    private void UpdateTurnInfo()
    {
        UpdateAssist();
        if (_table.View() is not { } view || _table.Stage != TableStage.Playing)
        {
            _turnInfo.Text = "";
            _announcedTurn = "";
            return;
        }

        var who = view.CurrentPlayer == _table.HumanSeat ? "Your" : $"{_table.NameOf(view.CurrentPlayer)}'s";
        var text = view.Phase switch
        {
            TurnPhase.AwaitingAnswer when view.IsMyTurn => "You're attacked: answer with one card, or accept.",
            TurnPhase.AwaitingAnswer => $"{_table.NameOf(view.CurrentPlayer)} must answer or accept.",
            TurnPhase.Cooldown => $"Round ending in {view.CooldownRemaining?.TotalSeconds:0}s. Spot a Lock? Call it now.",
            _ => $"{who} turn.",
        };
        if (!_table.HumanInRound)
        {
            text = $"You're out of the game; watching. {text}";
        }

        if (view.WaitRemaining > TimeSpan.Zero && view.Phase != TurnPhase.Cooldown)
        {
            text += $"  (next move in {view.WaitRemaining.TotalSeconds:0.0}s)";
        }

        _turnInfo.Text = text;
        var spoken = view.Phase == TurnPhase.Cooldown ? "Round ending. Spot a Lock? Call it now." : text.Split("  (next move")[0];
        if (spoken != _announcedTurn)
        {
            _announcedTurn = spoken;
            Announce(spoken);
        }
    }

    /// <summary>Has screen readers say <paramref name="text"/> (the live region reads each change).</summary>
    private void Announce(string text)
    {
        var spoken = Ui.Spoken(text);
        _announcer.Text = spoken == _announcer.Text ? spoken + " " : spoken; // the same words again still count as a change
    }

    // ------------------------------------------------------------------ actions

    private void Send(PlayerAction action)
    {
        var result = _table.Apply(action);
        Ui.SetText(_status, result.Succeeded ? "" : result.Error ?? "That isn't allowed.");
        if (result.Succeeded && action is WildJacks.Core.Rules.PlayCards or DrawCard or EndTurn or AcceptAttack && _tip is not (Tip.CalledOut or Tip.Hoarding))
        {
            _tip = null; // the moment it was about has passed
        }

        if (result.Succeeded && action is PlayCards)
        {
            _selected.Clear();
            _withLastCard.ButtonPressed = false;
            _withLock.ButtonPressed = false;
        }

        _selectionVersion++;
    }

    private void ToggleSelected(Card card)
    {
        if (!_selected.Remove(card))
        {
            _selected.Add(card);
        }

        _awaitingSuitFor = null;
        _selectionVersion++;
    }

    /// <summary>For screenshots: selects hand cards by position (from 0), in the given order.</summary>
    public void SelectForShot(IEnumerable<int> positions)
    {
        var cards = _hand.GetChildren().OfType<HandCard>().Select(c => c.Card).ToList();
        _selected.Clear();
        _selected.AddRange(positions.Where(i => i < cards.Count).Select(i => cards[i]));
        _selectionVersion++;
    }

    private void PlaySelected(Suit? suit)
    {
        var cards = _awaitingSuitFor ?? _selected.ToList();
        if (cards.Count == 0)
        {
            return;
        }

        if (cards[^1].IsWild && suit is null)
        {
            _awaitingSuitFor = cards; // ask for a suit first
            _selectionVersion++;
            return;
        }

        _awaitingSuitFor = null;
        var announce = (_withLastCard.ButtonPressed ? Announcement.LastCard : Announcement.None)
            | (_withLock.ButtonPressed ? Announcement.Lock : Announcement.None);
        Send(new PlayCards(_table.HumanSeat, cards, suit, announce));
    }

    private void OnDisplayChosen(long id)
    {
        var action = id switch
        {
            0 => new SetHandDisplay(_table.HumanSeat, HandDisplay.Standard),
            1 => new SetHandDisplay(_table.HumanSeat, HandDisplay.Stacked),
            _ => new SetHandDisplay(_table.HumanSeat, HandDisplay.Split, (int)id - 100),
        };
        Send(action);
    }

    private void MoveSelected(int step)
    {
        if (_table.Round is not { } round || _selected.Count == 0 || !_table.HumanInRound)
        {
            return;
        }

        var hand = round.HandOf(_table.HumanSeat).ToList();
        var index = hand.IndexOf(_selected[0]);
        var target = index + step;
        if (index < 0 || target < 0 || target >= hand.Count)
        {
            return;
        }

        (hand[index], hand[target]) = (hand[target], hand[index]);
        Send(new ArrangeHand(_table.HumanSeat, hand));
    }

    /// <summary>Drag-to-reorder: puts <paramref name="moved"/> just before or after <paramref name="target"/>.</summary>
    private void MoveCard(Card moved, Card target, bool after)
    {
        if (_table.Round is not { } round || !_table.HumanInRound)
        {
            return;
        }

        var hand = round.HandOf(_table.HumanSeat).ToList();
        if (!hand.Remove(moved) || hand.IndexOf(target) is var index && index < 0)
        {
            return; // the hand changed during the drag
        }

        hand.Insert(after ? index + 1 : index, moved);
        if (!hand.SequenceEqual(round.HandOf(_table.HumanSeat)))
        {
            Send(new ArrangeHand(_table.HumanSeat, hand));
        }
    }

    private void SortHand()
    {
        if (_table.Round is not { } round || !_table.HumanInRound)
        {
            return;
        }

        var sorted = round.HandOf(_table.HumanSeat).OrderBy(c => c.Suit ?? (Suit)99).ThenBy(c => c.Rank).ToList();
        Send(new ArrangeHand(_table.HumanSeat, sorted));
    }
}
