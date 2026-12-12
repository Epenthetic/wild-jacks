using System;
using Godot;
using WildJacks.Core.Rules;

namespace WildJacks.Game;

/// <summary>
/// Short vibration patterns for table events (ADR 0033, 0042): the phone's motor on mobile and rumble on any connected
/// controller. Each event has its own rhythm, so players can tell them apart without looking.
/// </summary>
public static class Haptics
{
    /// <summary>The pattern for <paramref name="e"/> as seen by <paramref name="me"/>: milliseconds on, off, on, ...; null for none.</summary>
    public static int[]? PatternFor(GameEvent e, int me) => e switch
    {
        TurnStarted turn when turn.Player == me => new[] { 40 },
        AttackPending attack when attack.Target == me => new[] { 60, 90, 60 },
        CalledOut called when called.Target == me => new[] { 180 },
        WrongCallout wrong when wrong.Caller == me => new[] { 180 },
        WrongChallenge wrong when wrong.Challenger == me => new[] { 180 },
        SneakCaught caught when caught.Player == me => new[] { 180 },
        RoundEnded { Result.Reason: RoundEndReason.Lock or RoundEndReason.Slam or RoundEndReason.SlamReversal } => new[] { 50, 60, 50, 60, 220 },
        _ => null,
    };

    /// <summary>Plays the pattern for <paramref name="e"/>, if it has one and vibration is on.</summary>
    public static void Play(SceneTree tree, GameEvent e, int me)
    {
        if (PlayerSettings.Vibration == Vibration.Off || PatternFor(e, me) is not { } pattern)
        {
            return;
        }

        var strength = PlayerSettings.Vibration == Vibration.Strong ? 1f : 0.45f;
        var at = 0.0;
        for (var i = 0; i < pattern.Length; i++)
        {
            if (i % 2 == 0)
            {
                var ms = pattern[i];
                if (at == 0)
                {
                    Buzz(ms, strength);
                }
                else
                {
                    tree.CreateTimer(at).Timeout += () => Buzz(ms, strength);
                }
            }

            at += pattern[i] / 1000.0;
        }
    }

    private static void Buzz(int ms, float strength)
    {
        if (OS.HasFeature("mobile"))
        {
            Input.VibrateHandheld(ms, strength);
        }

        foreach (var pad in Input.GetConnectedJoypads())
        {
            Input.StartJoyVibration(pad, strength * 0.6f, strength, ms / 1000f);
        }
    }
}
