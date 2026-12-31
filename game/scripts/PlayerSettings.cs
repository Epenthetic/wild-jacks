using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>How fast cards move on the table.</summary>
public enum AnimationSpeed
{
    Off,
    Normal,
    Fast,
}

/// <summary>How strongly phones and controllers vibrate on table events (ADR 0042).</summary>
public enum Vibration
{
    Off,
    Light,
    Strong,
}

/// <summary>
/// Which way a phone shows the menus and tables small enough to stand upright (ADR 0041, 0062). Saved as
/// <c>table_orientation</c>, its name before the menus followed it too: keep the key.
/// </summary>
public enum TableOrientation
{
    /// <summary>Follow the phone as it turns.</summary>
    Auto,
    Landscape,
    Portrait,
}

/// <summary>Per-player preferences, saved between sessions in <c>user://settings.cfg</c> (ADR 0030).</summary>
public static class PlayerSettings
{
    private const string Path = "user://settings.cfg";
    private const string Section = "player";

    private static bool _loaded;
    private static int _pauseSeconds = (int)GameOptions.MinTurnReactionDelay.TotalSeconds;
    private static AnimationSpeed _animation = AnimationSpeed.Normal;
    private static bool _assisted;
    private static TableOrientation _tableOrientation = TableOrientation.Auto;
    private static int _textScale = 100;
    private static CardColors _cardColors = CardColors.Standard;
    private static bool _highContrastCards;
    private static Vibration _vibration = Vibration.Light;
    private static bool _tips = true;
    private static bool _practiceDone;
    private static bool _firstRunDone;
    private static bool _showFrameRate;
    private static readonly HashSet<Tip> _seenTips = new();

    /// <summary>Text and control sizes the player can pick, in percent.</summary>
    public static readonly int[] TextScales = { 100, 115, 130 };

    /// <summary>Pause after each play, within the range the rules allow.</summary>
    public static int PauseSeconds
    {
        get { Load(); return _pauseSeconds; }
        set
        {
            _pauseSeconds = Math.Clamp(value, (int)GameOptions.MinTurnReactionDelay.TotalSeconds, (int)GameOptions.MaxTurnReactionDelay.TotalSeconds);
            Save();
        }
    }

    public static AnimationSpeed Animation
    {
        get { Load(); return _animation; }
        set { _animation = value; Save(); }
    }

    /// <summary>Assisted mode by default for new games: reminders and warnings.</summary>
    public static bool Assisted
    {
        get { Load(); return _assisted; }
        set { _assisted = value; Save(); }
    }

    /// <summary>Phones: the orientation of the menus and of tables with few enough players for portrait ("Screen orientation").</summary>
    public static TableOrientation TableOrientation
    {
        get { Load(); return _tableOrientation; }
        set { _tableOrientation = value; Save(); }
    }

    /// <summary>Text and control size in percent (one of <see cref="TextScales"/>), applied as the window's content scale.</summary>
    public static int TextScale
    {
        get { Load(); return _textScale; }
        set { _textScale = Array.IndexOf(TextScales, value) >= 0 ? value : 100; Save(); }
    }

    /// <summary>Which colors the suits are drawn in ("Card colors"), one of <see cref="CardPalettes.Modes"/>.</summary>
    public static CardColors CardColors
    {
        get { Load(); return _cardColors; }
        set { _cardColors = value; Save(); }
    }

    /// <summary>White cards with large indices and darker suit colors.</summary>
    public static bool HighContrastCards
    {
        get { Load(); return _highContrastCards; }
        set { _highContrastCards = value; Save(); }
    }

    public static Vibration Vibration
    {
        get { Load(); return _vibration; }
        set { _vibration = value; Save(); }
    }

    /// <summary>First-time tips in real games (ADR 0046). Turning them on starts them over.</summary>
    public static bool Tips
    {
        get { Load(); return _tips; }
        set
        {
            Load();
            _tips = value;
            if (value)
            {
                _seenTips.Clear();
            }

            Save();
        }
    }

    public static IReadOnlyCollection<Tip> SeenTips
    {
        get { Load(); return _seenTips; }
    }

    public static void SawTip(Tip tip)
    {
        Load();
        if (_seenTips.Add(tip))
        {
            Save();
        }
    }

    /// <summary>The practice round has been played to its end, so the menu stops suggesting it.</summary>
    public static bool PracticeDone
    {
        get { Load(); return _practiceDone; }
        set { Load(); _practiceDone = value; Save(); }
    }

    /// <summary>
    /// The first-launch screen (text size and orientation) has been finished with Start, or isn't needed because the
    /// settings file is older than that screen (<see cref="FirstLaunch"/>, ADR 0062).
    /// </summary>
    public static bool FirstRunDone
    {
        get { Load(); return _firstRunDone; }
        set { Load(); _firstRunDone = value; Save(); }
    }

