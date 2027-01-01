using System;
using Godot;

namespace WildJacks.Game;

/// <summary>Non-interactive seat plaques and the walnut chair backs behind them.</summary>
internal sealed partial class RimSeats : Control
{
    private static readonly Color Shadow = new("281710");
    private static readonly Color Walnut = new("72472f");
    private static readonly Color Bevel = new("b88152");
    private (Vector2 Position, float Tilt)[] _chairs = Array.Empty<(Vector2, float)>();
    internal Action? PlaceRequested { get; set; }

    public RimSeats() => MouseFilter = MouseFilterEnum.Ignore;

    internal void Place(Vector2 center, Vector2 radii, bool phone, bool upright)
    {
        var count = GetChildCount();
        if (radii.X <= 0 || radii.Y <= 0)
        {
            return;
        }

        var changed = _chairs.Length != count;
        if (changed)
        {
            _chairs = new (Vector2, float)[count];
        }

        var sweep = Mathf.DegToRad(count switch { 1 => 0, 2 => 36, 3 => upright ? 48 : 54, 4 => phone ? 64 : 59, _ => phone ? 68 : 60 });
        for (var i = 0; i < count; i++)
        {
            var angle = count == 1 ? 0 : Mathf.Lerp(-sweep, sweep, (float)i / (count - 1));
            var plaque = GetChild<Control>(i);
            plaque.Size = plaque.GetCombinedMinimumSize();
            var spot = center + radii * new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
            // The phone's safe margin already reserves room above the content layer.
            spot.Y = Mathf.Max(spot.Y, plaque.Size.Y / 2 - (phone && !upright ? 8 : 0));
            plaque.Position = spot - plaque.Size / 2;
            var chair = (new Vector2(spot.X, plaque.Position.Y + 13), angle * 0.27f);
            changed |= _chairs[i] != chair;
            _chairs[i] = chair;
        }

        if (changed)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        foreach (var (position, tilt) in _chairs)
        {
            DrawSetTransform(position, tilt, Vector2.One);
            var silhouette = Art.RoundedRect(new Rect2(-42, -22, 84, 54), 15, 4);
            DrawColoredPolygon(Art.RoundedRect(new Rect2(-40, -19, 86, 54), 15, 4), new Color(Shadow, 0.62f));
            var light = Art.TableLight.Rotated(-tilt);
            var colors = Array.ConvertAll(silhouette, p => Shadow.Lerp(Bevel, 0.48f + 0.40f * (p / new Vector2(43, 32)).Dot(light)));
            DrawPolygon(silhouette, colors);
            DrawColoredPolygon(Art.RoundedRect(new Rect2(-37, -17, 74, 46), 12, 4), Walnut);
            DrawLine(new Vector2(-26, -15), new Vector2(26, -15), new Color(Bevel, 0.76f), 2, true);
            DrawCircle(new Vector2(-28, -8), 2, Bevel);
            DrawCircle(new Vector2(28, -8), 2, Bevel);
        }
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
