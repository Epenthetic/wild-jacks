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

    /// <summary>The mascot to the left of <paramref name="content"/>, as on every menu screen, optionally saying something.</summary>
    public static HBoxContainer Beside(Control content, float width = 240, string? says = null)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", (int)(width * 0.15f));
        var mascot = new MascotArt { CustomMinimumSize = new Vector2(width, width * 4 / 3), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        if (says is null)
        {
            row.AddChild(mascot);
        }
        else
        {
            var column = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            column.AddThemeConstantOverride("separation", 4);
            column.AddChild(SpeechBubble(says, width + 40));
            mascot.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            column.AddChild(mascot);
            row.AddChild(column);
        }

        row.AddChild(content);
        return row;
    }

    /// <summary>A cream speech bubble with a tail pointing down at the mascot.</summary>
    public static Control SpeechBubble(string text, float width)
    {
        var label = new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(width - 28, 0),
        };
        label.AddThemeFontOverride("font", Art.Slab);
        label.AddThemeFontSizeOverride("font_size", 20);
        label.AddThemeColorOverride("font_color", Art.Ink);

        var box = new StyleBoxFlat { BgColor = Art.Cream, BorderColor = Art.Rope, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 10, ContentMarginBottom = 10 };
        box.SetBorderWidthAll(3);
        box.SetCornerRadiusAll(16);
        var bubble = new PanelContainer();
        bubble.AddThemeStyleboxOverride("panel", box);
        bubble.AddChild(label);

        var tail = new BubbleTail { CustomMinimumSize = new Vector2(width, 16) };
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", -3); // tail overlaps the border
        column.AddChild(bubble);
        column.AddChild(tail);
        return column;
    }

    private partial class BubbleTail : Control
    {
        public override void _Draw()
        {
            var x = Size.X * 0.5f;
            DrawColoredPolygon(new[] { new Vector2(x - 14, 0), new Vector2(x + 14, 0), new Vector2(x - 2, Size.Y) }, Art.Rope);
            DrawColoredPolygon(new[] { new Vector2(x - 10, 0), new Vector2(x + 9, 0), new Vector2(x - 2, Size.Y - 5) }, Art.Cream);
        }
    }
}
