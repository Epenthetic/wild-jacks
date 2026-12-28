using System;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// Phones: a short notice before a table of more than <see cref="Device.MaxPortraitPlayers"/> players turns the screen to
/// landscape, when the orientation setting would otherwise allow portrait (ADR 0062). It stays for
/// <see cref="Seconds"/>, or until tapped (or a key or controller button is pressed), then <see cref="Done"/> runs once.
/// </summary>
public partial class LandscapeNotice : Control
{
    /// <summary>How long the notice stays unless tapped: long enough to read (at least 1.5 s).</summary>
    public const double Seconds = 2.0;

    private readonly Action _done;
    private bool _finished;

    public LandscapeNotice(Action done)
    {
        _done = done;
        AccessibilityName = "This table plays in landscape";
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        var title = Ui.Title("This table plays in landscape", 30);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.CustomMinimumSize = new Vector2(Math.Min(460, Device.PhonePortraitCanvas.X - 120), 0);
        title.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Assertive;
        column.AddChild(title);
        var hint = Ui.Hint($"Tables of more than {Device.MaxPortraitPlayers} players need the width. Turn your phone sideways.");
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        hint.CustomMinimumSize = title.CustomMinimumSize;
        column.AddChild(hint);
        var panel = Ui.PanelOf(column, Ui.Panel, Ui.Highlight);
        ((StyleBoxFlat)panel.GetThemeStylebox("panel")).SetContentMarginAll(22);
        panel.MouseFilter = MouseFilterEnum.Ignore;
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        center.AddChild(panel);
        AddChild(center);
        GetTree().CreateTimer(Seconds).Timeout += Finish;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true })
        {
            AcceptEvent();
            Finish();
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_accept") || e.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Finish();
        }
    }

    private void Finish()
    {
        if (!IsInstanceValid(this) || _finished || !IsInsideTree())
        {
            return;
        }

        _finished = true;
        Callable.From(_done).CallDeferred(); // not while this notice is still handling the tap
    }
}
