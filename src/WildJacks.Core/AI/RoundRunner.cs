using WildJacks.Core.Rules;

namespace WildJacks.Core.AI;

/// <summary>Drives a round with agents: gives everyone a chance to react, then lets the current player move. Useful for simulations and tests.</summary>
public static class RoundRunner
{
    /// <summary>One step: reactions first (Lock calls, callouts), then the current player's move, or the clock if the round is in its cooldown.</summary>
    public static void Step(Round round, IReadOnlyDictionary<int, IAgent> agents)
    {
        foreach (var player in round.Players)
        {
            if (round.Result is not null)
            {
                return;
            }

            if (agents.TryGetValue(player, out var agent) && agent.React(round, player) is { } reaction)
            {
                round.Apply(reaction);
            }
        }

        if (round.Result is not null)
        {
            return;
        }

        if (round.Phase == TurnPhase.Cooldown)
        {
            round.Tick(TimeSpan.FromSeconds(1));
            return;
        }

        if (round.Now < round.NextTurnActionAt)
        {
            round.Tick(round.NextTurnActionAt - round.Now);
            return;
        }

        var current = round.CurrentPlayer;
        var action = agents[current].ChooseAction(round, current);
        var result = round.Apply(action);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Agent for player {current} chose an illegal action {action}: {result.Error}");
        }
    }

    /// <summary>Plays the round to the end. Throws if it takes more than <paramref name="maxSteps"/> steps.</summary>
    public static RoundResult PlayOut(Round round, IReadOnlyDictionary<int, IAgent> agents, int maxSteps = 10_000)
    {
        for (var steps = 0; round.Result is null; steps++)
        {
            if (steps >= maxSteps)
            {
                throw new InvalidOperationException("The round didn't finish.");
            }

            Step(round, agents);
        }

        return round.Result;
    }
}
