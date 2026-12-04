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
using SayedHa.Blackjack.Shared;

namespace SayedHa.Blackjack.Web.Play;

/// <summary>
/// The numbers in the session summary, the same ones blackjack play reports, counted over
/// every hand of the session.
/// </summary>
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

    public static SessionSummary From(BlackjackSession session) {
        var hands = session.Player.GetAllHands().ToList();
        var wrongActions = session.Report.WrongNextActionAndCount
            .OrderByDescending(item => item.Value)
            .ToList();
        return new SessionSummary(
            session.Bankroll.InitialBankroll,
            session.Bankroll.DollarsRemaining,
            hands.Count,
            hands.Count(h => h.HandResult == HandResult.OpponentWon),
            hands.Count(h => h.HandResult == HandResult.DealerWon),
            hands.Count(h => h.HandResult == HandResult.Push),
            hands.Count > 0 ? hands.Average(h => h.Bet) : 0,
            wrongActions.Sum(item => item.Value),
            wrongActions);
    }
}
