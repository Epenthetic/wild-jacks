using System;
using Godot;
using WildJacks.Core.Cards;

namespace WildJacks.Game;

/// <summary>
/// A card in the player's hand: click to select it, drag it onto another card to move it there.
/// Dropping on the left half of a card puts it before that card, on the right half after it.
/// </summary>
public partial class HandCard : Button
{
    private const string DragKey = "wild-jacks-hand-card";

    /// <summary>The card being dragged, if any. Drag data only carries a marker; the card itself stays on the C# side.</summary>
    private static Card? _dragged;

    public Card Card { get; init; }

    public bool FaceVisible { get; init; } = true;

    /// <summary>Raised on the card that was dropped on: (moved card, target card, after target).</summary>
    public Action<Card, Card, bool>? Moved { get; init; }

    public static bool IsDragging => _dragged is not null;

    public override Variant _GetDragData(Vector2 atPosition)
    {
        _dragged = Card;
        var preview = Ui.CardButton(FaceVisible ? Card : null, size: Mathf.RoundToInt(Size.X / 2.8f));
        preview.Modulate = new Color(1, 1, 1, 0.75f);
        preview.Position = -atPosition; // keep the grab point under the cursor
        var holder = new Control();
        holder.AddChild(preview);
        SetDragPreview(holder);
        return new Godot.Collections.Dictionary { { DragKey, true } };
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) =>
        _dragged is { } card && card != Card && IsOurs(data);

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (_dragged is { } card && IsOurs(data))
        {
            Moved?.Invoke(card, Card, atPosition.X >= Size.X / 2);
        }

        _dragged = null;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd)
        {
            _dragged = null; // dropped somewhere else or cancelled
        }
    }

    private static bool IsOurs(Variant data) =>
        data.VariantType == Variant.Type.Dictionary && data.AsGodotDictionary().ContainsKey(DragKey);
}
