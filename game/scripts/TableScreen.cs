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
    private readonly CardArt _pileCard = new() { CustomMinimumSize = new Vector2(124, 172), SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _tableInfo = Ui.Label("", 16);
    private readonly Label _turnInfo = Ui.Label("", 20, Ui.Highlight);
    private readonly Label _status = Ui.Label("", 16, Ui.Warning);
    private readonly HBoxContainer _hand = new();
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

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 16);
        }

        AddChild(margin);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 16);
        margin.AddChild(columns);

        columns.AddChild(Ui.FeltOf(BuildMain()));
        columns.AddChild(BuildSide());

        _overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_overlay);
        AddChild(BuildOutPrompt());
        AddChild(_fx);

        _callOut.GetPopup().IdPressed += id => Send(new CallOut(_table.HumanSeat, (int)id));
        _display.GetPopup().IdPressed += OnDisplayChosen;
        Refresh();
    }

    public override void _ExitTree()
    {
        if (_nextRound.GetParent() is null)
        {
            _nextRound.QueueFree();
        }
    }

    public override void _Process(double delta)
    {
        _table.Update(TimeSpan.FromSeconds(delta * TimeScale));
        foreach (var line in _table.ReadNewLines())
        {
            _log.AddText(line + "\n");
        }

        _clock += delta;
        _fx.TimeScale = TimeScale;
        ScanForEffects();

        if (HandCard.IsDragging)
        {
            UpdateTurnInfo();
            return; // rebuilding the hand mid-drag would pull the card out from under the cursor; catch up after the drop
        }

        var signature = HashCode.Combine(_table.Stage, _table.Round?.Log.Count ?? -1, _selectionVersion, _awaitingSuitFor is null);
        if (signature != _signature)
        {
            _signature = signature;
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
        _outPrompt.OffsetTop = 130;
        _outPrompt.OffsetBottom = 290;
        _outPrompt.OffsetRight = -360; // centered over the table, clear of the side panel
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
        _draw = Ui.StyleCard(new Button { TooltipText = "Draw a card" }, null, size: 40, caption: "Draw");
        _draw.Pressed += () => Send(new DrawCard(_table.HumanSeat));
        _draw.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        center.AddChild(_draw);
        center.AddChild(_pileCard);
        var info = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        info.AddChild(_tableInfo);
        info.AddChild(_turnInfo);
        center.AddChild(info);
        main.AddChild(center);

        main.AddChild(_status);
        main.AddChild(_assist);

        foreach (var suit in Enum.GetValues<Suit>())
        {
            _suitRow.AddChild(Ui.Button($"Call {CardText.SuitSymbol(suit)}", () => PlaySelected(suit), 20));
        }

        _suitRow.AddChild(Ui.Button("Cancel", () => { _awaitingSuitFor = null; _selectionVersion++; }));
        main.AddChild(_suitRow);

        var handScroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 124), VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _hand.AddThemeConstantOverride("separation", 6);
        _hand.Alignment = BoxContainer.AlignmentMode.Center;
        _hand.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        handScroll.AddChild(_hand);
        main.AddChild(handScroll);

        var turnActions = new HBoxContainer();
        turnActions.AddThemeConstantOverride("separation", 8);
        _play = Ui.Button("Play selected", () => PlaySelected(null), 18);
        _accept = Ui.Button("Accept attack", () => Send(new AcceptAttack(_table.HumanSeat)), 18);
        _endTurn = Ui.Button("End turn", () => Send(new EndTurn(_table.HumanSeat)), 18);
        turnActions.AddChild(_play);
        turnActions.AddChild(_accept);
        turnActions.AddChild(_endTurn);
        turnActions.AddChild(_withLastCard);
        turnActions.AddChild(_withLock);
        main.AddChild(turnActions);

        var anyTime = new HBoxContainer();
        anyTime.AddThemeConstantOverride("separation", 8);
        anyTime.AddChild(Ui.Button("\"Last card!\"", () => Send(new Announce(_table.HumanSeat, Announcement.LastCard))));
        anyTime.AddChild(Ui.Button("\"Lock!\"", () => Send(new Announce(_table.HumanSeat, Announcement.Lock))));
        anyTime.AddChild(_callOut);
        anyTime.AddChild(_display);
        anyTime.AddChild(Ui.Button("◀ Move", () => MoveSelected(-1)));
        anyTime.AddChild(Ui.Button("Move ▶", () => MoveSelected(1)));
        anyTime.AddChild(Ui.Button("Sort", SortHand));
        main.AddChild(anyTime);
        return main;
    }

    private Control BuildSide()
    {
        var side = new VBoxContainer { CustomMinimumSize = new Vector2(340, 0) };
        side.AddChild(Ui.Label("Last plays", 18, Ui.Highlight));
        side.AddChild(_plays);
        side.AddChild(Ui.Label("Table log", 18, Ui.Highlight));
        _log.AddThemeFontSizeOverride("normal_font_size", 14);
        side.AddChild(Ui.PanelOf(_log, Ui.Panel));
        side.GetChild<PanelContainer>(side.GetChildCount() - 1).SizeFlagsVertical = SizeFlags.ExpandFill;
        side.AddChild(Ui.Button("Leave game", () => BackToMenu?.Invoke()));
        return side;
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
            if (_fx.Enabled)
            {
                stagger = Animate(round, round.Log[_fxIndex], stagger);
            }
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
        var size = new Vector2(26 * 2.8f, 26 * 3.9f);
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
        RefreshActions(view);
    }

    private void RefreshSeats(TableView view)
    {
        Ui.Clear(_seats);
        foreach (var seat in view.Seats)
        {
            var box = new VBoxContainer { CustomMinimumSize = new Vector2(170, 0) };
            var title = seat.Name + (seat.IsDealer ? "  (dealer)" : "");
            var heading = Ui.Title(title, 19, seat.IsCurrent ? Ui.Highlight : Art.Cream);
            box.AddChild(heading);
            box.AddChild(Ui.Label($"Life: {seat.LifePoints}", 15));
            if (!seat.InGame)
            {
                box.AddChild(Ui.Label("Out of the game", 15));
            }
            else if (seat.Status is { } status && status != PlayerStatus.Active)
            {
                box.AddChild(Ui.Label(status.ToString(), 15));
            }
            else
            {
                var cards = seat.HasStack ? $"{seat.SpreadCards} cards + a stack" : $"{seat.SpreadCards} cards";
                box.AddChild(Ui.Label($"{cards}  [{seat.Display}]", 15));
            }

            if (seat.IsInspecting)
            {
                box.AddChild(Ui.Label("(inspecting a play)", 14, Ui.Highlight));
            }

            if (seat.InGame && seat.Status is null or PlayerStatus.Active && !seat.IsViewer)
            {
                box.AddChild(MiniHand(seat.SpreadCards + (seat.HasStack ? 1 : 0)));
            }

            var panel = Ui.PanelOf(box, new Color(Art.LeatherDark, 0.95f), seat.IsCurrent ? Ui.Highlight : null);
            _seatPanels[seat.Player] = panel;
            _seats.AddChild(panel);
        }
    }

    /// <summary>A small fan of card backs showing how many cards an opponent holds.</summary>
    private static Control MiniHand(int count)
    {
        var fan = new HBoxContainer();
        fan.AddThemeConstantOverride("separation", -8);
        for (var i = 0; i < Math.Min(count, 12); i++)
        {
            fan.AddChild(new CardArt { CustomMinimumSize = new Vector2(18, 26) });
        }

        return fan;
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
        _tableInfo.Text = $"{suit}Play goes {direction}\nDraw pile: {view.DrawPileCount}{attack}";
        Ui.ArtOf(_draw)!.Caption = $"Draw ({view.DrawPileCount})";
    }

    private void RefreshHand(TableView view)
    {
        Ui.Clear(_hand);
        foreach (var slot in view.MyHand)
        {
            var order = _selected.IndexOf(slot.Card);
            var button = Ui.StyleCard(
                new HandCard { Card = slot.Card, FaceVisible = slot.Visible, Moved = MoveCard, TooltipText = "Click to select, drag to move" },
                slot.Visible ? slot.Card : null,
                order >= 0 ? $"{order + 1}" : null,
                selected: order >= 0);
            var card = slot.Card;
            button.Pressed += () => ToggleSelected(card);
            _hand.AddChild(button);
            FlipIn(button, card);
        }
    }

    private void RefreshPlays(TableView view)
    {
        Ui.Clear(_plays);
        foreach (var play in view.RecentPlays.Reverse())
        {
            var row = new HBoxContainer();
            var hidden = play.CardCount - play.Shown.Count;
            var cards = CardText.Short(play.Shown) + (hidden > 0 ? $" (+{hidden} hidden)" : "");
            var suit = play.ChosenSuit is { } s ? $" → {CardText.SuitSymbol(s)}" : "";
            row.AddChild(Ui.Label($"{_table.NameOf(play.Player)}: {cards}{suit}", 15));
            if (_table.Options.SneakCardsAllowed && play.Player != _table.HumanSeat)
            {
                var back = play.PlaysBack;
                row.AddChild(Ui.Button("Inspect", () => Send(new InspectPlay(_table.HumanSeat, back)), 13));
                if (_table.Round?.CanChallenge(_table.HumanSeat, back) == true)
                {
                    row.AddChild(Ui.Button("Challenge", () => Send(new Challenge(_table.HumanSeat, back)), 13));
                }
            }

            _plays.AddChild(row);
        }

        if (_table.HumanInRound && _table.Round?.InspectingOf(_table.HumanSeat) is not null)
        {
            _plays.AddChild(Ui.Button("Stop inspecting", () => Send(new StopInspecting(_table.HumanSeat)), 13));
        }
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
            result.Winner is { } winner ? $"{_table.NameOf(winner)} won the round ({result.Reason})." : "The round was cancelled.",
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
            var own = round.PreviewEffects(_table.HumanSeat, cards).Where(e => e.Target == _table.HumanSeat).ToList();
            if (own.Count > 0)
            {
                var drawn = own.Where(e => e.Kind == AttackKind.Draw).Sum(e => e.DrawCount);
                hints.Add(drawn > 0
                    ? $"Careful: this stack comes back around to you. You'd draw {drawn}."
                    : "Careful: this stack comes back around and skips you.");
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
    }

    // ------------------------------------------------------------------ actions

    private void Send(PlayerAction action)
    {
        var result = _table.Apply(action);
        _status.Text = result.Succeeded ? "" : result.Error ?? "That isn't allowed.";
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
