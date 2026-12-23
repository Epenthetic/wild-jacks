using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>
/// Headless self-check for looking back at the pile and the play cues (<c>-- --smoke --pile-check</c>, also with
/// <c>--phone</c>; <c>--smoke-seed=15</c> starts on a Jack with a computer player first, <c>--smoke-seed=11</c> on a 9):
/// <list type="number">
/// <item>The starting-card banner text for a Jack, a 9, a Joker and a plain card.</item>
/// <item>If the first round starts on a wild card or a 9, the banner shows and computer players wait until it has been up
/// for its hold time.</item>
/// <item>Tapping the pile highlights it and offers Check/Cancel; Cancel changes nothing in the round.</item>
/// <item>Check opens the view: the round's public viewing state is on, the eye shows above the human's seat with its
/// accessible name, and the view never holds more than <c>GameOptions.ReviewablePlays</c> plays.</item>
/// <item>The game doesn't pause: the clock and the log move on while the view is open, and the rows follow them.</item>
/// <item>A computer play has shown its "Bot N played ..." note.</item>
/// <item>Done closes the view, ends the viewing state and hides the eye.</item>
/// </list>
/// Uses method calls, not simulated taps: headless Godot doesn't route input to the UI (see <see cref="PadCheck"/>).
/// The smoke test then plays the game to its end as usual.
/// </summary>
public partial class PileCheck(Func<TableScreen?> screen, Func<LocalTable?> table) : Node
{
    private readonly Queue<(double Wait, Func<bool> Step)> _steps = new();
    private double _elapsed;
    private double _lastDelta;
    private double _wait;
    private bool _done;
    private bool _planned;

    // Starting-card banner (first round only).
    private Round? _firstRound;
    private string? _expectedBanner;
    private double? _bannerAt;
    private double? _firstBotMoveAt;
    private string _startReport = "";

    // Pile view.
    private Round? _viewRound;
    private TimeSpan _viewNow;
    private int _viewLog;

    private sealed class CheckFailed(string why) : Exception(why);

    public override void _Ready()
    {
        try
        {
            CheckBannerTexts();
        }
        catch (CheckFailed failed)
        {
            Fail(failed.Message);
        }
    }

    public override void _ExitTree()
    {
        if (!_done)
        {
            GD.PrintErr("Pile check failed: the game ended before the check finished.");
        }
    }

    public override void _Process(double delta)
    {
        if (_done)
        {
            return;
        }

        _elapsed += delta;
        _lastDelta = delta;
        try
        {
            WatchFirstRound();
            if (!_planned)
            {
                if (!ReadyToLook())
                {
                    return;
                }

                _planned = true;
                Plan();
                _wait = 0;
            }

            _wait -= delta;
            if (_wait > 0 || !_steps.TryPeek(out var next))
            {
                return;
            }

            if (next.Step())
            {
                _steps.Dequeue();
                _wait = _steps.TryPeek(out var following) ? following.Wait : 0;
            }

            if (_steps.Count == 0)
            {
                Pass();
            }
        }
        catch (CheckFailed failed)
        {
            Fail(failed.Message);
        }
    }

    private static string SeatName(int p) => p == 0 ? "You" : $"Bot {p}";

    /// <summary>The banner text on exact layouts: 3 players, the dealer is player 2, so player 0 goes first.</summary>
    private static void CheckBannerTexts()
    {
        string? Banner(string start)
        {
            var hands = new Dictionary<int, IReadOnlyList<Card>>
            {
                [0] = new[] { Card.Parse("3D"), Card.Parse("4D") },
                [1] = new[] { Card.Parse("5D"), Card.Parse("6D") },
                [2] = new[] { Card.Parse("7D"), Card.Parse("8D") },
            };
            var pile = "2C 3C 4C 5C 6C 10C QC KC AC 2S".Split(' ').Select(Card.Parse);
            var round = Round.FromLayout(GameOptions.Standard, dealer: 2, hands, pile, Card.Parse(start));
            return TableScreen.StartingCue(round, SeatName);
        }

        Expect(Banner("JH") == "Starting card: J♥. Any suit may be played. You go first.", $"Jack banner: {Banner("JH")}");
        Expect(Banner("9C") == "Starting card: 9♣. Play goes counterclockwise. Bot 2 goes first.", $"9 banner: {Banner("9C")}");
        Expect(Banner("JokerA") == "Starting card: Joker. Any suit may be played. Bot 1 goes first.", $"Joker banner: {Banner("JokerA")}");
        Expect(Banner("5H") is null, $"a plain starting card shows a banner: {Banner("5H")}");
    }

