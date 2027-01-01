using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;
using WildJacks.Core.Updates;

namespace WildJacks.Game;

/// <summary>
/// Headless self-check for the phone menus (<c>-- --phone --layout-check</c>): builds each menu screen off screen, in
/// a viewport the size of the phone canvas, in landscape and portrait and at every text size, and measures what a
/// player would see: the text size as drawn (font size times any scaling, in logical pixels of the phone canvas), the
/// share of the screen width the content uses, and whether the page is cut off with no way to scroll to the rest.
/// Then checks the first-launch rule, and the welcome screen (<see cref="WelcomeScreen"/>): the mascot's share of the
/// height each way up and at every text size, nothing off screen, and every way to go on. Prints one line per
/// measurement and "Layout check passed" or "Layout check failed: ...". Doesn't read or change any saved setting.
/// </summary>
public partial class LayoutCheck : Node
{
    /// <summary>Landscape pages must use at least this share of the screen width.</summary>
    private const float MinLandscapeWidthShare = 0.85f;

    private readonly List<string> _failures = new();

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        try
        {
            await Run();
        }
        catch (Exception e)
        {
            _failures.Add($"the check threw {e.GetType().Name}: {e.Message}");
        }

        Ui.TextScale = 100;
        Device.PreviewPortrait(false);
        Updates.UseFetcher(null);
        if (_failures.Count == 0)
        {
            GD.Print("Layout check passed.");
            GetTree().Quit();
        }
        else
        {
            foreach (var failure in _failures)
            {
                GD.PrintErr($"Layout check failed: {failure}");
            }
            GetTree().Quit(1);
        }
    }

    private async Task Run()
    {
        if (!Device.Phone)
        {
            _failures.Add("run with --phone: the check measures the phone layout");
            return;
        }

        // Settings is measured with a newer version on offer (a fake answer, no network): its widest Updates section.
        Updates.UseFetcher((_, done) => done(FakeNewer));
        var screens = new (string Name, Func<Control> Build)[]
        {
            ("first launch", () => new FirstRunScreen()),
            ("setup", () => new SetupScreen()),
            ("settings", () => new SettingsScreen()),
            ("settings in game", () => new SettingsScreen { InGame = true }),
            ("rules", () => new RulesScreen()),
        };

        foreach (var portrait in new[] { false, true })
        {
            Device.PreviewPortrait(portrait);
            var canvas = portrait ? Device.PhonePortraitCanvas : Device.PhoneCanvas;
            foreach (var (name, build) in screens)
            {
                var sizes = new Dictionary<int, float>();
                foreach (var percent in PlayerSettings.TextScales)
                {
                    var m = await Measure(build, canvas, percent);
                    sizes[percent] = m.Text;
                    var where = $"{name}, {(portrait ? "portrait" : "landscape")}, text {percent}%";
                    GD.Print($"Layout: {where}: text {m.Text:0.0} px (smallest {m.Smallest:0.0} px), content width {m.WidthShare:P0}, "
                        + $"height {m.Height:0} of {canvas.Y} px, {(m.Scrolls ? "scrolls" : "no scroll")}, scale {m.Scale:0.00}, mascot {(m.Mascot ? "shown" : "hidden")}");
                    if (!portrait && m.WidthShare < MinLandscapeWidthShare)
                    {
                        _failures.Add($"{where}: the content uses {m.WidthShare:P0} of the width (at least {MinLandscapeWidthShare:P0} wanted)");
                    }

                    if (m.Right > canvas.X + 1)
                    {
                        _failures.Add($"{where}: the content runs {m.Right - canvas.X:0} px off the right edge");
                    }

                    if (m.Height > canvas.Y + 1 && !m.Scrolls)
                    {
                        _failures.Add($"{where}: the page is {m.Height:0} px tall and can't scroll");
                    }

                    if (m.Paged && m.Scale < Device.PhoneMenuScale - 0.01f)
                    {
                        _failures.Add($"{where}: the page is drawn at {m.Scale:0.00}, smaller than the phone menu scale {Device.PhoneMenuScale:0.00}");
                    }
                }

                if (!(sizes[130] > sizes[115] && sizes[115] > sizes[100]))
                {
                    _failures.Add($"{name}, {(portrait ? "portrait" : "landscape")}: the text doesn't grow with the text size ({sizes[100]:0.0} / {sizes[115]:0.0} / {sizes[130]:0.0} px)");
                }
            }
        }

        CheckFirstRunRule();
        await CheckWelcome();
        await CheckUpdateLines();
        await CheckFrameRateReadout();
        await CheckRimTables();
        await CheckRotation();
    }

    private async Task CheckRotation()
    {
        var (viewport, screen, table) = BuildTable(Device.PhoneCanvas, 4, 130);
        await Frames(10);
        var scenery = Find<TableScenery>(screen).Single();
        var plaques = screen.LayoutParts.Seats.GetChildren().ToArray();
        var hand = Find<HandCard>(screen).ToArray();
        var profile = OS.GetCmdlineUserArgs().Contains("--rotation-profile");
        for (var i = 0; i < (profile ? 12 : 2); i++)
        {
            var portrait = i % 2 == 0;
            var previousBake = scenery.BakeRevision;
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            viewport.Size = portrait ? Device.PhonePortraitCanvas : Device.PhoneCanvas;
            Device.PreviewPortrait(portrait);
            var sync = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            await Frames(1);
            var first = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            await Frames(1);
            var second = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds - first;
            if (profile) GD.Print($"Rotation {i} ({(portrait ? "portrait" : "landscape")}): sync {sync:F3} ms, first {first:F3} ms, second {second:F3} ms");
            await Frames(6);
            var where = portrait ? "portrait after rotation" : "landscape after rotation";
            if (scenery.BakeRevision != previousBake + 1 || scenery.DrawnRevision != scenery.BakeRevision
                || scenery.Geometry.Upright != portrait || scenery.Geometry.Size != (Vector2)viewport.Size)
            {
                _failures.Add($"{where}: expected one scenery bake with the new size and orientation (saw {scenery.BakeRevision - previousBake})");
            }
            if (!plaques.SequenceEqual(screen.LayoutParts.Seats.GetChildren()) || !hand.SequenceEqual(Find<HandCard>(screen)))
            {
                _failures.Add($"{where}: rotation replaced live seat plaques or hand cards");
            }
            CheckTabletop(where, screen, screen.LayoutParts.Pile, screen.LayoutParts.Hand);
        }
        var revision = scenery.BakeRevision;
        var view = table.View()!;
        screen.RefreshSeats(view with { Seats = view.Seats.Select(s => s with { IsInspecting = !s.IsViewer }).ToArray() });
        await Frames(5);
        if (scenery.BakeRevision != revision) _failures.Add("live plaque text invalidated the scenery cache");
        viewport.QueueFree();
        await Frames(1);
    }

    private async Task CheckRimTables()
    {
        var layouts = new (string Name, bool Phone, bool Portrait, Vector2I Canvas, int Players)[]
        {
            ("desktop", false, false, new Vector2I(1440, 900), GameOptions.MaxPlayers),
            ("phone landscape", true, false, Device.PhoneCanvas, GameOptions.MaxPlayers),
            ("phone landscape 20:9", true, false, new Vector2I(1333, 600), GameOptions.MaxPlayers),
            ("phone portrait", true, true, Device.PhonePortraitCanvas, Device.MaxPortraitPlayers),
        };
        foreach (var (name, phone, portrait, canvas, maxPlayers) in layouts)
        {
            Device.PreviewPhone(phone);
            Device.PreviewPortrait(portrait);
            for (var players = 2; players <= maxPlayers; players++)
            {
                foreach (var percent in PlayerSettings.TextScales)
                {
                    var where = $"{name}, {players} players, text {percent}%";
                    var (viewport, screen, table) = BuildTable(canvas, players, percent);
                    await Frames(6);
                    screen.SetProcess(false);
                    var view = table.View()!;
                    var large = table.Options.OverflowHandSize;
                    // Stress the visuals with the widest Standard fan without changing the table's game state.
                    screen.RefreshSeats(view with
                    {
                        Seats = view.Seats.Select(s => s with
                        {
                            Display = HandDisplay.Standard, HasStack = false, SpreadCards = large - 1, IsInspecting = !s.IsViewer,
                        }).ToArray(),
                    });
                    screen.RefreshHand(view with { MyHand = Deck.CreateStandard().Take(24).Select(c => new HandSlot(c, true)).ToArray() });
                    await Frames(5);
                    CheckRimGeometry(where, canvas, screen, players, large - 1);

                    if (players == maxPlayers && percent == PlayerSettings.TextScales.Max())
                    {
                        var hand = (ScrollContainer)screen.LayoutParts.Hand;
                        hand.ScrollHorizontal = (int)hand.GetHScrollBar().MaxValue;
                        await Frames(2);
                        if (hand.ScrollHorizontal <= 0 || !hand.GetGlobalRect().Encloses(Find<HandCard>(hand).Last().GetGlobalRect()))
                        {
                            _failures.Add($"{where}: scrolling cannot reveal the far end of the long hand");
                        }

                        screen.LayoutSuitRow.Show();
                        await Frames(3);
                        CheckRimGeometry($"{where}, suit selection", canvas, screen, players, large - 1);
                        CheckPublicDisplays(where, screen, view, large);
                    }

                    viewport.QueueFree();
                    await Frames(1);
                }
            }
        }
        Device.PreviewPhone(true);
        Device.PreviewPortrait(false);
    }

    private void CheckRimGeometry(string where, Vector2I canvas, TableScreen screen, int players, int backs)
    {
        var (pile, hand, seats) = screen.LayoutParts;
        var draw = Find<Button>(screen).Single(b => b.AccessibilityName.StartsWith("Draw pile", StringComparison.Ordinal));
        var pileBox = pile.GetGlobalRect().Merge(draw.GetGlobalRect());
        var board = new Rect2(Vector2.Zero, canvas);
        var plaques = seats.GetChildren().OfType<Control>().ToArray();
        var rectangles = plaques.Select(s => s.GetGlobalRect()).ToArray();
        var surface = Find<TableSurface>(screen).Single();
        var (center, radii) = surface.TopEllipse;
        var toSurface = surface.GetGlobalTransform().AffineInverse();
        var cards = Find<HandCard>(screen).ToArray();
        var handBox = hand.GetGlobalRect();
        var strip = cards.Zip(cards.Skip(1), (a, b) => b.GlobalPosition.X - a.GlobalPosition.X).Min();
        var controls = Find<BaseButton>(screen).Where(b => b.IsVisibleInTree() && b is not HandCard).ToArray();
        GD.Print($"Layout: rim, {where}: plaques {string.Join(", ", rectangles.Select(r => $"{r.Size.X:0}x{r.Size.Y:0}"))}; draw/discard each {pile.Size.X:0}x{pile.Size.Y:0}; "
            + $"hand viewport {hand.Size.X:0}x{hand.Size.Y:0}, card art {Ui.ArtOf(cards[0])!.Size.X:0}x{Ui.ArtOf(cards[0])!.Size.Y:0}, strip {strip:0} px");

        if (rectangles.Length != players - 1 || !board.Encloses(pileBox) || !board.Encloses(handBox) || pileBox.Intersects(handBox))
        {
            _failures.Add($"{where}: wrong seat count or the piles/hand are off screen or overlap: {pileBox}, {handBox}");
        }

        for (var i = 0; i < rectangles.Length; i++)
        {
            var rect = rectangles[i];
            var point = (toSurface * rect.GetCenter() - center) / radii;
            if (!board.Encloses(rect) || rect.Intersects(pileBox) || rect.Intersects(handBox)
                || rectangles.Take(i).Any(other => other.Intersects(rect))
                || (i > 0 && rect.GetCenter().X <= rectangles[i - 1].GetCenter().X)
                || point.Y >= 0 || point.Length() is < 0.90f or > 1.10f
                || Find<CardArt>(plaques[i]).Count() != backs || Find<Control>(plaques[i]).Any(c => c.FocusMode != Control.FocusModeEnum.None))
            {
                _failures.Add($"{where}: opponent plaque {i + 1} {rect}, rim distance {point.Length():0.000}, clipped/overlapping/out of order, wrong fan, or focusable");
            }
        }

        foreach (var button in controls)
        {
            var rect = button.GetGlobalRect();
            if (rectangles.Any(seat => seat.Intersects(rect)) || (button != draw && pileBox.Intersects(rect)) || handBox.Intersects(rect)
                || (Device.Phone && (rect.Size.X < 58 || rect.Size.Y < 58 || !board.Encloses(rect))))
            {
                _failures.Add($"{where}: '{(button is Button b && b.Text.Length > 0 ? b.Text : button.AccessibilityName)}' ({rect}) overlaps seats/piles/hand, is off screen or is smaller than 58 px");
            }
        }

        if (!hand.ClipContents || Ui.ArtOf(cards[0])!.Size.Y <= cards[0].Size.Y
            || (Device.Phone && (strip < 58 || cards[0].Size.Y < 58 || pile.Size.X < 58 || pile.Size.Y < 58))
            || cards.Zip(cards.Skip(1), (a, b) => a.GetNodeOrNull(a.FocusNeighborRight) == b && b.GetNodeOrNull(b.FocusNeighborLeft) == a).Any(valid => !valid))
        {
            _failures.Add($"{where}: hand crop, exposed touch strips, or adjacent hand focus links failed");
        }
        CheckTabletop(where, screen, pile, hand);
    }

    private void CheckPublicDisplays(string where, TableScreen screen, TableView view, int overflow)
    {
        foreach (var (display, spread, stack, visible) in new[]
        {
            (HandDisplay.Stacked, 0, true, 3), // one back with two layers of fixed thickness
            (HandDisplay.Split, 5, true, 8),
            (HandDisplay.Overflow, overflow + 2, false, overflow),
        })
        {
            screen.RefreshSeats(view with { Seats = view.Seats.Select(s => s with { Display = display, SpreadCards = spread, HasStack = stack }).ToArray() });
            if (screen.LayoutParts.Seats.GetChildren().Any(seat => Find<CardArt>(seat).Count() != visible))
            {
                _failures.Add($"{where}: {display} fan does not preserve the public display");
            }
        }
    }

    /// <summary>
    /// The frame rate readout (graphics plan step 0a): the saved setting reads as off unless a saved true; the check
    /// itself never shows it; Settings offers it at home and in game; it comes and goes with the setting; and, when on,
    /// it sits on screen clear of the hand, the pile and every button on the desktop table, the phone table in landscape
    /// and in portrait, at every text size. Also prints which other corners would be clear, for later layout changes.
    /// </summary>
    private async Task CheckFrameRateReadout()
    {
        var wrongType = new ConfigFile();
        wrongType.SetValue("player", "show_frame_rate", "true");
        var number = new ConfigFile();
        number.SetValue("player", "show_frame_rate", 1);
        var off = new ConfigFile();
        off.SetValue("player", "show_frame_rate", false);
        var on = new ConfigFile();
        on.SetValue("player", "show_frame_rate", true);
        var older = new ConfigFile();
        older.SetValue("player", "text_scale", 115);
        foreach (var (name, config, shown) in new (string, ConfigFile?, bool)[]
        {
            ("no settings file", null, false), ("settings without the key", older, false), ("saved as text", wrongType, false),
            ("saved as a number", number, false), ("saved off", off, false), ("saved on", on, true),
        })
        {
            var actual = PlayerSettings.ShowFrameRateIn(config);
            GD.Print($"Layout: frame rate setting, {name}: {(actual ? "on" : "off")}");
            if (actual != shown)
            {
                _failures.Add($"frame rate setting, {name}: reads {(actual ? "on" : "off")}, expected {(shown ? "on" : "off")}");
            }
        }

        var strays = Find<FrameRateReadout>(GetTree().Root).Count();
        GD.Print($"Layout: frame rate readout during the check: {(strays == 0 ? "absent" : $"{strays} present")}");
        if (strays > 0)
        {
            _failures.Add("a frame rate readout is showing during a check (only the saved setting may turn it on, on a normal launch)");
        }

        Device.PreviewPortrait(false);
        foreach (var inGame in new[] { false, true })
        {
            var (viewport, _) = await BuildSettings(inGame);
            var box = Find<CheckBox>(viewport).FirstOrDefault(c => c.Text == "Show frame rate");
            GD.Print($"Layout: settings{(inGame ? " in game" : "")}: \"Show frame rate\" {(box is null ? "MISSING" : box.IsVisibleInTree() ? "shown" : "hidden")}");
            if (box is null || !box.IsVisibleInTree())
            {
                _failures.Add($"settings{(inGame ? " in game" : "")}: no \"Show frame rate\" checkbox");
            }

            viewport.QueueFree();
            await Frames(1);
        }

        // On and off again: the readout is added once, then freed, and nothing of it is left behind.
        var holder = new Node();
        AddChild(holder);
        var shownReadout = FrameRateReadout.Sync(holder, null, true);
        var again = FrameRateReadout.Sync(holder, shownReadout, true);
        var gone = FrameRateReadout.Sync(holder, again, false);
        await Frames(1);
        var left = holder.GetChildCount();
        GD.Print($"Layout: frame rate readout toggled on, on, off: {(shownReadout is not null && again == shownReadout ? "one readout" : "NOT one readout")}, {left} left after off");
        if (shownReadout is null || again != shownReadout || gone is not null || left != 0 || IsInstanceValid(shownReadout))
        {
            _failures.Add("frame rate readout: turning it on twice and off doesn't leave exactly one readout and then none");
        }

        holder.QueueFree();

        var layouts = new (string Name, bool Phone, bool Portrait, Vector2I Canvas, int Players)[]
        {
            ("desktop table 1440x900", false, false, new Vector2I(1440, 900), 6),
            ("phone table, landscape", true, false, Device.PhoneCanvas, 6),
            ("phone table, portrait", true, true, Device.PhonePortraitCanvas, Device.MaxPortraitPlayers),
        };
        foreach (var (layout, phone, portrait, canvas, players) in layouts)
        {
            Device.PreviewPhone(phone);
            Device.PreviewPortrait(portrait);
            foreach (var percent in PlayerSettings.TextScales)
            {
                await CheckReadoutOnTable($"{layout}, {players} players, text {percent}%", canvas, players, percent);
            }
        }

        Device.PreviewPhone(true);
        Device.PreviewPortrait(false);
    }

    private (SubViewport Viewport, TableScreen Screen, LocalTable Table) BuildTable(Vector2I canvas, int players, int percent)
    {
        Ui.TextScale = percent;
        var viewport = new SubViewport { Size = canvas, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        var host = new Control { Theme = Ui.CreateTheme() };
        AddChild(viewport);
        viewport.AddChild(host);
        host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var table = new LocalTable(GameOptions.Quick, players, humanSeat: 0, new Random(7));
        if (table.Stage == TableStage.ChoosingDealSize)
        {
            table.ChooseDealSize(DealSizes.Default);
        }

        var screen = new TableScreen(table) { TimeScale = 0.01 }; // nearly frozen, so the hand doesn't change mid-check
        host.AddChild(screen);
        return (viewport, screen, table);
    }

    /// <summary>One table layout: tabletop containment and readout clearance against the hand, pile and buttons.</summary>
    private async Task CheckReadoutOnTable(string where, Vector2I canvas, int players, int percent)
    {
        var (viewport, screen, _) = BuildTable(canvas, players, percent);
        var readout = new FrameRateReadout { LayoutOverride = (Device.Phone, Device.Portrait) };
        viewport.AddChild(readout);
        await Frames(10);
        readout.ShowSample(new WildJacks.Core.Diagnostics.FrameSample(120, 999)); // about the widest reading
        await Frames(1);
        readout.Place();

        var (pile, hand, seats) = screen.LayoutParts;
        CheckTabletop(where, screen, pile, hand);
        var keepClear = new List<(string Name, Rect2 Rect)> { ("pile", pile.GetGlobalRect()), ("hand", hand.GetGlobalRect()) };
        keepClear.AddRange(Find<BaseButton>(screen).Where(b => b.IsVisibleInTree()).Select(b => (b is Button { Text.Length: > 0 } t ? t.Text : b.AccessibilityName, b.GetGlobalRect())));
        var handCards = Find<HandCard>(screen).Count(c => c.IsVisibleInTree());
        var screenRect = new Rect2(Vector2.Zero, canvas);

        string Covers(Rect2 pill) => string.Join(", ", keepClear.Where(k => k.Rect.Size.X > 0 && k.Rect.Intersects(pill)).Select(k => k.Name).Distinct());

        var pillRect = readout.Pill.GetGlobalRect();
        var covered = Covers(pillRect);
        var seatsCovered = seats.GetChildren().OfType<Control>().Any(s => s.IsVisibleInTree() && s.GetGlobalRect().Intersects(pillRect));
        var clearCorners = new List<string>();
        foreach (var corner in Enum.GetValues<FrameRateReadout.Corner>())
        {
            readout.CornerOverride = corner;
            readout.Place();
            if (Covers(readout.Pill.GetGlobalRect()) == "")
            {
                clearCorners.Add(corner.ToString());
            }
        }

        readout.CornerOverride = null;
        readout.Place();
        var mouse = readout.Pill.MouseFilter == Control.MouseFilterEnum.Ignore && Find<Control>(readout).All(c => c.MouseFilter == Control.MouseFilterEnum.Ignore);
        var focus = Find<Control>(readout).Prepend(readout.Pill).All(c => c.FocusMode == Control.FocusModeEnum.None);
        var named = Find<Label>(readout).All(l => l.AccessibilityName == FrameRateReadout.AccessibleName && l.AccessibilityLive == AccessibilityServer.AccessibilityLiveMode.Off);
        var font = Find<Label>(readout).Select(l => l.GetThemeFontSize("font_size")).FirstOrDefault();
        GD.Print($"Layout: frame rate readout, {where}: \"{readout.Text}\" at {pillRect.Position.X:0},{pillRect.Position.Y:0} {pillRect.Size.X:0}x{pillRect.Size.Y:0} px "
            + $"({FrameRateReadout.CornerFor(Device.Phone, Device.Portrait)}), font {font} px, layer {readout.Layer}, {handCards} hand cards, "
            + $"covers {(covered == "" ? "nothing" : covered)}{(seatsCovered ? " (overlaps a seat)" : "")}; clear corners: {string.Join(", ", clearCorners)}");
        if (!screenRect.Encloses(pillRect))
        {
            _failures.Add($"frame rate readout, {where}: off screen");
        }

        if (covered != "")
        {
            _failures.Add($"frame rate readout, {where}: covers {covered}");
        }

        if (handCards == 0)
        {
            _failures.Add($"frame rate readout, {where}: no hand cards to measure against");
        }

        if (!mouse || !focus || !named)
        {
            _failures.Add($"frame rate readout, {where}: it must ignore the mouse ({mouse}), stay out of focus ({focus}) and keep one quiet screen reader name ({named})");
        }

        if (font != Ui.FontSize(16) || readout.Layer <= 0)
        {
            _failures.Add($"frame rate readout, {where}: font {font} px (want {Ui.FontSize(16)}), layer {readout.Layer} (want above the screens)");
        }

        viewport.QueueFree();
        await Frames(2);
        Ui.TextScale = 100;
    }

    private void CheckTabletop(string where, TableScreen screen, Control pile, Control hand)
    {
        var surface = Find<TableSurface>(screen).Single();
        var (center, radii) = surface.TopEllipse;
        var toSurface = surface.GetGlobalTransform().AffineInverse();
        var ratio = radii.X / radii.Y;
        // All layouts must match the same projection within 0.01 of each other.
        if (!(Mathf.Abs(ratio - 1.25f) <= 0.005f))
        {
            _failures.Add($"tabletop, {where}: ratio {ratio:0.000}:1 differs from the fixed 1.25:1 tilt");
        }

        void CheckCenter(string name, Control control)
        {
            var point = toSurface * (control.GetGlobalTransform() * (control.Size * 0.5f));
            var normalized = (point - center) / radii;
            var distance = normalized.Length();
            GD.Print($"Layout: tabletop, {where}: ratio {ratio:0.000}:1, {name} centre {distance:0.000} (rim at 1)");
            if (!(distance <= 1f))
            {
                _failures.Add($"tabletop, {where}: {name} centre is outside the ellipse");
            }
        }

        CheckCenter("pile", pile);
        // The upright hand sits below the table by design.
        if (!Device.Portrait)
        {
            CheckCenter("hand row", hand);
        }
    }

    /// <summary>The newer-version result used while measuring Settings.</summary>
    private static readonly UpdateResult.NewerAvailable FakeNewer =
        new("v0.1.0-rc99", UpdateCheck.ReleasePageUrl(new ReleaseVersion(0, 1, 0, 99)));

    /// <summary>
    /// The Updates section of Settings with each update check result, from fake fetchers (no network): the line and
    /// the buttons shown, that a result coming after Settings closed is ignored, and that screens opened while a check
    /// is in flight share its one request.
    /// </summary>
    private async Task CheckUpdateLines()
    {
        var cases = new (string Name, UpdateResult? Result, string Line, string? Button)[]
        {
            ("checking", null, UpdateCheck.CheckingText, null),
            ("up to date", new UpdateResult.UpToDate("v0.1.0-rc15"), "You're up to date (v0.1.0-rc15)", null),
            ("newer", FakeNewer, "v0.1.0-rc99 is available", "Download v0.1.0-rc99"),
            ("failed", new UpdateResult.Failed("layout check"), "Couldn't check for updates",
                Updates.LatestDownloadUrl is null ? null : "Download newest test build"),
        };
        foreach (var (name, result, line, button) in cases)
        {
            Updates.UseFetcher((_, done) =>
            {
                if (result is { } r)
                {
                    done(r);
                }
            });
            var (viewport, screen) = await BuildSettings();
            var labels = Find<Label>(screen).Select(l => l.Text).ToList();
            var buttons = UpdateButtons(screen);
            GD.Print($"Layout: settings updates, {name}: \"{labels.FirstOrDefault(l => l == line) ?? "(line missing)"}\", buttons {string.Join(", ", buttons)}");
            if (!labels.Contains(line))
            {
                _failures.Add($"settings updates, {name}: no \"{line}\" line");
            }

            var expected = button is null ? new[] { "All versions" } : new[] { button, "All versions" };
            if (!buttons.SequenceEqual(expected))
            {
                _failures.Add($"settings updates, {name}: buttons {string.Join(", ", buttons)}; expected {string.Join(", ", expected)}");
            }

            viewport.QueueFree();
            await Frames(1);
        }

        // A late answer, after Settings closed, is ignored; screens opened while one check is in flight share it.
        var pending = new List<Action<UpdateResult>>();
        Updates.UseFetcher((_, done) => pending.Add(done));
        var (first, _) = await BuildSettings();
        first.QueueFree();
        await Frames(1);
        var (second, secondScreen) = await BuildSettings();
        if (pending.Count != 1)
        {
            _failures.Add($"settings updates: {pending.Count} requests for two openings during one check (1 wanted)");
        }

        foreach (var done in pending.ToList())
        {
            done(FakeNewer); // reaches the closed screen (ignored) and the open one
        }

        var shown = Find<Label>(secondScreen).Any(l => l.Text == "v0.1.0-rc99 is available")
            && UpdateButtons(secondScreen).SequenceEqual(new[] { "Download v0.1.0-rc99", "All versions" });
        GD.Print($"Layout: settings updates, late answer: {pending.Count} request(s), open screen {(shown ? "updated" : "NOT updated")}, closed screen ignored");
        if (!shown)
        {
            _failures.Add("settings updates: the open screen didn't show the answer of the check in flight");
        }

        second.QueueFree();
        await Frames(1);
        Updates.UseFetcher(null);
    }

    private static IEnumerable<string> UpdateButtons(SettingsScreen screen) => Find<Button>(screen).Select(b => b.Text)
        .Where(b => b.StartsWith("Download", StringComparison.Ordinal) || b == "All versions");

    private async Task<(SubViewport Viewport, SettingsScreen Screen)> BuildSettings(bool inGame = false)
    {
        Ui.TextScale = 100;
        var viewport = new SubViewport { Size = Device.PhoneCanvas, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        var host = new Control { Theme = Ui.CreateTheme() };
        AddChild(viewport);
        viewport.AddChild(host);
        host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var screen = new SettingsScreen { InGame = inGame };
        host.AddChild(screen);
        await Frames(2);
        return (viewport, screen);
    }

    /// <summary>A welcome screen built off screen for the check, and whether it has finished (asked to go on).</summary>
    private sealed class WelcomeRun
    {
        public required SubViewport Viewport { get; init; }

        public required WelcomeScreen Screen { get; init; }

        public bool Finished { get; set; }
    }

    private async Task<WelcomeRun> BuildWelcome(Vector2I canvas, int percent)
    {
        Ui.TextScale = percent;
        var viewport = new SubViewport { Size = canvas, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        var host = new Control { Theme = Ui.CreateTheme() };
        AddChild(viewport);
        viewport.AddChild(host);
        host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var run = new WelcomeRun { Viewport = viewport, Screen = new WelcomeScreen() };
        run.Screen.Finished += () => run.Finished = true;
        host.AddChild(run.Screen);
        await Frames(8); // the greeting wraps a frame after its width is set
        return run;
    }

    private async Task Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task Close(WelcomeRun run)
    {
        run.Viewport.QueueFree();
        await Frames(1);
    }

    /// <summary>
    /// The welcome screen, each way up, on a desktop-sized canvas too, and at every text size: the mascot is visible and
    /// large, nothing runs off screen or overlaps him, and Start takes focus. Then every way to go on is tried on a
    /// fresh screen: clicking Start, tapping elsewhere, Enter or A with Start focused, Enter or A with nothing focused,
    /// and the controller's Start button.
    /// </summary>
    private async Task CheckWelcome()
    {
        var layouts = new (string Name, bool Portrait, Vector2I Canvas, float MinShare)[]
        {
            ("landscape", false, Device.PhoneCanvas, WelcomeScreen.MinLandscapeMascotShare),
            ("portrait", true, Device.PhonePortraitCanvas, WelcomeScreen.MinPortraitMascotShare),
            ("desktop 1440x900", false, new Vector2I(1440, 900), WelcomeScreen.MinLandscapeMascotShare),
        };
        foreach (var (layout, portrait, canvas, minShare) in layouts)
        {
            Device.PreviewPortrait(portrait);
            foreach (var percent in PlayerSettings.TextScales)
            {
                var where = $"welcome, {layout}, text {percent}%";
                var run = await BuildWelcome(canvas, percent);
                var screen = run.Screen;
                var mascot = screen.Mascot.GetGlobalRect();
                var share = mascot.Size.Y / canvas.Y;
                var start = screen.StartButton;
                start.GrabFocus();
                var focusable = start.FocusMode == Control.FocusModeEnum.All && start.IsVisibleInTree() && !start.Disabled && start.HasFocus();
                GD.Print($"Layout: {where}: mascot {mascot.Size.X:0}x{mascot.Size.Y:0} px, {share:P1} of the height {canvas.Y} px, "
                    + $"greeting {(screen.Greeting.IsVisibleInTree() ? "shown" : "hidden")}, logo scale {screen.Logo.Scale.Y:0.00}, "
                    + $"Start {start.Size.X:0}x{start.Size.Y:0} px {(focusable ? "focusable" : "NOT focusable")}, version \"{screen.Version.Text}\"");
                if (!screen.Mascot.IsVisibleInTree() || share < minShare)
                {
                    _failures.Add($"{where}: the mascot is {share:P1} of the screen height (at least {minShare:P0} wanted)");
                }

                if (!focusable)
                {
                    _failures.Add($"{where}: Start can't take focus");
                }

                var parts = new (string Name, Control Control)[]
                {
                    ("logo", screen.Logo), ("greeting", screen.Greeting), ("mascot", screen.Mascot), ("Start", start), ("version", screen.Version),
                };
                var screenRect = new Rect2(Vector2.Zero, canvas).Grow(1);
                foreach (var (name, control) in parts.Where(p => p.Control.IsVisibleInTree()))
                {
                    var rect = control.GetGlobalRect();
                    if (!screenRect.Encloses(rect))
                    {
                        _failures.Add($"{where}: the {name} is off screen ({rect.Position.X:0},{rect.Position.Y:0} {rect.Size.X:0}x{rect.Size.Y:0})");
                    }

                    if (control != screen.Mascot && rect.Grow(-1).Intersects(mascot))
                    {
                        _failures.Add($"{where}: the {name} overlaps the mascot");
                    }
                }

                await Close(run);
                await CheckWaysOn(where, canvas, percent);
            }
        }

        Device.PreviewPortrait(false);
    }

    /// <summary>Every way to leave the welcome screen works, each tried on a fresh screen.</summary>
    private async Task CheckWaysOn(string where, Vector2I canvas, int percent)
    {
        var ways = new (string Name, Func<WelcomeScreen, InputEvent[]> Events, bool FocusStart)[]
        {
            ("click Start", s => Click(s.StartButton.GetGlobalRect().GetCenter()), false),
            ("tap elsewhere", _ => Click(new Vector2(4, 4)), false),
            ("Enter or A on Start", _ => new InputEvent[] { new InputEventAction { Action = "ui_accept", Pressed = true }, new InputEventAction { Action = "ui_accept", Pressed = false } }, true),
            ("Enter or A, nothing focused", _ => new InputEvent[] { new InputEventAction { Action = "ui_accept", Pressed = true }, new InputEventAction { Action = "ui_accept", Pressed = false } }, false),
            ("controller Start", _ => new InputEvent[] { new InputEventJoypadButton { ButtonIndex = JoyButton.Start, Pressed = true } }, false),
        };
        var failed = new List<string>();
        foreach (var (name, events, focusStart) in ways)
        {
            var run = await BuildWelcome(canvas, percent);
            if (focusStart)
            {
                run.Screen.StartButton.GrabFocus();
            }

            foreach (var e in events(run.Screen))
            {
                run.Viewport.PushInput(e, true);
            }

            await Frames(2); // Finished is raised deferred
            if (!run.Finished)
            {
                failed.Add(name);
            }

            await Close(run);
        }

        GD.Print($"Layout: {where}: ways on {(failed.Count == 0 ? "all work" : "failing: " + string.Join(", ", failed))} (click Start, tap elsewhere, Enter/A on Start, Enter/A unfocused, controller Start)");
        if (failed.Count > 0)
        {
            _failures.Add($"{where}: these don't leave the welcome screen: {string.Join(", ", failed)}");
        }
    }

    private static InputEvent[] Click(Vector2 at) => new InputEvent[]
    {
        new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at },
        new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at },
    };

    private readonly record struct Measurement(float Text, float Smallest, float WidthShare, float Right, float Height, bool Scrolls, float Scale, bool Mascot, bool Paged);

    /// <summary>Builds the screen in an off-screen viewport of the canvas size and measures it once the layout settles.</summary>
    private async Task<Measurement> Measure(Func<Control> build, Vector2I canvas, int percent)
    {
        Ui.TextScale = percent;
        var viewport = new SubViewport { Size = canvas, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        var host = new Control { Theme = Ui.CreateTheme() };
        AddChild(viewport);
        viewport.AddChild(host);
        host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var screen = build();
        host.AddChild(screen);
        for (var i = 0; i < 6; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        var texts = Find<Control>(screen).Where(c => c.IsVisibleInTree() && c is Label or Button or RichTextLabel).ToList();
        var sizes = texts.Select(c => (Control: c, Size: DrawnFontSize(c))).Where(t => t.Size > 0).ToList();

        // The reference text: the label of a settings row (18 px before scaling), the first title elsewhere.
        var reference = sizes.FirstOrDefault(t => t.Control is Label { Text: "Text size" or "Game" });
        if (reference.Control is null)
        {
            reference = sizes.FirstOrDefault(t => t.Control is RichTextLabel);
        }

        if (reference.Control is null)
        {
            reference = sizes.OrderByDescending(t => t.Size).Skip(1).FirstOrDefault();
        }

        // The page's own panel is the biggest one (the mascot's speech bubble is a panel too).
        var panels = Find<PanelContainer>(screen).Where(p => p.IsVisibleInTree()).OrderByDescending(p => p.GetGlobalRect().Area).ToList();
        var mascots = Find<MascotArt>(screen).Where(m => m.IsVisibleInTree()).ToList();
        var parts = panels.Take(1).Cast<Control>().Concat(mascots).Select(c => c.GetGlobalRect()).ToList();
        var bounds = parts.Count == 0 ? new Rect2() : parts.Aggregate((a, b) => a.Merge(b));
        var scrolls = Find<ScrollContainer>(screen).Any(s => s.IsVisibleInTree() && s.GetVScrollBar().MaxValue > s.Size.Y + 1)
            || Find<RichTextLabel>(screen).Any(r => r.IsVisibleInTree() && r.GetContentHeight() > r.Size.Y);
        var content = panels.FirstOrDefault();
        var height = content is null ? 0 : content.Size.Y * content.GetGlobalTransform().Scale.Y;
        var scale = content?.GetGlobalTransform().Scale.Y ?? 1;
        var result = new Measurement(reference.Size, sizes.Count == 0 ? 0 : sizes.Min(t => t.Size), bounds.Size.X / canvas.X, bounds.End.X, height, scrolls, scale, mascots.Count > 0, screen is FitContainer);

        viewport.QueueFree();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        return result;
    }

    /// <summary>The font size as drawn: the control's font size times the scaling of the control and its parents.</summary>
    private static float DrawnFontSize(Control control)
    {
        var size = control is RichTextLabel ? control.GetThemeFontSize("normal_font_size") : control.GetThemeFontSize("font_size");
        return size * control.GetGlobalTransform().Scale.Y;
    }

    /// <summary>First launch (ADR 0062): shown on a fresh install only, never to players who already have settings.</summary>
    private void CheckFirstRunRule()
    {
        var existing = new ConfigFile();
        existing.SetValue("player", "text_scale", 115);
        var notDone = new ConfigFile();
        notDone.SetValue("player", "first_run_done", false);
        var done = new ConfigFile();
        done.SetValue("player", "first_run_done", true);
        var cases = new (string Name, ConfigFile? Config, bool Shown)[]
        {
            ("fresh install (no settings file)", null, true),
            ("existing settings without the flag", existing, false),
            ("first launch not finished", notDone, true),
            ("first launch finished", done, false),
        };
        foreach (var (name, config, shown) in cases)
        {
            var actual = !PlayerSettings.FirstRunDoneIn(config);
            GD.Print($"Layout: first-launch screen, {name}: {(actual ? "shown" : "not shown")}");
            if (actual != shown)
            {
                _failures.Add($"first launch, {name}: {(actual ? "shown" : "not shown")}, expected {(shown ? "shown" : "not shown")}");
            }
        }
    }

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
}
