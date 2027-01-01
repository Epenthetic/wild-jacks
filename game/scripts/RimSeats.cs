using Godot;

namespace WildJacks.Game;

/// <summary>Live, non-interactive plaques on the same arc as the baked chair backs.</summary>
internal sealed partial class RimSeats : Control
{
    public RimSeats() => MouseFilter = MouseFilterEnum.Ignore;

    internal static float Angle(int index, int count, bool phone, bool upright)
    {
        var sweep = Mathf.DegToRad(count switch { 1 => 0, 2 => 36, 3 => upright ? 48 : 54, 4 => phone ? 64 : 59, _ => phone ? 68 : 60 });
        return count <= 1 ? 0 : Mathf.Lerp(-sweep, sweep, (float)index / (count - 1));
    }

    internal static Vector2 Spot(Vector2 center, Vector2 radii, float angle) =>
        center + radii * new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));

    internal void Place(Vector2 center, Vector2 radii, bool phone, bool upright)
    {
        var count = GetChildCount();
        if (radii.X <= 0 || radii.Y <= 0)
        {
            return;
        }

        for (var i = 0; i < count; i++)
        {
            var plaque = GetChild<Control>(i);
            plaque.Size = plaque.GetCombinedMinimumSize();
            var spot = Spot(center, radii, Angle(i, count, phone, upright));
            // The phone's safe margin already reserves room above the content layer.
            spot.Y = Mathf.Max(spot.Y, plaque.Size.Y / 2 - (phone && !upright ? 8 : 0));
            plaque.Position = spot - plaque.Size / 2;
        }
    }
}
