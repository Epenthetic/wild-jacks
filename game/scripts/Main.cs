using System.Collections.Generic;
using System;
using System.Linq;
using Godot;
using WildJacks.Core.AI;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>
/// Entry scene: switches between the welcome screen, the menus and the table. A normal launch shows the welcome screen
/// first (<see cref="LaunchOrder"/>); the dev and check flags below skip it.
/// Run with <c>-- --smoke</c> for a headless smoke test: a bot plays the human seat through the real UI, then the game quits.
/// Add <c>--lesson</c> to play the practice round instead (also for screenshots), or <c>--tips</c> to preview first-time tips.
/// Run (windowed) with <c>-- --screenshot=path.png</c> to save a picture of the table after a few seconds;
/// add <c>--shot-at=0.4,1.2,6</c> for frames at those seconds (path-1.png, path-2.png, ...), <c>--smoke-players=N</c> (2-6) to change the table size, or <c>--shot-when-out --smoke-seed=N</c> to capture the screen just after the human seat is eliminated, or <c>--phone --show=more</c> for the phone drawer.
/// Run (windowed) with <c>-- --setup-shot=path.png</c> to save a picture of the setup screen; add <c>--show=rules</c>,
/// <c>--show=settings</c>, <c>--show=custom</c> or <c>--show=welcome</c> to capture those instead.
/// Run (windowed) with <c>-- --fx-sheet=path.png</c> to catch the table effects mid-way.
/// Run (windowed) with <c>-- --card-sheet=path.png</c> to save every card design at hand and pile size, for art review.
/// Add <c>--phone</c> to any of these to use the phone layout in a phone-shaped window (see <see cref="Device"/>), plus
/// <c>--portrait</c> to stand it upright; with <c>--screenshot</c>, <c>--turn</c> turns the window after each shot.
/// Add <c>--text-scale=130</c>, <c>--card-colors=red-green</c> (any <see cref="CardPalettes.Key"/>; <c>--four-color</c> is the older name for
/// <c>--card-colors=four-color</c>) or <c>--high-contrast</c> to preview those settings without saving them, and <c>--pad</c> to
/// show controller focus without a controller.
/// Run with <c>-- --drag-check</c> to check drag-to-reorder with simulated mouse input (see <see cref="DragCheck"/>).
/// Run with <c>-- --pad-check</c> to check controller navigation with simulated controller input (see <see cref="PadCheck"/>).
/// Add <c>--menu-check</c> to <c>--smoke</c> to check the in-match menu pauses and resumes the game (see <see cref="MenuCheck"/>).
/// Add <c>--pile-check</c> to <c>--smoke</c> to check looking back at the pile, the eye and the play cues (see <see cref="PileCheck"/>).
/// Run (headless) with <c>-- --phone --layout-check</c> to measure the phone menus in both orientations at every text size (see <see cref="LayoutCheck"/>).
/// Run (headless) with <c>-- --card-colors-check</c> to draw the deck in every card color mode and contrast (see <see cref="CardColorsCheck"/>).
/// </summary>
public partial class Main : Control
{
    private Control? _screen;
    private bool _smoke;
    private SimpleAgent? _smokeDriver;
    private double _smokeSeconds;
    private string? _screenshotPath;
    private bool _shotSelected;
    private bool _reportedOut;
    private Round? _mixRound;
    private int _mixLogSeen;
    private bool _shotWhenOut;
    private readonly Queue<double> _shotTimes = new(new[] { 6.0 });
    private int _shotNumber;
    private double _outSeconds;

    /// <summary>
    /// The dev and test flags (smoke test, screenshots, previews). Only debug builds (the editor) read them: a shipped
    /// export ignores its command line, so another app can't start a bot game or write screenshots to a path it picks.
    /// </summary>
    private static string[] DevArgs() => OS.IsDebugBuild() ? OS.GetCmdlineUserArgs() : System.Array.Empty<string>();

    private readonly WoodBackdrop _backdrop = new();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var args = DevArgs();
        Device.Configure(GetTree().Root, args); // before the theme, which is larger on phones
        Ui.TextScale = args.FirstOrDefault(a => a.StartsWith("--text-scale=")) is { } scaleArg
            ? int.Parse(scaleArg["--text-scale=".Length..]) // preview only, not saved
            : PlayerSettings.TextScale;
        // The flags preview without saving; --four-color is the older name for --card-colors=four-color.
        var colorsArg = args.FirstOrDefault(a => a.StartsWith("--card-colors="))?["--card-colors=".Length..];
        if (colorsArg is not null && !CardPalettes.TryParse(colorsArg, out _))
        {
            GD.PrintErr($"Unknown --card-colors={colorsArg}; use one of: {CardPalettes.Keys}.");
            GetTree().Quit(1);
            return;
        }

