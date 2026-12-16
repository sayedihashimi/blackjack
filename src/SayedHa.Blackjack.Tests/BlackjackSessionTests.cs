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
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using static SayedHa.Blackjack.Tests.TestSupport.PlayTestSupport;

namespace SayedHa.Blackjack.Tests {
    /// <summary>The parts of BlackjackSession that blackjack play uses and the web page doesn't.</summary>
    public class BlackjackSessionTests {
        [Fact]
        public async Task Test_IsWaitingForInput_TurnsOffOnceTheChoiceIsMade() {
            var session = CreateSession(SixteenAgainstSeventeen());
            _ = session.RunAsync(TestContext.Current.CancellationToken);

            await session.WaitForInputAsync(TablePhase.Betting);
            Assert.True(session.IsWaitingForInput);
            session.PlaceBet(25);
            Assert.False(session.IsWaitingForInput);

            await session.WaitForInputAsync(TablePhase.PlayerTurn);
            session.ChooseAction(HandAction.Stand);
            Assert.False(session.IsWaitingForInput);
            Assert.Empty(session.AvailableActions);

            await session.WaitForInputAsync(TablePhase.RoundOver);
            session.NextRound();
            Assert.False(session.IsWaitingForInput);
        }

        [Theory]
        [InlineData(5, true)]
        [InlineData(35, true)]
        [InlineData(1000, true)]
        [InlineData(7, false)]
        [InlineData(1005, false)]
        [InlineData(0, false)]
        public async Task Test_IsValidBet_AvailableAmountsOrMultiplesOfTheMinimum(int amount, bool expected) {
            var session = CreateSession(SixteenAgainstSeventeen());
            _ = session.RunAsync(TestContext.Current.CancellationToken);
            await session.WaitForInputAsync(TablePhase.Betting);

            Assert.Equal(expected, session.IsValidBet(amount));
        }

        [Fact]
        public async Task Test_GetHint_CountsOncePerMove() {
            var session = CreateSession(SixteenAgainstSeventeen());
            _ = session.RunAsync(TestContext.Current.CancellationToken);
            await session.WaitForInputAsync(TablePhase.Betting);
            Assert.Throws<InvalidOperationException>(() => session.GetHint());
            session.PlaceBet(25);
            await session.WaitForInputAsync(TablePhase.PlayerTurn);

            var hint = session.GetHint();
            session.GetHint();

            Assert.Equal(HandAction.Hit, hint.HandAction);
            Assert.Equal("Hit on 16 when dealer shows 7 or above.", hint.Reason);
            Assert.Equal(1, session.HintsRequested);
        }

        [Fact]
        public async Task Test_Summary_CoversEveryHandOfTheSession() {
            var session = CreateSession(SixteenAgainstSeventeen());
            var run = session.RunAsync(TestContext.Current.CancellationToken);

            // round 1: $10 on 16 against 17, stand and lose
            await session.WaitForInputAsync(TablePhase.Betting);
            session.PlaceBet(10);
            await session.WaitForInputAsync(TablePhase.PlayerTurn);
            session.ChooseAction(HandAction.Stand);
            await session.WaitForInputAsync(TablePhase.RoundOver);
            session.NextRound();

            // round 2: $50 on 5 + 9 = 14 against 9 + 10 = 19 (the 5 wasn't used in round 1), stand and lose
            await session.WaitForInputAsync(TablePhase.Betting);
            session.PlaceBet(50);
            await session.WaitForInputAsync(TablePhase.PlayerTurn);
            session.ChooseAction(HandAction.Stand);
            await session.WaitForInputAsync(TablePhase.RoundOver);
            session.EndSession();
            await run.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

            var summary = SessionSummary.From(session);
            Assert.Equal(2, summary.HandsPlayed);
            Assert.Equal(0, summary.HandsWon);
            Assert.Equal(2, summary.HandsLost);
            Assert.Equal(0, summary.HandsPushed);
            Assert.Equal(30, summary.AverageBet);
            Assert.Equal(-60, summary.NetWinnings);
            Assert.Equal(2, summary.Decisions);
            // basic strategy hits 16 against a 7 and 14 against a 10, so neither stand matched
            Assert.Equal(0, summary.DecisionsMatchingStrategy);
        }