    /// <summary>Records when the first round's banner shows and when a computer player first moves.</summary>
    private void WatchFirstRound()
    {
        if (screen() is not { } s || table() is not { Round: { } round } t)
        {
            return;
        }

        if (_firstRound is null)
        {
            _firstRound = round;
            _expectedBanner = TableScreen.StartingCue(round, t.NameOf);
            var start = ((RoundStarted)round.Log[0]).StartingCard;
            _startReport = _expectedBanner is null ? $"first round starts on {CardText.Short(start)}: no banner needed" : "";
            s.Fx.NoteShown += text => _bannerAt ??= text == _expectedBanner ? _elapsed : null;
        }

        if (_expectedBanner is null || _startReport.Length > 0 || round != _firstRound)
        {
            if (_startReport.Length == 0)
            {
                throw new CheckFailed("the first round ended before its starting-card banner was checked");
            }

            return;
        }

        if (_bannerAt is null && s.Fx.NotesShown.Contains(_expectedBanner))
        {
            _bannerAt = _elapsed; // a fallback: the NoteShown handler is the precise time
        }

        var botMoved = round.Log.Any(e => e is CardsPlayed p && p.Player != t.HumanSeat || e is CardDrawn { Forced: false } d && d.Player != t.HumanSeat);
        if (_firstBotMoveAt is null && botMoved)
        {
            _firstBotMoveAt = _elapsed;
            Expect(_bannerAt is not null, $"a computer player moved before the banner \"{_expectedBanner}\" showed");
            var held = _firstBotMoveAt.Value - _bannerAt!.Value;
            var needed = 1.5 / s.TimeScale;
            var frame = 2 * _lastDelta; // the check and the table see each change up to a frame apart
            Expect(held >= needed - frame, $"a computer player moved {held:0.000}s after the banner; it should wait {needed:0.000}s (1.5s at x{s.TimeScale})");
            _startReport = $"banner \"{_expectedBanner}\" up {held:0.000}s before the first computer move (needs {needed:0.000}s at x{s.TimeScale})";
        }
        else if (!botMoved && round.Log.OfType<CardsPlayed>().Any())
        {
            _startReport = $"banner \"{_expectedBanner}\" shown; the human played first";
        }
    }

    private bool ReadyToLook() =>
        table() is { Stage: TableStage.Playing, HumanInRound: true, Round: { } round } t
        && round.StatusOf(t.HumanSeat) == PlayerStatus.Active
        && round.Phase is TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer
        && round.ReviewablePlays.Count > 0
        && screen() is { HoldRemaining: 0 }
        && _startReport.Length > 0;

