// This file is part of SayedHa.Blackjack.
//
// SayedHa.Blackjack is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// SayedHa.Blackjack is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
//
// You should have received a copy of the GNU Affero General Public License
// along with SayedHa.Blackjack.  If not, see <https://www.gnu.org/licenses/>.
namespace SayedHa.Blackjack.Shared.Play;

/// <summary>
/// The numbers in the session summary, counted over every hand of the session.
/// </summary>
/// <param name="InitialBankroll">The bankroll when the session started.</param>
public sealed record SessionSummary(
    float InitialBankroll,
    float FinalBankroll,
    int HandsPlayed,
    int HandsWon,
    int HandsLost,
    int HandsPushed,
    float AverageBet,
    int WrongActions,
    IReadOnlyList<KeyValuePair<string, int>> WrongActionsByGuidance) {

    public float Difference => FinalBankroll - InitialBankroll;

    /// <summary>
    /// The money won, or lost when negative, over every hand. It differs from <see cref="Difference"/>
    /// when the bankroll was reset during the session.
    /// </summary>
    public float NetWinnings { get; init; }
    public int Blackjacks { get; init; }
    public int BankrollResets { get; init; }
    /// <summary>The number of moves the player chose.</summary>
    public int Decisions { get; init; }
    /// <summary>The moves that matched basic strategy.</summary>
    public int DecisionsMatchingStrategy { get; init; }
    public int HintsRequested { get; init; }

    /// <summary>The share of moves that matched basic strategy, from 0 to 1, or null with no moves.</summary>
    public double? StrategyAccuracy => Decisions > 0 ? (double)DecisionsMatchingStrategy / Decisions : null;

    public static SessionSummary From(BlackjackSession session) {
        var hands = session.Player.GetAllHands().ToList();
        var wrongActions = session.Report.WrongNextActionAndCount
            .OrderByDescending(item => item.Value)
            .ToList();
        return new SessionSummary(
            session.StartingBankroll,
            session.Bankroll.DollarsRemaining,
            hands.Count,
            hands.Count(h => h.HandResult == HandResult.OpponentWon),
            hands.Count(h => h.HandResult == HandResult.DealerWon),
            hands.Count(h => h.HandResult == HandResult.Push),
            hands.Count > 0 ? hands.Average(h => h.Bet) : 0,
            wrongActions.Sum(item => item.Value),
            wrongActions) {
            NetWinnings = hands.Sum(h => h.BetResult ?? 0),
            Blackjacks = hands.Count(h => h.DealtCards.Count == 2 && h.DoesHandHaveBlackjack()),
            BankrollResets = session.BankrollResets,
            Decisions = session.Decisions,
            DecisionsMatchingStrategy = session.DecisionsMatchingStrategy,
            HintsRequested = session.HintsRequested,
        };
    }
}