        [Fact]
        public async Task Test_ChangeNumberOfDecks_StartsANewShoe() {
            var session = CreateSession(SixteenAgainstSeventeen());
            _ = session.RunAsync(TestContext.Current.CancellationToken);
            await session.WaitForInputAsync(TablePhase.Betting);
            Assert.Throws<InvalidOperationException>(() => session.ChangeNumberOfDecks(2));
            session.PlaceBet(5);
            await session.WaitForInputAsync(TablePhase.PlayerTurn);
            session.ChooseAction(HandAction.Stand);
            await session.WaitForInputAsync(TablePhase.RoundOver);

            session.ChangeNumberOfDecks(2);

            Assert.Equal(2, session.Settings.NumberOfDecks);
            Assert.Equal(104, session.Game.Cards.GetTotalNumCards());
            // the first card of the new shoe is burned
            Assert.Equal(103, session.Game.Cards.GetNumRemainingCards());
            Assert.Contains("New shoe with 2 decks.", session.Notices);
        }

        [Fact]
        public async Task Test_ChangeInitialBankroll_ResetsTheBankroll() {
            var session = CreateSession(SixteenAgainstSeventeen());
            var run = session.RunAsync(TestContext.Current.CancellationToken);
            await session.WaitForInputAsync(TablePhase.Betting);
            session.PlaceBet(5);
            await session.WaitForInputAsync(TablePhase.PlayerTurn);
            session.ChooseAction(HandAction.Stand);
            await session.WaitForInputAsync(TablePhase.RoundOver);

            session.ChangeInitialBankroll(10000);
            session.EndSession();
            await run.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

            Assert.Equal(10000, session.Bankroll.InitialBankroll);
            Assert.Equal(10000, session.Bankroll.DollarsRemaining);
            var summary = SessionSummary.From(session);
            Assert.Equal(1000, summary.InitialBankroll);
            Assert.Equal(10000, summary.FinalBankroll);
            Assert.Equal(-5, summary.NetWinnings);
            Assert.Equal(1, summary.BankrollResets);
        }

        [Fact]
        public async Task Test_SetHints_AppliesToTheNextMove() {
            var session = CreateSession(SixteenAgainstSeventeen());
            _ = session.RunAsync(TestContext.Current.CancellationToken);
            await session.WaitForInputAsync(TablePhase.Betting);

            session.SetHints(true);
            session.PlaceBet(5);
            await session.WaitForInputAsync(TablePhase.PlayerTurn);
            session.ChooseAction(HandAction.Stand);
            await session.WaitForInputAsync(TablePhase.PlayerTurn);

            Assert.True(session.Settings.EnableHints);
            Assert.NotNull(session.LastWrongAction);
        }

        [Fact]
        public async Task Test_Summary_CountsBlackjacks() {
            var deck = new System.Collections.Generic.List<Shared.Card> {
                C(CardNumber.Two),
                C(CardNumber.Ace), C(CardNumber.King),
                C(CardNumber.Ten), C(CardNumber.Seven),
                C(CardNumber.Four), C(CardNumber.Three), C(CardNumber.Five), C(CardNumber.Five), C(CardNumber.Five),
            };
            var session = CreateSession(deck);
            var run = session.RunAsync(TestContext.Current.CancellationToken);
            await session.WaitForInputAsync(TablePhase.Betting);
            session.PlaceBet(10);
            await session.WaitForInputAsync(TablePhase.RoundOver);
            session.EndSession();
            await run.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

            var summary = SessionSummary.From(session);
            Assert.Equal(1, summary.Blackjacks);
            Assert.Equal(15, summary.NetWinnings);
            Assert.Equal(0, summary.Decisions);
            Assert.Null(summary.StrategyAccuracy);
        }
    }
}