    /// <summary>
    /// The frame rate readout (graphics plan step 0a, <see cref="FrameRateReadout"/>): off by default; only Settings turns
    /// it on, never a command-line flag or a check. Raises <see cref="ShowFrameRateChanged"/> when it changes.
    /// </summary>
    public static bool ShowFrameRate
    {
        get { Load(); return _showFrameRate; }
        set
        {
            Load();
            if (_showFrameRate == value)
            {
                return;
            }

            _showFrameRate = value;
            Save();
            ShowFrameRateChanged?.Invoke();
        }
    }

    /// <summary>Raised after <see cref="ShowFrameRate"/> changes, so the readout can appear or go at once.</summary>
    public static event Action? ShowFrameRateChanged;

    /// <summary>The saved frame rate setting in a loaded settings file: on only for a saved true; missing or not a bool reads as off.</summary>
    public static bool ShowFrameRateIn(ConfigFile? loaded) =>
        loaded is not null && loaded.HasSectionKey(Section, "show_frame_rate")
        && loaded.GetValue(Section, "show_frame_rate") is { VariantType: Variant.Type.Bool } saved && saved.AsBool();

    /// <summary>The first-launch rule applied to a loaded settings file, or to none (null). Used by the layout check too.</summary>
    public static bool FirstRunDoneIn(ConfigFile? loaded) => FirstLaunch.IsDone(
        settingsFileExists: loaded is not null,
        savedFlag: loaded is not null && loaded.HasSectionKey(Section, "first_run_done") ? (bool)loaded.GetValue(Section, "first_run_done") : null);

    /// <summary>Seconds a card takes to fly across the table; 0 when animation is off.</summary>
    public static float FlightSeconds => Animation switch
    {
        AnimationSpeed.Off => 0,
        AnimationSpeed.Fast => 0.18f,
        _ => 0.35f,
    };

    private static void Load()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        var config = new ConfigFile();
        if (config.Load(Path) != Error.Ok)
        {
            _firstRunDone = FirstRunDoneIn(null); // a fresh install (or an unreadable file): show the first-launch screen
            return;
        }

        _firstRunDone = FirstRunDoneIn(config);
        _showFrameRate = ShowFrameRateIn(config);
        _pauseSeconds = Math.Clamp((int)config.GetValue(Section, "pause_seconds", _pauseSeconds), (int)GameOptions.MinTurnReactionDelay.TotalSeconds, (int)GameOptions.MaxTurnReactionDelay.TotalSeconds);
        _animation = Enum.TryParse<AnimationSpeed>((string)config.GetValue(Section, "animation", _animation.ToString()), out var speed) ? speed : AnimationSpeed.Normal;
        _assisted = (bool)config.GetValue(Section, "assisted", _assisted);
        var scale = (int)config.GetValue(Section, "text_scale", _textScale);
        _textScale = Array.IndexOf(TextScales, scale) >= 0 ? scale : 100;
        // Saved as a key name; files from before the card color modes have only the four-color switch (ADR 0042).
        _cardColors = CardPalettes.FromSaved(
            config.HasSectionKey(Section, "card_colors") ? config.GetValue(Section, "card_colors").AsString() : null,
            config.HasSectionKey(Section, "four_color_deck") ? config.GetValue(Section, "four_color_deck").AsBool() : null);
        _highContrastCards = (bool)config.GetValue(Section, "high_contrast_cards", _highContrastCards);
        _vibration = Enum.TryParse<Vibration>((string)config.GetValue(Section, "vibration", _vibration.ToString()), out var vibration) ? vibration : Vibration.Light;
        _tips = (bool)config.GetValue(Section, "tips", _tips);
        _practiceDone = (bool)config.GetValue(Section, "practice_done", _practiceDone);
        foreach (var name in ((string)config.GetValue(Section, "seen_tips", "")).Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Enum.TryParse<Tip>(name, out var tip) && Enum.IsDefined(tip))
            {
                _seenTips.Add(tip);
            }
        }

        _tableOrientation = Enum.TryParse<TableOrientation>((string)config.GetValue(Section, "table_orientation", _tableOrientation.ToString()), out var orientation) ? orientation : TableOrientation.Auto;
    }

    private static void Save()
    {
        var config = new ConfigFile();
        config.SetValue(Section, "pause_seconds", _pauseSeconds);
        config.SetValue(Section, "animation", _animation.ToString());
        config.SetValue(Section, "assisted", _assisted);
        config.SetValue(Section, "table_orientation", _tableOrientation.ToString());
        config.SetValue(Section, "text_scale", _textScale);
        config.SetValue(Section, "card_colors", CardPalettes.Key(_cardColors));
        config.SetValue(Section, "four_color_deck", _cardColors == CardColors.FourColor); // what an older version reads
        config.SetValue(Section, "high_contrast_cards", _highContrastCards);
        config.SetValue(Section, "vibration", _vibration.ToString());
        config.SetValue(Section, "tips", _tips);
        config.SetValue(Section, "practice_done", _practiceDone);
        config.SetValue(Section, "first_run_done", _firstRunDone);
        config.SetValue(Section, "show_frame_rate", _showFrameRate);
        config.SetValue(Section, "seen_tips", string.Join(',', _seenTips.Select(t => t.ToString())));
        config.Save(Path);
    }
}
