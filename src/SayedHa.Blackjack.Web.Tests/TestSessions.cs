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
using SayedHa.Blackjack.Shared.Play;

namespace SayedHa.Blackjack.Web.Tests;

/// <summary>
/// Sessions with a fixed deck, and a way to wait for the session to reach a phase.
/// </summary>
internal static class TestSessions {
    public static Card C(CardNumber number, CardSuit suit = CardSuit.Spade) => new() { Number = number, Suit = suit };

    /// <summary>
    /// GameFactory burns the first card; then player 10 + 6 = 16, dealer 10 + 7 = 17, and a 5
    /// for the player's first hit, which makes 21. Then cards for a second round.
    /// </summary>
    public static List<Card> SixteenAgainstSeventeen() => new() {
        C(CardNumber.Two),
        C(CardNumber.Ten), C(CardNumber.Six, CardSuit.Club),
        C(CardNumber.Ten, CardSuit.Heart), C(CardNumber.Seven, CardSuit.Diamond),
        C(CardNumber.Five, CardSuit.Club),
        C(CardNumber.Nine), C(CardNumber.Nine, CardSuit.Club), C(CardNumber.Ten, CardSuit.Club), C(CardNumber.Eight),
        C(CardNumber.Four), C(CardNumber.Three), C(CardNumber.Two, CardSuit.Heart),
    };

    public static BlackjackSession Create(List<Card> deck, int initialBankroll = 1000, bool enableHints = false) =>
        new(new TableSettings(NumberOfDecks: 1, initialBankroll, enableHints), participantFactory => new GameFactory().CreateNewGame(
            new CardDeckFactory().CreateCardDeck(deck, 1),
            1,
            participantFactory,
            participantFactory.OpponentPlayStrategy,
            BlackjackSettings.GetBlackjackSettings().ShuffleThresholdPercent));

    /// <summary>Waits until the session is in <paramref name="phase"/>.</summary>
    public static async Task WaitForPhaseAsync(this BlackjackSession session, TablePhase phase) {
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Check() {
            var ready = phase switch {
                TablePhase.Betting => session.AvailableBets.Count > 0,
                TablePhase.PlayerTurn => session.AvailableActions.Count > 0,
                _ => true,
            };
            if (session.Phase == phase && ready) {
                reached.TrySetResult();
            }
            if (session.Error is not null) {
                reached.TrySetException(session.Error);
            }
        }
        session.Changed += Check;
        try {
            Check();
            await reached.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        }
        finally {
            session.Changed -= Check;
        }
    }
}
