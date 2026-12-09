using System;
using Godot;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>New-game screen: number of players, game length and the experienced-player sneak option.</summary>
public partial class SetupScreen : CenterContainer
{
    private readonly OptionButton _players = new();
    private readonly OptionButton _length = new();
    private readonly OptionButton _pause = new();
    private readonly CheckBox _sneak = new() { Text = "Sneak cards (experienced players)" };

    /// <summary>Raised with the chosen options and player count.</summary>
    public event Action<GameOptions, int>? StartRequested;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(380, 0) };
        column.AddThemeConstantOverride("separation", 14);

        column.AddChild(Ui.Title("Wild Jacks", 56));
        column.AddChild(Ui.Label("You against computer opponents", 18));

        foreach (var n in new[] { 2, 3, 4 })
        {
            _players.AddItem($"{n} players", n);
        }

        _players.Selected = 2;
        column.AddChild(Row("Players", _players));

        _length.AddItem("Quick", 0);
        _length.AddItem("Standard", 1);
        _length.AddItem("Long", 2);
        _length.Selected = 0;
        column.AddChild(Row("Game length", _length));

        var min = (int)GameOptions.MinTurnReactionDelay.TotalSeconds;
        var max = (int)GameOptions.MaxTurnReactionDelay.TotalSeconds;
        for (var seconds = min; seconds <= max; seconds++)
        {
            _pause.AddItem($"{seconds} seconds", seconds);
        }

        _pause.Selected = 0;
        column.AddChild(Row("Pause between plays", _pause));

        column.AddChild(_sneak);
        column.AddChild(Ui.Button("Start game", Start, 22));
        var jack = new CardArt { Card = WildJacks.Core.Cards.Card.Of(WildJacks.Core.Cards.Rank.Jack, WildJacks.Core.Cards.Suit.Hearts), CustomMinimumSize = new Vector2(220, 308), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 36);
        row.AddChild(jack);
        row.AddChild(Ui.PanelOf(column, Ui.Panel));
        AddChild(row);
    }

    private void Start()
    {
        var options = _length.GetSelectedId() switch
        {
            0 => GameOptions.Quick,
            2 => GameOptions.Long,
            _ => GameOptions.Standard,
        };
        StartRequested?.Invoke(
            options with
            {
                SneakCardsAllowed = _sneak.ButtonPressed,
                TurnReactionDelay = TimeSpan.FromSeconds(_pause.GetSelectedId()),
            },
            _players.GetSelectedId());
    }

    private static HBoxContainer Row(string label, Control control)
    {
        var row = new HBoxContainer();
        var text = Ui.Label(label, 18);
        text.CustomMinimumSize = new Vector2(190, 0);
        row.AddChild(text);
        control.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(control);
        return row;
    }
}
