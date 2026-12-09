using System.Linq;
using Godot;
using WildJacks.Core.Cards;

namespace WildJacks.Game;

/// <summary>Placeholder entry scene: proves the Godot project can load the Core rules library.</summary>
public partial class Main : Control
{
    public override void _Ready()
    {
        var deck = Deck.CreateStandard();
        var label = GetNode<Label>("Status");
        label.Text = $"Wild Jacks\nCore loaded: {deck.Count} cards, {deck.Sum(c => c.Points)} points";
        GD.Print(label.Text.Replace('\n', ' '));
    }
}
