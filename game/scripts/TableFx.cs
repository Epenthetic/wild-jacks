using System;
using System.Collections.Generic;
using Godot;
using WildJacks.Core.Cards;

namespace WildJacks.Game;

/// <summary>
/// Cosmetic layer over the table: cards flying between seats, the draw pile and the pile, and short banners.
/// It never holds up the game; the table state is already final when an effect starts (ADR 0031).
/// Positions are looked up when each effect starts, so effects queued before a layout pass still land in the right place.
/// </summary>
public partial class TableFx : Control
{
    public TableFx()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Game-clock multiplier (the smoke test runs faster); effects shorten to match.</summary>
    public double TimeScale { get; set; } = 1;

    /// <summary>Seconds for one card flight at the current setting, already scaled; 0 when animation is off.</summary>
    public float Flight => (float)(PlayerSettings.FlightSeconds / TimeScale);

    public bool Enabled => PlayerSettings.FlightSeconds > 0;

    public override void _Ready() => SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

    /// <summary>Flies one card from <paramref name="from"/> to <paramref name="to"/> after <paramref name="delay"/> seconds.</summary>
    /// <param name="card">Face to show, or null for a card back.</param>
    public void Fly(Card? card, Func<Rect2?> from, Func<Rect2?> to, float delay, Action? landed = null)
    {
        After(delay, () =>
        {
            if (from() is not { } start || to() is not { } end)
            {
                landed?.Invoke();
                return;
            }

            var art = new CardArt { Card = card, MouseFilter = MouseFilterEnum.Ignore, Position = Local(start.Position), Size = start.Size };
            AddChild(art);
            var tween = art.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(art, "position", Local(end.Position), Flight);
            tween.TweenProperty(art, "size", end.Size, Flight);
            tween.Chain().TweenCallback(Callable.From(() =>
            {
                landed?.Invoke();
                art.QueueFree();
            }));
        });
    }

    /// <summary>A word that pops up over <paramref name="at"/>, wobbles, then fades.</summary>
    public void Banner(string text, Func<Rect2?> at, Color color, int fontSize, float delay = 0, float hold = 1.1f)
    {
        After(delay, () =>
        {
            if (at() is not { } area)
            {
                return;
            }

            var label = Ui.Title(text, fontSize, color);
            label.MouseFilter = MouseFilterEnum.Ignore;
            label.AddThemeColorOverride("font_outline_color", Art.LeatherDark);
            label.AddThemeConstantOverride("outline_size", Math.Max(4, fontSize / 8));
            AddChild(label);
            label.ResetSize();
            var size = label.GetCombinedMinimumSize();
            label.Size = size;
            label.PivotOffset = size / 2;
            label.Position = Local(area.GetCenter()) - size / 2;
            label.Scale = new Vector2(0.3f, 0.3f);

            var unit = Math.Max(Flight, 0.12f);
            var tween = label.CreateTween();
            tween.TweenProperty(label, "scale", new Vector2(1.15f, 1.15f), unit).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(label, "rotation", -0.08f, unit);
            tween.TweenProperty(label, "scale", Vector2.One, unit * 0.6f);
            tween.Parallel().TweenProperty(label, "rotation", 0.05f, unit * 0.6f);
            tween.TweenProperty(label, "rotation", 0f, unit * 0.5f);
            tween.TweenInterval(hold / TimeScale);
            tween.TweenProperty(label, "modulate:a", 0f, unit * 1.5f);
            tween.TweenCallback(Callable.From(label.QueueFree));
        });
    }

    /// <summary>A quick shake, for the pile when a round ends with a flourish.</summary>
    public void Shake(Control target, float delay = 0)
    {
        After(delay, () =>
        {
            target.PivotOffset = target.Size / 2;
            var step = Math.Max(Flight, 0.12f) / 4;
            var tween = target.CreateTween();
            foreach (var angle in new[] { 0.12f, -0.1f, 0.06f, -0.03f, 0f })
            {
                tween.TweenProperty(target, "rotation", angle, step);
            }
        });
    }

    private readonly Dictionary<string, Label> _notes = new();
    private readonly List<string> _notesShown = new();

    /// <summary>Every note shown so far, oldest first (for the headless checks).</summary>
    public IReadOnlyList<string> NotesShown => _notesShown;

    /// <summary>Raised when a note appears, with its text.</summary>
    public event Action<string>? NoteShown;

    /// <summary>
    /// A short line of text just above <paramref name="at"/>, readable for <paramref name="hold"/> seconds of real time
    /// (scaled like the game clock), in the banner style. With animation on it fades in and out; with animation off it is
    /// plain text that appears and disappears. A new note with the same <paramref name="key"/> replaces the one showing.
    /// </summary>
    public void Note(string key, string text, Func<Rect2?> at, Color color, int fontSize, float delay, float hold, Action? shown = null)
    {
        After(delay, () =>
        {
            if (_notes.TryGetValue(key, out var old) && IsInstanceValid(old))
            {
                old.QueueFree();
            }

            _notes.Remove(key);
            if (at() is not { } area)
            {
                return;
            }

            var label = Ui.Title(text, fontSize, color);
            label.MouseFilter = MouseFilterEnum.Ignore;
            label.AddThemeColorOverride("font_outline_color", Art.LeatherDark);
            label.AddThemeConstantOverride("outline_size", Math.Max(4, fontSize / 5));
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;

            // Wrap long notes to the screen; never wider than the text needs.
            var screen = GetViewportRect().Size;
            var natural = Art.Slab.GetStringSize(text, HorizontalAlignment.Left, -1, Ui.FontSize(fontSize)).X + Ui.FontSize(fontSize);
            var width = Math.Min(natural, Math.Max(200, screen.X - 32));
            label.CustomMinimumSize = new Vector2(width, 0);
            AddChild(label);
            var size = label.GetCombinedMinimumSize();
            label.Size = size;
            label.PivotOffset = size / 2;
            var position = new Vector2(area.GetCenter().X - size.X / 2, area.Position.Y - size.Y - 6);
            position.X = Math.Clamp(position.X, 8, Math.Max(8, screen.X - size.X - 8));
            position.Y = Math.Clamp(position.Y, 4, Math.Max(4, screen.Y - size.Y - 4));
            label.Position = Local(position);
            _notes[key] = label;
            _notesShown.Add(text);
            NoteShown?.Invoke(text);
            shown?.Invoke();

            var tween = label.CreateTween();
            if (Enabled)
            {
                var unit = Math.Max(Flight, 0.12f);
                label.Modulate = new Color(1, 1, 1, 0);
                label.Scale = new Vector2(0.85f, 0.85f);
                tween.TweenProperty(label, "modulate:a", 1f, unit);
                tween.Parallel().TweenProperty(label, "scale", Vector2.One, unit).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                tween.TweenInterval(hold / TimeScale);
                tween.TweenProperty(label, "modulate:a", 0f, unit);
            }
            else
            {
                tween.TweenInterval(hold / TimeScale);
            }

            tween.TweenCallback(Callable.From(() =>
            {
                if (_notes.TryGetValue(key, out var current) && current == label)
                {
                    _notes.Remove(key);
                }

                label.QueueFree();
            }));
        });
    }

    private void After(float delay, Action action)
    {
        if (delay <= 0)
        {
            action();
            return;
        }

        var tween = CreateTween();
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(action));
    }

    private Vector2 Local(Vector2 global) => global - GlobalPosition;
}
