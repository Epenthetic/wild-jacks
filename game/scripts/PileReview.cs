using System;
using System.Collections.Generic;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// The pile view: a panel over the table listing the last plays, newest first (never more than
/// <c>GameOptions.ReviewablePlays</c>, ADR 0014). It doesn't pause the game: the table keeps running behind it and the
/// owner refreshes the rows live. Done, Esc/B or a tap outside the panel closes it.
/// </summary>
public partial class PileReview : Control
{
    private readonly bool _compact = Device.Phone;
    private readonly VBoxContainer _rows = new();
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private PanelContainer _panel = null!;

    public PileReview()
    {
        Visible = false;
        AccessibilityName = "Last plays";
    }

    /// <summary>Raised when the player closes the view (Done, or a tap outside the panel).</summary>
    public event Action? CloseRequested;

    public bool IsOpen => Visible;

    /// <summary>The Done button, where focus starts.</summary>
    public Button Done { get; private set; } = null!;

    /// <summary>How many rows of plays are showing (for the headless check).</summary>
    public int PlayRows { get; private set; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        // A light shade: the table stays in view behind it, because the game goes on.
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.35f) };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        shade.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true })
            {
                CloseRequested?.Invoke();
                shade.AcceptEvent();
            }
        };
        AddChild(shade);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        column.AddChild(Ui.Title("Last plays", _compact ? 28 : 26));
        var hint = Ui.Label("Newest first. Everyone sees that you're looking.", _compact ? 16 : 14, new Color(Art.Cream, 0.75f));
        hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        hint.CustomMinimumSize = new Vector2(300, 0);
        column.AddChild(hint);
        _rows.AddThemeConstantOverride("separation", 8);
        _scroll.AddChild(_rows);
        _rows.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        column.AddChild(_scroll);
        Done = Ui.Button("Done", () => CloseRequested?.Invoke(), _compact ? 22 : 20);
        Done.CustomMinimumSize = new Vector2(140, 58); // a fingertip-sized target on every layout
        Done.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        column.AddChild(Done);

        _panel = Ui.PanelOf(column, Ui.Panel, Ui.Highlight);
        _panel.AccessibilityName = "Last plays";
        _panel.MouseFilter = MouseFilterEnum.Stop; // taps on the panel don't reach the shade
        ((StyleBoxFlat)_panel.GetThemeStylebox("panel")).SetContentMarginAll(_compact ? 16 : 20);
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        center.AddChild(_panel);
        AddChild(center);
    }

    /// <summary>Shows the view; the owner fills it with <see cref="SetRows"/>.</summary>
    public void Open()
    {
        Visible = true;
        FitToScreen();
    }

    public void Close() => Visible = false;

    public override void _Process(double delta)
    {
        if (Visible)
        {
            FitToScreen(); // rows change size as the game goes on, and the phone may turn
        }
    }

    /// <summary>Replaces the rows: the plays (newest first), or a single line when there are none yet.</summary>
    public void SetRows(IReadOnlyList<Control> rows, int playRows)
    {
        Ui.Clear(_rows);
        foreach (var row in rows)
        {
            _rows.AddChild(row);
        }

        PlayRows = playRows;
        FitToScreen();
    }

    /// <summary>Keeps the panel inside the screen at any text size: the list scrolls when it doesn't fit.</summary>
    private void FitToScreen()
    {
        var screen = GetViewportRect().Size;
        var width = Math.Min(_compact ? 620 : 560, screen.X - 48);
        var rowsHeight = _rows.GetCombinedMinimumSize().Y;
        var room = Math.Max(120, screen.Y - (_compact ? 230 : 260));
        _scroll.CustomMinimumSize = new Vector2(width, Math.Min(rowsHeight, room));
    }
}
