using System;
using Godot;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>How fast cards move on the table.</summary>
public enum AnimationSpeed
{
    Off,
    Normal,
    Fast,
}

/// <summary>Which way a phone shows tables small enough to stand upright (ADR 0041).</summary>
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

    /// <summary>Phones: the orientation of tables with few enough players for portrait.</summary>
    public static TableOrientation TableOrientation
    {
        get { Load(); return _tableOrientation; }
        set { _tableOrientation = value; Save(); }
    }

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
            return;
        }

        _pauseSeconds = Math.Clamp((int)config.GetValue(Section, "pause_seconds", _pauseSeconds), (int)GameOptions.MinTurnReactionDelay.TotalSeconds, (int)GameOptions.MaxTurnReactionDelay.TotalSeconds);
        _animation = Enum.TryParse<AnimationSpeed>((string)config.GetValue(Section, "animation", _animation.ToString()), out var speed) ? speed : AnimationSpeed.Normal;
        _assisted = (bool)config.GetValue(Section, "assisted", _assisted);
        _tableOrientation = Enum.TryParse<TableOrientation>((string)config.GetValue(Section, "table_orientation", _tableOrientation.ToString()), out var orientation) ? orientation : TableOrientation.Auto;
    }

    private static void Save()
    {
        var config = new ConfigFile();
        config.SetValue(Section, "pause_seconds", _pauseSeconds);
        config.SetValue(Section, "animation", _animation.ToString());
        config.SetValue(Section, "assisted", _assisted);
        config.SetValue(Section, "table_orientation", _tableOrientation.ToString());
        config.Save(Path);
    }
}
