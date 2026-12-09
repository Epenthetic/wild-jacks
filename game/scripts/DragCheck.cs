using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>
/// Self-check for drag-to-reorder (<c>-- --drag-check</c>): sends real mouse events to drag the first hand card
/// onto the right half of the last one, then checks that it moved to the end and wasn't selected by the click.
/// Needs a window (not <c>--headless</c>).
/// </summary>
public partial class DragCheck(LocalTable table) : Node
{
    private readonly Queue<Action> _steps = new();
    private double _wait = 1.5; // let the table lay out first
    private List<Card>? _before;

    public override void _Process(double delta)
    {
        if (table.Stage == TableStage.ChoosingDealSize)
        {
            table.ChooseDealSize(DealSizes.Default);
        }

        _wait -= delta;
        if (_wait > 0)
        {
            return;
        }

        if (_before is null)
        {
            Plan();
            return;
        }

        if (_steps.TryDequeue(out var step))
        {
            step();
        }
    }

    private void Plan()
    {
        if (DisplayServer.GetName() == "headless")
        {
            Fail("needs a window: headless Godot doesn't route mouse input to the UI");
            return;
        }

        var cards = Cards();
        if (cards.Count < 2)
        {
            Fail("fewer than two cards in hand");
            return;
        }

        _before = cards.Select(c => c.Card).ToList();
        var from = cards[0].GetGlobalRect().GetCenter();
        var to = cards[^1].GetGlobalRect().GetCenter() + new Vector2(cards[^1].Size.X / 4, 0);
        _steps.Enqueue(() => Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = from, GlobalPosition = from }));
        for (var i = 1; i <= 10; i++)
        {
            var at = from.Lerp(to, i / 10f);
            _steps.Enqueue(() => Push(new InputEventMouseMotion { Position = at, GlobalPosition = at, ButtonMask = MouseButtonMask.Left, Relative = (to - from) / 10 }));
        }

        _steps.Enqueue(() => Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = to, GlobalPosition = to }));
        _steps.Enqueue(() => { });
        _steps.Enqueue(() => { });
        _steps.Enqueue(Verify);
    }

    private void Verify()
    {
        var after = table.Round!.HandOf(table.HumanSeat).ToList();
        var expected = _before!.Skip(1).Append(_before![0]).ToList();
        if (!after.SequenceEqual(expected))
        {
            Fail($"hand is {string.Join(" ", after.Select(CardText.Short))}, expected {string.Join(" ", expected.Select(CardText.Short))}");
            return;
        }

        if (Cards().Any(c => Ui.ArtOf(c)?.Selected == true))
        {
            Fail("the dragged card was also selected");
            return;
        }

        GD.Print($"Drag check passed: {CardText.Short(_before![0])} moved to the end.");
        GetTree().Quit();
    }

    private List<HandCard> Cards() => GetTree().Root.FindChildren("*", "Button", owned: false).OfType<HandCard>().ToList();

    private static void Push(InputEvent e) => Input.ParseInputEvent(e);

    private void Fail(string why)
    {
        GD.PrintErr($"Drag check failed: {why}");
        GetTree().Quit(1);
    }
}