        Art.CardColors = colorsArg is not null && CardPalettes.TryParse(colorsArg, out var colors) ? colors
            : args.Contains("--four-color") ? CardColors.FourColor
            : PlayerSettings.CardColors;
        Art.HighContrastCards = args.Contains("--high-contrast") || PlayerSettings.HighContrastCards;
        Theme = Ui.CreateTheme();
        Controller.MapButtons();
        Controller.ModeChanged += OnInputModeChanged;
        if (args.Contains("--pad"))
        {
            Controller.Activate(); // preview controller focus without a controller
        }

        AddChild(_backdrop); // menus only; the table has its own baked scenery
        _smoke = args.Contains("--smoke") || args.Any(a => a.StartsWith("--screenshot="));
        _screenshotPath = args.FirstOrDefault(a => a.StartsWith("--screenshot="))?["--screenshot=".Length..];
        if (_smoke)
        {
            GD.Print("Smoke test: a bot plays the human seat through the UI.");
            _shotWhenOut = args.Contains("--shot-when-out");
            if (args.FirstOrDefault(a => a.StartsWith("--shot-at=")) is { } times)
            {
                _shotTimes.Clear();
                foreach (var time in times["--shot-at=".Length..].Split(','))
                {
                    _shotTimes.Enqueue(double.Parse(time, System.Globalization.CultureInfo.InvariantCulture));
                }
            }
            var seedArg = args.FirstOrDefault(a => a.StartsWith("--smoke-seed="));
            var seed = seedArg is null ? 7 : int.Parse(seedArg["--smoke-seed=".Length..]);
            _smokeDriver = new SimpleAgent(new System.Random(seed));
            if (args.Contains("--menu-check"))
            {
                AddChild(new MenuCheck(() => _screen as TableScreen, () => _smokeTable, RebuildTable));
            }

            if (args.Contains("--pile-check"))
            {
                AddChild(new PileCheck(() => _screen as TableScreen, () => _smokeTable));
            }

            if (args.Contains("--lesson"))
            {
                StartPractice(timeScale: _screenshotPath is null ? 20 : 1);
                return;
            }

            var playersArg = args.FirstOrDefault(a => a.StartsWith("--smoke-players="));
            var smokePlayers = playersArg is null ? (_shotWhenOut ? 4 : 3) : int.Parse(playersArg["--smoke-players=".Length..]);
            StartGame(GameOptions.Quick with { SneakCardsAllowed = true }, smokePlayers, timeScale: _screenshotPath is null || _shotWhenOut ? 20 : 1, seed: seed);
            return;
        }

        if (args.FirstOrDefault(a => a.StartsWith("--setup-shot=")) is { } setupShot)
        {
            var show = args.FirstOrDefault(a => a.StartsWith("--show="))?["--show=".Length..];
            switch (show)
            {
                case "rules":
                    Swap(new RulesScreen());
                    break;
                case "settings":
                    Swap(new SettingsScreen());
                    break;
                case "welcome":
                    ShowWelcome();
                    break;
                default:
                    ShowSetup();
                    if (show == "custom")
                    {
                        CallDeferred(MethodName.ShowCustomForShot);
                    }

                    break;
            }

            var timer = GetTree().CreateTimer(1.5);
            timer.Timeout += () =>
            {
                GetViewport().GetTexture().GetImage().SavePng(setupShot["--setup-shot=".Length..]);
                GD.Print("Screenshot saved.");
                GetTree().Quit();
            };
            return;
        }

