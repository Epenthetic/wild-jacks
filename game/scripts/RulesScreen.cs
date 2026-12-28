using System;
using System.Text;
using System.Text.RegularExpressions;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// Shows the player-facing rules from <c>res://rules/player-rules.md</c>. It is the players' version of
/// RULES.md (ADR 0030, 0045); a build without it says so instead.
/// </summary>
public partial class RulesScreen : MarginContainer
{
    public const string RulesPath = "res://rules/player-rules.md";

    public event Action? BackRequested;

    /// <summary>B on a controller (or Escape) goes back, like the Back button.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel"))
        {
            AcceptEvent();
            BackRequested?.Invoke();
        }
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            // Phones: less side margin when upright, so the text gets the width (ADR 0062).
            var phoneSide = Device.Portrait ? 16 : 40;
            AddThemeConstantOverride($"margin_{side}", side is "left" or "right" ? (Device.Phone ? phoneSide : 60) : (Device.Phone ? 20 : 36));
        }

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 12);
        var text = new RichTextLabel
        {
            BbcodeEnabled = true,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            SelectionEnabled = true,
        };
        var fontSize = Ui.FontSize(Device.Phone ? 24 : 17); // phones show the 1280x600 canvas on a small screen (ADR 0036)
        text.AddThemeFontSizeOverride("normal_font_size", fontSize);
        text.AddThemeFontSizeOverride("bold_font_size", fontSize);
        text.AddThemeFontOverride("bold_font", Art.Slab);
        text.AddThemeConstantOverride("table_h_separation", 24);
        text.Text = FileAccess.FileExists(RulesPath)
            ? ToBbcode(FileAccess.GetFileAsString(RulesPath))
            : "[b]The rules aren't included in this build yet.[/b]";
        column.AddChild(text);
        column.AddChild(Ui.Button("Back", () => BackRequested?.Invoke(), 20));
        var panel = Ui.PanelOf(column, Ui.Panel);
        panel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (Device.Phone && Device.Portrait)
        {
            AddChild(panel); // upright, the text gets the whole width; no room for the mascot beside it (ADR 0062)
            return;
        }

        var row = MascotArt.Beside(panel, 150);
        row.GetChild<MascotArt>(0).SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(row);
    }

    /// <summary>The small Markdown subset the rules use: headings, bullets, tables, bold, italics.</summary>
    public static string ToBbcode(string markdown)
    {
        var output = new StringBuilder();
        var lines = markdown.Replace("\r", "").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd();
            if (line.StartsWith("|"))
            {
                var rows = new System.Collections.Generic.List<string[]>();
                for (; i < lines.Length && lines[i].TrimStart().StartsWith("|"); i++)
                {
                    var cells = lines[i].Trim().Trim('|').Split('|');
                    if (!Regex.IsMatch(lines[i], @"^\s*\|[\s\-|:]+\|\s*$"))
                    {
                        rows.Add(Array.ConvertAll(cells, c => Inline(c.Trim())));
                    }
                }

                i--;
                output.Append($"[table={rows[0].Length}]");
                for (var r = 0; r < rows.Count; r++)
                {
                    foreach (var cell in rows[r])
                    {
                        output.Append(r == 0 ? $"[cell][b][color=#e2b04a]{cell}[/color][/b][/cell]" : $"[cell]{cell}[/cell]");
                    }
                }

                output.Append("[/table]\n");
                continue;
            }

            if (line.StartsWith("# "))
            {
                output.Append($"[font_size={Ui.FontSize(34)}][color=#e2b04a][b]{Inline(line[2..])}[/b][/color][/font_size]\n");
            }
            else if (line.StartsWith("## "))
            {
                output.Append($"\n[font_size={Ui.FontSize(26)}][color=#e2b04a][b]{Inline(line[3..])}[/b][/color][/font_size]\n");
            }
            else if (line.StartsWith("### "))
            {
                output.Append($"[font_size={Ui.FontSize(20)}][color=#c9a66b][b]{Inline(line[4..])}[/b][/color][/font_size]\n");
            }
            else if (Regex.Match(line, @"^(\s*)- (.*)$") is { Success: true } bullet)
            {
                var indent = bullet.Groups[1].Value.Length >= 2 ? "        " : "   ";
                output.Append($"{indent}•  {Inline(bullet.Groups[2].Value)}\n");
            }
            else
            {
                output.Append(Inline(line)).Append('\n');
            }
        }

        return output.ToString();
    }

    private static string Inline(string text)
    {
        text = text.Replace("[", "[lb]");
        text = Regex.Replace(text, @"\*\*(.+?)\*\*", "[b]$1[/b]");
        return Regex.Replace(text, @"\*(.+?)\*", "[i]$1[/i]");
    }
}
