using System;
using Godot;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>New-game screen: number of players, game length and the experienced-player sneak option.</summary>
public partial class SetupScreen : CenterContainer
{
    private readonly OptionButton _players = new();
    private readonly OptionButton _length = new();
    private readonly CheckBox _sneak = new() { Text = "Sneak cards (experienced players)" };

    /// <summary>Raised with the chosen options and player count.</summary>
    public event Action<GameOptions, int>? StartRequested;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(380, 0) };
        column.AddThemeConstantOverride("separation", 14);

        column.AddChild(Ui.Label("Wild Jacks", 48, Ui.Highlight));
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

        column.AddChild(_sneak);
        column.AddChild(Ui.Button("Start game", Start, 22));
        AddChild(Ui.PanelOf(column, Ui.Panel));
    }

    private void Start()
    {
        var options = _length.GetSelectedId() switch
        {
            0 => GameOptions.Quick,
            2 => GameOptions.Long,
            _ => GameOptions.Standard,
        };
        StartRequested?.Invoke(options with { SneakCardsAllowed = _sneak.ButtonPressed }, _players.GetSelectedId());
    }

    private static HBoxContainer Row(string label, Control control)
    {
        var row = new HBoxContainer();
        var text = Ui.Label(label, 18);
        text.CustomMinimumSize = new Vector2(140, 0);
        row.AddChild(text);
        control.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(control);
        return row;
    }
}
