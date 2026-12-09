using Godot;

namespace WildJacks.Game;

/// <summary>The Wild Jack himself, the game's cowboy mascot, framed for the title screen (ADR 0028).</summary>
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
        const string name = "THE WILD JACK";
        var width = font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X;
        DrawString(font, new Vector2((Size.X - width) / 2, Size.Y * 0.94f), name, HorizontalAlignment.Left, -1, size, Art.Brass);
    }
}