    private void Plan()
    {
        TableScreen S() => screen()!; // looked up each time: the menu check may rebuild the table screen
        var t = table()!;
        var human = t.HumanSeat;
        int LookEvents(Round r) => r.Log.Count(e => e is ReviewingPlays v && v.Player == human);

        Step(0, () =>
        {
            S().PressPile();
            Expect(S().PileChoiceOpen && S().PileHighlighted, "tapping the pile didn't highlight it and offer Check/Cancel");
            Expect(!t.Round!.IsReviewing(human), "tapping the pile alone started viewing");
            return true;
        });
        Step(0.2, () =>
        {
            S().CancelPile();
            Expect(!S().PileChoiceOpen && !S().PileHighlighted, "Cancel didn't close the choice and the highlight");
            Expect(LookEvents(t.Round!) == 0 && !t.Round!.IsReviewing(human), "Cancel told the round you were looking");
            return true;
        });
        Step(0.2, () =>
        {
            if (!ReadyToLook())
            {
                return false; // between rounds or out for a moment: try again
            }

            S().PressPile();
            S().CheckPile();
            var round = t.Round!;
            Expect(S().Review.IsOpen && S().PileHighlighted, "Check didn't open the view of the last plays");
            Expect(round.IsReviewing(human) && LookEvents(round) == 1, "Check didn't set the round's viewing state");
            Expect(t.View()!.Seats[human].IsReviewing, "the table view doesn't show that you're looking");
            Expect(S().Review.PlayRows == round.ReviewablePlays.Count, $"the view shows {S().Review.PlayRows} plays, not the {round.ReviewablePlays.Count} reviewable ones");
            Expect(S().Review.PlayRows <= t.Options.ReviewablePlays, $"the view shows more than {t.Options.ReviewablePlays} plays");
            (_viewRound, _viewNow, _viewLog) = (round, round.Now, round.Log.Count);
            return true;
        });
        Step(0.1, () =>
        {
            Expect(S().EyeShowing(human), "no eye above your seat while looking");
            Expect(S().EyeName(human) == "You are looking at the pile", $"the eye's accessible name is \"{S().EyeName(human)}\"");
            return true;
        });

        // 1 s of real time is 20 s of game time at the smoke test's speed: plenty for computer players to move.
        Step(1.0, () =>
        {
            var round = t.Round!;
            if (round != _viewRound || !S().Review.IsOpen)
            {
                Expect(!S().Review.IsOpen, "the view stayed open after the round ended");
                return true; // the round ended while looking: the view closed by itself
            }

            Expect(round.Now > _viewNow && round.Log.Count > _viewLog, $"the game didn't go on while looking: clock {_viewNow} -> {round.Now}, log {_viewLog} -> {round.Log.Count}");
            Expect(S().Review.PlayRows <= t.Options.ReviewablePlays, $"the view shows more than {t.Options.ReviewablePlays} plays");
            Expect(S().Review.PlayRows >= round.ReviewablePlays.Count - 1, "the view didn't follow the new plays");
            Expect(round.IsReviewing(human) && S().EyeShowing(human), "viewing stopped by itself");
            return true;
        });
        Step(0, () =>
        {
            Expect(S().Fx.NotesShown.Any(n => n.StartsWith("Bot ") && (n.Contains(" played ") || n.Contains(" answered with "))), "no \"Bot N played ...\" note was shown for a computer play");
            var round = t.Round!;
            var open = S().Review.IsOpen;
            S().CloseReview();
            Expect(!S().Review.IsOpen && !S().PileHighlighted, "Done didn't close the view and the highlight");
            Expect(!open || !round.IsReviewing(human), "Done didn't end the round's viewing state");
            Expect(!open || round.Log.Any(e => e is ReviewingStopped v && v.Player == human), "Done didn't tell the round you stopped looking");
            return true;
        });
        Step(0.5, () =>
        {
            Expect(!S().EyeShowing(human), "the eye stayed after Done");
            return true;
        });
    }

    private void Step(double wait, Func<bool> step) => _steps.Enqueue((wait, step));

    private static void Expect(bool ok, string why)
    {
        if (!ok)
        {
            throw new CheckFailed(why);
        }
    }

    private void Pass()
    {
        _done = true;
        var layout = Device.Phone ? Device.Portrait ? "phone portrait" : "phone landscape" : "desktop";
        var notes = screen()?.Fx.NotesShown.Count(n => n.StartsWith("Bot ")) ?? 0;
        GD.Print($"Pile check passed ({layout} layout): {_startReport}; tap highlights and offers Check/Cancel, Cancel changes nothing; " +
            $"Check sets the public viewing state and the eye; the view held at most {table()!.Options.ReviewablePlays} plays while the game went on; " +
            $"{notes} computer play notes; Done ends viewing and hides the eye.");
    }

    private void Fail(string why)
    {
        _done = true;
        _steps.Clear();
        GD.PrintErr($"Pile check failed: {why}");
        GetTree().Quit(1);
    }
}
