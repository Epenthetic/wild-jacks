using WildJacks.Core.Rules;

namespace WildJacks.Core.AI;

/// <summary>A computer player. Agents use the same actions as humans and only see what <see cref="Round"/> exposes.</summary>
public interface IAgent
{
    /// <summary>Called when it's <paramref name="player"/>'s move (they are <see cref="Round.CurrentPlayer"/> and the round is in play).</summary>
    PlayerAction ChooseAction(Round round, int player);

    /// <summary>Called at any moment, in or out of turn. Return an announcement or callout, or null to do nothing.</summary>
    PlayerAction? React(Round round, int player);
}
