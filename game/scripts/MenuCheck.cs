using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>
/// Headless self-check for the in-match menu (<c>-- --smoke --menu-check</c>, also with <c>--lesson</c> or <c>--phone</c>):
/// once the smoke game is under way it opens the menu, checks the game clock, the log and the computer players stand
/// still while it's open, visits Rules, Settings (only the mid-game settings), the text-size rebuild and the leave
/// question, resumes, and checks the game moves on. The smoke test then plays the game to its end as usual.
/// Runs while the tree is paused (<see cref="Node.ProcessModeEnum.Always"/>). Doesn't change any saved setting.
/// </summary>
public partial class MenuCheck(Func<TableScreen?> screen, Func<LocalTable?> table, Action<TableScreen> rebuild) : Node
{
    private readonly Queue<(double Wait, Action Step)> _steps = new();
    private double _wait = 1.0; // let the deal finish and the game start
    private bool _planned;
    private (TimeSpan Now, int Log, TimeSpan Wait) _frozen;
    private Round? _frozenRound;
    private TableScreen? _before;
    private double _resumedFor;
    private bool _watching;
    private bool _done;

    private sealed class CheckFailed(string why) : Exception(why);

    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    public override void _Process(double delta)
    {
        if (_done)
        {
            return;
        }

        _wait -= delta;
        if (_wait > 0)
        {
            return;
        }

        try
        {
            if (!_planned)
            {
                if (table() is not { Stage: TableStage.Playing, Round: { } round } || round.Log.Count < 3 || screen() is null)
                {
                    return; // wait for a game in progress
                }

                _planned = true;
                Plan();
            }
            else if (_watching)
            {
                WatchResume(delta);
            }
            else if (_steps.TryDequeue(out var next))
            {
                next.Step();
                _wait = next.Wait;
            }
        }
        catch (CheckFailed failed)
        {
            Fail(failed.Message);
        }
    }

    private TableMenu Menu => screen()!.Menu;

    private (TimeSpan, int, TimeSpan) Snapshot()
    {
        var t = table()!;
        return (t.Round?.Now ?? TimeSpan.Zero, t.Round?.Log.Count ?? -1, t.View()?.WaitRemaining ?? TimeSpan.Zero);
    }

    private void Plan()
    {
        Step(0, () =>
        {
            screen()!.OpenMenu();
            Expect(Menu.IsOpen && Menu.Current == TableMenu.Page.Home, "the menu didn't open on its home page");
            Expect(GetTree().Paused, "opening the menu didn't pause the table");
            _frozen = Snapshot();
            _frozenRound = table()!.Round;
        });

        // 1.5 s of real time is 30 s of game time at the smoke test's speed: plenty for computer players to move.
        Step(1.5, () =>
        {
            Expect(Snapshot() == _frozen, $"the game moved while the menu was open: {_frozen} -> {Snapshot()}");
            Menu.ShowPage(TableMenu.Page.Rules);
        });
        Step(0.2, () =>
        {
            Expect(Find<RulesScreen>(Menu).Any(), "Rules didn't show the rules screen");
            Menu.ShowPage(TableMenu.Page.Home); // what Back does
            Expect(!Find<RulesScreen>(Menu).Any(), "Back from Rules didn't return to the menu");
            Menu.ShowPage(TableMenu.Page.Settings);
        });
        Step(0.2, () =>
        {
            Expect(Menu.Settings is { InGame: true }, "Settings didn't show the in-game settings");
            var texts = Find<Button>(Menu.Settings!).Select(b => b.Text).ToList();
            Expect(!texts.Any(t => t.StartsWith("Assisted mode")), "mid-game settings show assisted mode");
            Expect(!texts.Contains("All versions"), "mid-game settings show the Updates section");
            Expect(texts.Contains("First-time tips") && texts.Contains("High-contrast cards")
                && Find<OptionButton>(Menu.Settings!).Any(o => o.ItemCount == CardPalettes.Modes.Count && o.GetItemText(0) == CardPalettes.DisplayName(CardColors.Standard)), "a mid-game setting is missing");
            _before = screen();
            rebuild(_before!); // what a text size change does, without saving a new size
        });
        Step(0.2, () =>
        {
            Expect(screen() is { } now && now != _before && now.IsInsideTree(), "the table wasn't rebuilt");
            Expect(Menu.IsOpen && Menu.Current == TableMenu.Page.Settings, "the rebuilt table didn't reopen Settings");
            Expect(GetTree().Paused, "the rebuild unpaused the table");
            Expect(Snapshot() == _frozen, "the game moved during the rebuild");
            Menu.ShowPage(TableMenu.Page.ConfirmLeave);
        });
        Step(0.2, () =>
        {
            Expect(Menu.Current == TableMenu.Page.ConfirmLeave, "Leave game didn't ask first");
            Expect(screen()!.IsInsideTree(), "asking to leave left the game");
            Menu.ShowPage(TableMenu.Page.Home); // Cancel
            Menu.Close(); // Resume
            Expect(!Menu.IsOpen && !GetTree().Paused, "Resume didn't close the menu and unpause");
            _watching = true;
        });
    }

    /// <summary>After Resume the game clock must move on, and the log too (a computer player or the smoke bot moves).</summary>
    private void WatchResume(double delta)
    {
        _resumedFor += delta;
        var (now, log, _) = Snapshot();
        if (table()!.Round != _frozenRound || now > _frozen.Now && log > _frozen.Log)
        {
            _done = true;
            var layout = Device.Phone ? Device.Portrait ? "phone portrait" : "phone landscape" : "desktop";
            GD.Print($"Menu check passed ({layout} layout): paused at log {_frozen.Log}, game clock {_frozen.Now.TotalSeconds:0.0}s, nothing moved for 1.5s; Rules, Settings, rebuild and leave question checked; resumed and the game moved on.");
        }
        else if (_resumedFor > 10)
        {
            throw new CheckFailed($"the game didn't move on after Resume: clock {now}, log {log}");
        }
    }

    private void Step(double wait, Action step) => _steps.Enqueue((wait, step));

    private static IEnumerable<T> Find<T>(Node root) where T : Node
    {
        foreach (var child in root.GetChildren())
        {
            if (child is T match)
            {
                yield return match;
            }

            foreach (var deeper in Find<T>(child))
            {
                yield return deeper;
            }
        }
    }

    private static void Expect(bool ok, string why)
    {
        if (!ok)
        {
            throw new CheckFailed(why);
        }
    }

    private void Fail(string why)
    {
        _done = true;
        _steps.Clear();
        GD.PrintErr($"Menu check failed: {why}");
        GetTree().Paused = false;
        GetTree().Quit(1);
    }
}
