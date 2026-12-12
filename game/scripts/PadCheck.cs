using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>
/// Self-check for controller navigation (<c>-- --pad-check</c>, ADR 0043): sends simulated controller input to switch to
/// controller mode, move focus to the second hand card, select it with A, and move it right with RB, checking each step.
/// Needs a window (not <c>--headless</c>).
/// </summary>
public partial class PadCheck(LocalTable table) : Node
{
    private readonly Queue<Action> _steps = new();
    private double _wait = 1.5; // let the table lay out first
    private bool _planned;
    private Card _second;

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

        if (!_planned)
        {
            _planned = true;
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
            Fail("needs a window: headless Godot doesn't route input to the UI");
            return;
        }

        var cards = Cards();
        if (cards.Count < 3)
        {
            Fail("fewer than three cards in hand");
            return;
        }

        _second = cards[1].Card;

        // A trigger pull isn't mapped to any UI action, so it only switches to controller mode.
        _steps.Enqueue(() => Push(new InputEventJoypadMotion { Axis = JoyAxis.TriggerLeft, AxisValue = 1 }));
        _steps.Enqueue(() => Push(new InputEventJoypadMotion { Axis = JoyAxis.TriggerLeft, AxisValue = 0 }));
        _steps.Enqueue(() => Expect(Controller.Active, "a controller input didn't switch to controller mode"));
        _steps.Enqueue(() => Expect(Focused() == Cards()[0].Card, "focus didn't start on the first hand card"));
        Press(JoyButton.DpadRight);
        _steps.Enqueue(() => Expect(Focused() == _second, "D-pad right didn't move focus to the second card"));
        Press(JoyButton.A);
        _steps.Enqueue(() => Expect(Cards().Any(c => c.Card == _second && Ui.ArtOf(c)?.Selected == true), "A didn't select the focused card"));
        Press(JoyButton.RightShoulder);
        _steps.Enqueue(Verify);
    }

    private void Verify()
    {
        var hand = table.Round!.HandOf(table.HumanSeat).ToList();
        if (hand.IndexOf(_second) != 2)
        {
            Fail($"RB didn't move the selected card right: hand is {string.Join(" ", hand.Select(CardText.Short))}");
            return;
        }

        if (Focused() != _second)
        {
            Fail("focus didn't stay on the moved card");
            return;
        }

        GD.Print($"Pad check passed: focused, selected and moved {CardText.Short(_second)} with controller input.");
        GetTree().Quit();
    }

    private void Press(JoyButton button)
    {
        _steps.Enqueue(() => Push(new InputEventJoypadButton { ButtonIndex = button, Pressed = true }));
        _steps.Enqueue(() => Push(new InputEventJoypadButton { ButtonIndex = button, Pressed = false }));
        _steps.Enqueue(() => { }); // let the table refresh
    }

    private Card? Focused() => GetViewport().GuiGetFocusOwner() is HandCard card ? card.Card : null;

    private List<HandCard> Cards() => GetTree().Root.FindChildren("*", "Button", owned: false).OfType<HandCard>().ToList();

    private static void Push(InputEvent e) => Input.ParseInputEvent(e);

    private void Expect(bool ok, string why)
    {
        if (!ok)
        {
            Fail(why);
        }
    }

    private void Fail(string why)
    {
        _steps.Clear();
        GD.PrintErr($"Pad check failed: {why}");
        GetTree().Quit(1);
    }
}
