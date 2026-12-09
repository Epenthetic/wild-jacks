using Godot;

namespace WildJacks.Game;

/// <summary>
/// The game's cowboy mascot, framed. Shown on the title screen and the other menu screens, and meant for tutorials,
/// achievements and future screens (ADR 0032). The same character is drawn on every Jack.
/// </summary>
public partial class MascotArt : Control
{
    public MascotArt()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var frame = new Rect2(Vector2.Zero, Size);
        DrawColoredPolygon(Art.RoundedRect(new Rect2(frame.Position + new Vector2(3, 6), frame.Size), Size.X * 0.08f), new Color(0, 0, 0, 0.35f));
        DrawColoredPolygon(Art.RoundedRect(frame, Size.X * 0.08f), Art.LeatherDark);
        Art.DrawStitches(this, frame.Grow(-Size.X * 0.035f), Size.X * 0.06f, Art.Rope, 2, 6);
        var portrait = frame.Grow(-Size.X * 0.08f);
        portrait.Size -= new Vector2(0, Size.Y * 0.12f);
        Art.DrawWildJack(this, portrait, Art.BarnRed);

        var font = Art.Slab;
        var size = (int)(Size.Y * 0.075f);
        var name = GameInfo.MascotName.ToUpperInvariant();
        var width = font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X;
        DrawString(font, new Vector2((Size.X - width) / 2, Size.Y * 0.94f), name, HorizontalAlignment.Left, -1, size, Art.Brass);
    }

    /// <summary>The mascot to the left of <paramref name="content"/>, as on every menu screen.</summary>
    public static HBoxContainer Beside(Control content, float width = 240)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", (int)(width * 0.15f));
        row.AddChild(new MascotArt { CustomMinimumSize = new Vector2(width, width * 4 / 3), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        row.AddChild(content);
        return row;
    }
}
