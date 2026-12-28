using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;

namespace WildJacks.Game;

/// <summary>
/// Headless self-check for the card color modes (<c>-- --card-colors-check</c>): for every mode, with normal and
/// high-contrast cards, draws the whole deck (and a card back) at a hand and a pile size, and fails if any drawing
/// throws, any card isn't drawn, or a suit color doesn't match its palette. Prints "Card colors check passed: ..." or
/// "Card colors check failed: ...". Doesn't read or change any saved setting; how the colors look needs a person.
/// </summary>
public partial class CardColorsCheck : Node
{
    private readonly List<string> _failures = new();
    private int _exceptions;
    private string? _firstException;

    public override async void _Ready()
    {
        var (mode, highContrast) = (Art.CardColors, Art.HighContrastCards);
        AppDomain.CurrentDomain.FirstChanceException += OnException;
        var drawn = 0;
        try
        {
            drawn = await Run();
        }
        catch (Exception e)
        {
            _failures.Add($"the check threw {e.GetType().Name}: {e.Message}");
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= OnException;
            (Art.CardColors, Art.HighContrastCards) = (mode, highContrast);
        }

        if (_exceptions > 0)
        {
            _failures.Add($"{_exceptions} exceptions while drawing, first: {_firstException}");
        }

        if (_failures.Count == 0)
        {
            GD.Print($"Card colors check passed: {CardPalettes.Modes.Count} modes x 2 contrasts, {drawn} cards drawn.");
            GetTree().Quit();
        }
        else
        {
            GD.PrintErr($"Card colors check failed: {string.Join("; ", _failures)}");
            GetTree().Quit(1);
        }
    }

    private void OnException(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
    {
        _exceptions++;
        _firstException ??= $"{e.Exception.GetType().Name}: {e.Exception.Message}";
    }

    private async Task<int> Run()
    {
        var cards = Deck.CreateStandard().Distinct().Cast<Card?>().Append(null).ToList();
        var total = 0;
        foreach (var mode in CardPalettes.Modes)
        {
            foreach (var highContrast in new[] { false, true })
            {
                (Art.CardColors, Art.HighContrastCards) = (mode, highContrast);
                var palette = CardPalettes.For(mode, highContrast);
                foreach (var suit in new[] { Suit.Hearts, Suit.Diamonds, Suit.Clubs, Suit.Spades })
                {
                    if (Art.SuitColor(suit) != new Color(palette.For(suit)))
                    {
                        _failures.Add($"{CardPalettes.Key(mode)} (high contrast {highContrast}): {suit} isn't its palette color");
                    }
                }

                var row = new HBoxContainer();
                AddChild(row);
                var count = 0;
                foreach (var size in new[] { new Vector2(62, 86), new Vector2(124, 172) })
                {
                    foreach (var card in cards)
                    {
                        var art = new CardArt { Card = card, CustomMinimumSize = size };
                        art.Draw += () => count++;
                        row.AddChild(art);
                    }
                }

                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                var expected = cards.Count * 2;
                if (count < expected)
                {
                    _failures.Add($"{CardPalettes.Key(mode)} (high contrast {highContrast}): drew {count} of {expected} cards");
                }

                GD.Print($"Card colors check: {CardPalettes.Key(mode)}, high contrast {highContrast}: {count} cards drawn.");
                total += count;
                row.QueueFree();
            }
        }

        return total;
    }
}
