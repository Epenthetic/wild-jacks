using Godot;

namespace WildJacks.Game;

public partial class TableScreen
{
    private TableSurface _surface = null!;
    private bool _surfaceUpright;
    private readonly SubViewport _sceneryTarget = new()
    {
        Disable3D = true, GuiDisableInput = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
    };
    private readonly TableScenery _scenery = new();
    private bool _bakePending;

    private void AddScenery()
    {
        AddChild(_sceneryTarget);
        _sceneryTarget.AddChild(_scenery);
        var quad = new TextureRect
        {
            Texture = _sceneryTarget.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(quad);
        quad.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += RequestScenery;
    }

    private void RequestScenery()
    {
        if (_bakePending || !IsInsideTree()) return;
        _bakePending = true;
        GetTree().ProcessFrame += BakeScenery; // coalesce the cascaded container sorts before painting
    }

    private Vector2 PileSize(bool upright) => upright ? new(180, 250) : _compact ? new(136, 189) : new(154, 214);
    private static int PileGap(bool upright) => upright ? 28 : 20;

    private void BakeScenery()
    {
        GetTree().ProcessFrame -= BakeScenery;
        _bakePending = false;
        if (!IsInsideTree() || _surface is null || !_surface.IsInsideTree() || Size.X < 2 || Size.Y < 2) return;
        var (center, radii) = _surface.TopEllipse;
        if (radii.Y < 4) return;
        center += _surface.GlobalPosition - GlobalPosition;
        var layout = new TableScenery.Layout(Size, center, radii, PileSize(_surfaceUpright), PileGap(_surfaceUpright),
            _seats.GetChildCount(), _compact, _surfaceUpright);
        if (layout == _scenery.Geometry) return;

        var scale = Mathf.Min(1, 1440 / Mathf.Max(Size.X, Size.Y));
        var pixels = new Vector2I(Mathf.Max(2, Mathf.CeilToInt(Size.X * scale)), Mathf.Max(2, Mathf.CeilToInt(Size.Y * scale)));
        if (_sceneryTarget.Size != pixels) _sceneryTarget.Size = pixels;
        _scenery.Paint(layout, pixels);
        _sceneryTarget.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    private void PlaceSeats()
    {
        if (_surface is null) return;
        var (center, radii) = _surface.TopEllipse;
        _seats.Place(center + _surface.GlobalPosition - _seats.GlobalPosition, radii, _compact, _surfaceUpright);
        RequestScenery(); // the snapshot ignores changes to live text and cards
    }

    private TableSurface BuildSurface(Control content, bool upright)
    {
        var layer = new Control { MouseFilter = MouseFilterEnum.Ignore };
        layer.AddChild(content);
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var pileSize = PileSize(upright);
        _draw.CustomMinimumSize = _pileCard.CustomMinimumSize = pileSize;
        var piles = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        piles.AddThemeConstantOverride("separation", PileGap(upright));
        piles.AddChild(_draw);
        piles.AddChild(_pileCard);
        layer.AddChild(piles);
        _suitRow.Columns = _compact ? _suitRow.GetChildCount() : 2;
        if (!upright)
        {
            layer.AddChild(_suitRow);
        }

        var surface = new TableSurface(layer, margin: _compact ? 10 : 18, upright: upright);
        _surface = surface;
        _surfaceUpright = upright;
        void Place()
        {
            var (center, _) = surface.TopEllipse;
            center -= layer.Position;
            piles.Size = piles.GetCombinedMinimumSize();
            piles.Position = center + TableSurface.PileOffset(upright) - piles.Size / 2;
            _seats.Position = layer.GlobalPosition - GlobalPosition;
            PlaceSeats();
            if (!upright)
            {
                _suitRow.Size = _suitRow.GetCombinedMinimumSize();
                // Phones use the gap above the hand; desktop can use the space beside the piles instead.
                _suitRow.Position = _compact
                    ? new Vector2((layer.Size.X - _suitRow.Size.X) / 2, layer.Size.Y - HandWindow - _suitRow.Size.Y - 2)
                    : new Vector2((piles.Position.X - _suitRow.Size.X) / 2, center.Y - _suitRow.Size.Y / 2);
            }
        }

        layer.ItemRectChanged += Place;
        surface.ItemRectChanged += RequestScenery;
        return surface;
    }

    private static Control Space() => new() { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ExpandFill };

    private static HFlowContainer Actions(params Control[] controls)
    {
        var row = new HFlowContainer();
        row.AddThemeConstantOverride("h_separation", 8);
        row.AddThemeConstantOverride("v_separation", 8);
        foreach (var child in controls)
        {
            row.AddChild(child);
        }
        return row;
    }

    private Control BuildRimDesktop()
    {
        var main = new VBoxContainer();
        main.AddThemeConstantOverride("separation", 8);
        main.AddChild(Space());
        var info = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        info.AddThemeConstantOverride("separation", 16);
        info.AddChild(_ownSeat);
        var notes = new VBoxContainer();
        notes.AddChild(_tableInfo);
        notes.AddChild(_turnInfo);
        notes.AddChild(_coach);
        info.AddChild(notes);
        main.AddChild(info);
        main.AddChild(_status);
        main.AddChild(_assist);
        main.AddChild(Actions(_play, _accept, _endTurn, _withLastCard, _withLock));
        var anyTime = Actions(_sayLastCard, _sayLock, _callOut);
        foreach (var tool in HandTools())
        {
            anyTime.AddChild(tool);
        }
        main.AddChild(anyTime);
        main.AddChild(_padHints);
        main.AddChild(_handScroll);
        return main;
    }

    private Control BuildRimLandscape()
    {
        var main = new VBoxContainer();
        main.AddThemeConstantOverride("separation", 8);
        var middle = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        var left = new VBoxContainer { CustomMinimumSize = new Vector2(208, 0) };
        left.AddThemeConstantOverride("separation", 4);
        left.AddChild(_ownSeat);
        var notes = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        notes.AddThemeConstantOverride("separation", 4);
        foreach (var label in new[] { _tableInfo, _turnInfo, _lastPlay, _status, _assist, _padHints })
        {
            label.HorizontalAlignment = HorizontalAlignment.Left;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = Vector2.Zero;
            notes.AddChild(label);
        }
        notes.AddChild(_coach);
        var noteScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            FollowFocus = true,
        };
        noteScroll.AddChild(notes);
        left.AddChild(noteScroll);
        left.AddChild(_sayLastCard);
        left.AddChild(_sayLock);
        left.AddChild(_callOut);
        middle.AddChild(left);
        middle.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        _more.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        var right = ThumbColumn(_more, Space(), _play, _accept, _endTurn, _withLastCard, _withLock, Space());
        middle.AddChild(right);
        main.AddChild(middle);
        main.AddChild(_handScroll);
        return main;
    }

    private Control BuildRimPortrait()
    {
        var main = new VBoxContainer();
        main.AddThemeConstantOverride("separation", 8);
        _more.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        main.AddChild(_more);
        main.AddChild(Space());
        foreach (var label in new[] { _tableInfo, _turnInfo, _lastPlay, _status, _assist, _padHints })
        {
            label.HorizontalAlignment = HorizontalAlignment.Center;
            main.AddChild(label);
        }
        main.AddChild(_coach);
        main.AddChild(_suitRow);
        main.AddChild(ButtonRow(_withLastCard, _withLock));
        main.AddChild(ButtonRow(_sayLastCard, _sayLock, _callOut));
        main.AddChild(ButtonRow(_play, _accept, _endTurn));
        main.AddChild(_ownSeat);
        main.AddChild(_handScroll);
        return main;
    }
}