        if (args.FirstOrDefault(a => a.StartsWith("--fx-sheet=")) is { } fxShot)
        {
            // Effects review: a card flying to a pile, an announcement and the round-end flourish, caught mid-way.
            var pile = new CardArt { Card = WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.Jack, WildJacks.Core.Cards.Suit.Hearts), Position = new Vector2(660, 360), Size = new Vector2(124, 172) };
            var seat = new Rect2(140, 80, 220, 120);
            var fx = new TableFx();
            AddChild(pile);
            AddChild(fx);
            fx.Fly(WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.Seven, WildJacks.Core.Cards.Suit.Spades), () => seat, () => pile.GetGlobalRect(), 0.1f);
            fx.Banner("Last card!", () => seat, Ui.Highlight, 26, 0.1f, 5);
            fx.Banner("LOCK!", () => pile.GetGlobalRect(), Art.Brass, 84, 0.1f, 5);
            fx.Shake(pile, 0.1f);
            var timer = GetTree().CreateTimer(0.4);
            timer.Timeout += () =>
            {
                GetViewport().GetTexture().GetImage().SavePng(fxShot["--fx-sheet=".Length..]);
                GD.Print("Screenshot saved.");
                GetTree().Quit();
            };
            return;
        }

        if (args.FirstOrDefault(a => a.StartsWith("--card-sheet=")) is { } sheet)
        {
            AddChild(CardSheet());
            var timer = GetTree().CreateTimer(1.0);
            timer.Timeout += () =>
            {
                GetViewport().GetTexture().GetImage().SavePng(sheet["--card-sheet=".Length..]);
                GD.Print("Screenshot saved.");
                GetTree().Quit();
            };
            return;
        }

        if (args.Contains("--card-colors-check"))
        {
            AddChild(new CardColorsCheck()); // headless: draws the deck in every card color mode, then quits
            return;
        }

        if (args.Contains("--layout-check"))
        {
            AddChild(new LayoutCheck()); // headless: measures the menus off screen, then quits
            return;
        }

        if (args.Contains("--pad-check"))
        {
            StartGame(GameOptions.Quick, 3, timeScale: 0.01, seed: 7); // nearly frozen, so the hand doesn't change mid-check
            AddChild(new PadCheck(_smokeTable!));
            return;
        }

        if (args.Contains("--drag-check"))
        {
            StartGame(GameOptions.Quick, 3, timeScale: 0.01, seed: 7); // nearly frozen, so the hand doesn't change mid-check
            AddChild(new DragCheck(_smokeTable!));
            return;
        }

        Device.OrientationChanged += OnOrientationChanged;
        Updates.UseFetcher(Updates.GitHub); // a normal launch only: the smoke test and the checks above never reach the network
        // A normal launch only, too: only the saved setting turns the readout on, never a flag, smoke run or check.
        PlayerSettings.ShowFrameRateChanged += SyncFrameRateReadout;
        SyncFrameRateReadout();
        ShowWelcome(); // at every launch (LaunchOrder)
    }

    public override void _ExitTree()
    {
        Device.OrientationChanged -= OnOrientationChanged;
        PlayerSettings.ShowFrameRateChanged -= SyncFrameRateReadout;
    }

    private FrameRateReadout? _frameRate;

    /// <summary>Adds the frame rate readout while Settings > "Show frame rate" is on, and frees it when it goes off.</summary>
    private void SyncFrameRateReadout() => _frameRate = FrameRateReadout.Sync(this, _frameRate, PlayerSettings.ShowFrameRate);

    /// <summary>Builds the menu screen on show again, for the other orientation; null while a table (or a notice) shows.</summary>
    private Action? _rebuildMenu;

    /// <summary>Phones: menus are built for one orientation, so a turn builds the one on show again (ADR 0062).</summary>
    private void OnOrientationChanged()
    {
        if (_rebuildMenu is { } rebuild)
        {
            Callable.From(rebuild).CallDeferred(); // not in the middle of the window's resize
        }
    }

    public override void _Process(double delta)
    {
        if (!_smoke || _screen is not TableScreen screen)
        {
            return;
        }

        _smokeSeconds += delta;
        if (_shotWhenOut && _smokeTable!.HumanEliminated)
        {
            _outSeconds += delta;
            if (_outSeconds > 1)
            {
                GetViewport().GetTexture().GetImage().SavePng(_screenshotPath);
                GD.Print($"Screenshot saved to {_screenshotPath}");
                GetTree().Quit();
                return;
            }
        }

        if (!_shotSelected && _screenshotPath is not null && !_shotWhenOut && _smokeSeconds > _shotTimes.Peek() - 0.3
            && DevArgs().FirstOrDefault(a => a.StartsWith("--select=")) is { } select)
        {
            _shotSelected = true;
            screen.SelectForShot(select["--select=".Length..].Split(',').Select(int.Parse));
        }

        if (_screenshotPath is not null && !_shotWhenOut && _smokeSeconds > _shotTimes.Peek())
        {
            if (DevArgs().Contains("--show=more"))
            {
                screen.OpenDrawer();
            }

            // Saves what the window shows (needs a real window, not --headless); quits after the last time in --shot-at.
            _shotTimes.Dequeue();
            var path = _shotTimes.Count == 0 && _shotNumber == 0 ? _screenshotPath : _screenshotPath.Replace(".png", $"-{++_shotNumber}.png");
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"Screenshot saved to {path}");
            if (DevArgs().Contains("--turn"))
            {
                var size = DisplayServer.WindowGetSize(); // turn the "phone" between shots, to check the layout rebuild
                DisplayServer.WindowSetSize(new Vector2I(size.Y, size.X));
            }

            if (_shotTimes.Count == 0)
            {
                GetTree().Quit();
            }

            return;
        }

        if (_screenshotPath is not null && !_shotWhenOut && _smokeSeconds < 3)
        {
            return; // leave the human's first turn on screen
        }

        DriveSmoke(screen);
    }

    /// <summary>Every kind of card design, at hand size and at pile size.</summary>
    private static Control CardSheet()
    {
        var cards = new WildJacks.Core.Cards.Card?[]
        {
            WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.Jack, WildJacks.Core.Cards.Suit.Hearts),
            WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.Jack, WildJacks.Core.Cards.Suit.Spades),
            WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.Queen, WildJacks.Core.Cards.Suit.Diamonds),
            WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.King, WildJacks.Core.Cards.Suit.Clubs),
            WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.Ace, WildJacks.Core.Cards.Suit.Spades),
            WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.Ten, WildJacks.Core.Cards.Suit.Hearts),
            WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.Seven, WildJacks.Core.Cards.Suit.Clubs),
            WildJacks.Core.Cards.Card.JokerCard(WildJacks.Core.Cards.JokerKind.Adult),
            WildJacks.Core.Cards.Card.JokerCard(WildJacks.Core.Cards.JokerKind.Baby),
            null,
        };
        var column = new VBoxContainer();
        column.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        column.AddThemeConstantOverride("separation", 30);
        foreach (var size in new[] { new Vector2(73, 101), new Vector2(124, 172) })
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 14);
            foreach (var card in cards)
            {
                row.AddChild(new CardArt { Card = card, CustomMinimumSize = size, Selected = card is { Rank: WildJacks.Core.Cards.Rank.Ace }, Badge = card is { Rank: WildJacks.Core.Cards.Rank.Ace } ? "1" : null });
            }

            column.AddChild(row);
        }

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 24);
        margin.AddThemeConstantOverride("margin_top", 40);
        margin.AddChild(column);
        return margin;
    }

    private void ShowCustomForShot() => (_screen as SetupScreen)?.ShowCustom();

    private void ShowSetup()
    {
        Device.AllowPortrait(true); // menus follow the orientation setting (ADR 0062)
        var setup = new SetupScreen();
        setup.StartRequested += (options, players, assisted) => StartGame(options, players, timeScale: 1, seed: null, assisted);
        setup.RulesRequested += ShowRules;
        setup.SettingsRequested += ShowSettings;
        setup.PracticeRequested += () => StartPractice(timeScale: 1);
        Swap(setup);
        _rebuildMenu = ShowSetup;
    }

    /// <summary>The welcome screen, shown at every launch; Start leads on as <see cref="LaunchOrder"/> says.</summary>
    private void ShowWelcome()
    {
        Device.AllowPortrait(true); // like the menus (ADR 0062)
        var welcome = new WelcomeScreen { Animate = PlayerSettings.Animation != AnimationSpeed.Off };
        welcome.Finished += () =>
        {
            if (LaunchOrder.Next(LaunchScreen.Welcome, PlayerSettings.FirstRunDone) == LaunchScreen.FirstLaunch)
            {
                ShowFirstRun(); // once, on a fresh install (ADR 0062)
            }
            else
            {
                ShowSetup();
            }
        };
        Swap(welcome);
        _rebuildMenu = ShowWelcome;
    }

    private void ShowRules()
    {
        var rules = new RulesScreen();
        rules.BackRequested += ShowSetup;
        Swap(rules);
        _rebuildMenu = ShowRules;
    }

    /// <summary>The first-launch screen (ADR 0062): text size, with a live preview, and the orientation on phones.</summary>
    private void ShowFirstRun()
    {
        Device.AllowPortrait(true);
        var first = new FirstRunScreen();
        first.TextScaleChanged += () =>
        {
            Ui.TextScale = PlayerSettings.TextScale;
            Theme = Ui.CreateTheme();
            ShowFirstRun(); // rebuild, so the screen shows the new size at once
        };
        first.Finished += () =>
        {
            PlayerSettings.FirstRunDone = true;
            ShowSetup();
        };
        Swap(first);
        _rebuildMenu = ShowFirstRun;
    }

    private void ShowSettings()
    {
        var settings = new SettingsScreen();
        settings.BackRequested += ShowSetup;
        settings.TextScaleChanged += () =>
        {
            Ui.TextScale = PlayerSettings.TextScale;
            Theme = Ui.CreateTheme();
            ShowSettings(); // rebuild, so the screen shows the new size at once
        };
        Swap(settings);
        _rebuildMenu = ShowSettings;
    }

    private LocalTable? _smokeTable;

    /// <summary>
    /// The text size changed in the in-match menu: control sizes are fixed when they're built, so the theme and the table
    /// are built again for the same game, which stays paused with the menu on its Settings page.
    /// </summary>
    private void RebuildTable(TableScreen old)
    {
        if (_screen != old)
        {
            return;
        }

        Ui.TextScale = PlayerSettings.TextScale;
        Theme = Ui.CreateTheme();
        Swap(old.Rebuild());
    }

    private void StartGame(GameOptions options, int players, double timeScale, int? seed, bool assisted = false)
    {
        if (!_smoke && Device.Phone && players > Device.MaxPortraitPlayers && PlayerSettings.TableOrientation != TableOrientation.Landscape)
        {
            // The table turns the screen to landscape: say so first, in the menus' orientation (ADR 0062).
            Swap(new LandscapeNotice(() => OpenTable(options, players, timeScale, seed, assisted)));
            return;
        }

        OpenTable(options, players, timeScale, seed, assisted);
    }

    private void OpenTable(GameOptions options, int players, double timeScale, int? seed, bool assisted)
    {
        var rng = seed is { } s ? new System.Random(s) : new System.Random();
        var table = new LocalTable(options, players, humanSeat: 0, rng);
        Device.AllowPortrait(players <= Device.MaxPortraitPlayers);
        var screen = new TableScreen(table) { TimeScale = timeScale, Assisted = assisted };
        screen.BackToMenu += ShowSetup;
        screen.TextScaleChanged += RebuildTable;
        if (DevArgs().Contains("--tips"))
        {
            screen.SeenTips = new HashSet<Tip>(); // preview every tip without saving
        }
        else if (!_smoke)
        {
            screen.TipShown += PlayerSettings.SawTip; // also when tips are turned on mid-game, from the in-match menu
            screen.SeenTips = PlayerSettings.Tips ? PlayerSettings.SeenTips.ToHashSet() : null;
        }

        _smokeTable = table;
        Swap(screen);
    }

    /// <summary>The guided practice round (ADR 0046).</summary>
    private void StartPractice(double timeScale)
    {
        var options = GameOptions.Standard with { TurnReactionDelay = System.TimeSpan.FromSeconds(PlayerSettings.PauseSeconds) };
        var table = LocalTable.ForLesson(options, new System.Random());
        Device.AllowPortrait(Lesson.Players <= Device.MaxPortraitPlayers);
        var screen = new TableScreen(table) { TimeScale = timeScale };
        screen.BackToMenu += ShowSetup;
        screen.TextScaleChanged += RebuildTable;
        screen.PracticeAgain += () => CallDeferred(MethodName.StartPractice, 1.0); // not while its button is still handling the press
        if (!_smoke)
        {
            screen.PracticeFinished += () => PlayerSettings.PracticeDone = true;
        }

        _smokeTable = table;
        Swap(screen);
    }

    private double _nextLessonStep;

    /// <summary>Smoke test of the practice round (<c>--smoke --lesson</c>): does what each step asks. Slower for screenshots.</summary>
    private void DriveLesson(LocalTable table)
    {
        if (table.Stage != TableStage.Playing)
        {
            if (_screenshotPath is null)
            {
                GD.Print($"Smoke test passed: the practice round ended after {_smokeSeconds:0.0}s.");
                GetTree().Quit();
            }

            return;
        }

        if (_smokeSeconds > 300)
        {
            GD.PrintErr("Smoke test failed: the practice round didn't finish in time.");
            GetTree().Quit(1);
            return;
        }

        if (table.Lesson!.Current is not { } step || _smokeSeconds < _nextLessonStep)
        {
            return;
        }

        if (step.Expected is null)
        {
            table.ContinueLesson();
        }
        else if (!table.Apply(step.Expected).Succeeded)
        {
            return; // the pause after the last play: try again
        }

        _nextLessonStep = _smokeSeconds + (_screenshotPath is null ? 0 : 2);
    }

    private void Swap(Control next)
    {
        if (_screen is not null)
        {
            RemoveChild(_screen);
            _screen.QueueFree();
        }

        _screen = next;
        _backdrop.Visible = next is not TableScreen;
        _rebuildMenu = null; // the Show* method that built a menu sets it again
        AddChild(next);
        if (Controller.Active)
        {
            CallDeferred(MethodName.FocusScreen);
        }
    }

    public override void _Input(InputEvent e) => Controller.Observe(e);

    /// <summary>The focus ring shows only for controllers and the keyboard (ADR 0043); give the screen a starting point.</summary>
    private void OnInputModeChanged()
    {
        Theme = Ui.CreateTheme();
        if (Controller.Active && GetViewport().GuiGetFocusOwner() is null)
        {
            FocusScreen();
        }
    }

    private void FocusScreen()
    {
        if (_screen is TableScreen table)
        {
            table.FocusDefault();
        }
        else if (_screen is FirstRunScreen first)
        {
            first.FocusDefault();
        }
        else if (_screen is not null)
        {
            Controller.FocusFirst(_screen);
        }
    }

    /// <summary>Prints each 7/8/9 mix played (RULES.md "Stacking power cards"), so a smoke seed can be shown to play one.</summary>
    private void ReportSevenEightNineMixes(LocalTable table)
    {
        if (table.Round is not { } round)
        {
            return;
        }

        if (round != _mixRound)
        {
            (_mixRound, _mixLogSeen) = (round, 0);
        }

        for (; _mixLogSeen < round.Log.Count; _mixLogSeen++)
        {
            if (round.Log[_mixLogSeen] is CardsPlayed { IsAnswer: false } play && Round.IsSevenEightNineMix(play.Cards))
            {
                GD.Print($"Smoke: {table.NameOf(play.Player)} played a 7/8/9 mix: {string.Join(" ", play.Cards)}");
            }
        }
    }

    /// <summary>Plays the human seat with a bot, using the same table calls as the buttons, until the game ends.</summary>
    private void DriveSmoke(TableScreen screen)
    {
        var table = _smokeTable!;
        ReportSevenEightNineMixes(table);
        if (table.Lesson is not null)
        {
            DriveLesson(table);
            return;
        }

        switch (table.Stage)
        {
            case TableStage.ChoosingDealSize:
                table.ChooseDealSize(DealSizes.Default);
                return;
            case TableStage.RoundOver when table.HumanEliminated:
                return; // while watching, rounds start by themselves
            case TableStage.RoundOver:
                GD.Print($"Round over: {table.LastSummary!.Result.Reason}, life {string.Join("/", table.Game.LifePoints)}");
                table.NextRound();
                return;
            case TableStage.GameOver:
                GD.Print($"Smoke test passed: {table.NameOf(table.Game.Winner!.Value)} won after {_smokeSeconds:0.0}s.");
                GetTree().Quit();
                return;
        }

        if (_smokeSeconds > 300)
        {
            GD.PrintErr("Smoke test failed: the game didn't finish in time.");
            GetTree().Quit(1);
            return;
        }

        var round = table.Round!;
        if (!table.HumanInRound)
        {
            if (!_reportedOut)
            {
                _reportedOut = true;
                GD.Print("Smoke: the human seat is out; watching the bots finish.");
            }

            return; // eliminated: watch the bots finish
        }

        if (_smokeDriver!.React(round, table.HumanSeat) is { } reaction)
        {
            table.Apply(reaction);
        }

        if (table.View() is { IsMyTurn: true } view && view.WaitRemaining == System.TimeSpan.Zero)
        {
            // For the elimination screenshot, the human seat never plays, so it's knocked out quickly.
            PlayerAction move = _shotWhenOut
                ? view.Phase == TurnPhase.AwaitingAnswer ? new AcceptAttack(table.HumanSeat)
                : view.HasDrawnThisTurn || view.DrawPileCount == 0 ? new EndTurn(table.HumanSeat) : new DrawCard(table.HumanSeat)
                : _smokeDriver.ChooseAction(round, table.HumanSeat);
            var result = table.Apply(move);
            if (!result.Succeeded)
            {
                GD.PrintErr($"Smoke test: the bot's move was rejected: {result.Error}");
            }
        }
    }
}
