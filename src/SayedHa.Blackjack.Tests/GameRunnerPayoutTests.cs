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
using SayedHa.Blackjack.Tests.TestSupport;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using static SayedHa.Blackjack.Tests.TestSupport.ScriptedGame;

namespace SayedHa.Blackjack.Tests {
    /// <summary>
    /// Checks how much the player's bankroll changes for each way a round can end.
    /// </summary>
    public class GameRunnerPayoutTests {
        private const int Bet = 25;

        private static async Task<(Game game, Bankroll bankroll)> PlayAsync(List<Card> deck, params HandAction[] actions) {
            var (game, bankroll) = Create(deck, new ScriptedPlayer(actions), Bet);
            await new GameRunner(NullLogger.Instance).PlayGameAsync(game, TestContext.Current.CancellationToken);
            return (game, bankroll);
        }

        [Fact]
        public async Task Test_Bust_LosesTheBet() {
            // player 10 + 6, dealer 10 + 7, player hits a K and busts with 26
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Ten), C(CardNumber.Six), C(CardNumber.Ten), C(CardNumber.Seven), C(CardNumber.King),
            }, HandAction.Hit);

            var hand = game.Opponents[0].Hands.Single();
            Assert.Equal(26, hand.GetScore());
            Assert.Equal(HandResult.DealerWon, hand.HandResult);
            Assert.Equal(-Bet, hand.BetResult);
            Assert.Equal(1000 - Bet, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_SplitWithOneBust_WinsOneAndLosesOne() {
            // player 8 + 8, dealer 10 + 7; split: first hand gets a 10 (18), second a 5 (13),
            // the first hand stands, the second hits a K and busts with 23
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Eight), C(CardNumber.Eight, CardSuit.Club), C(CardNumber.Ten), C(CardNumber.Seven),
                C(CardNumber.Ten, CardSuit.Club), C(CardNumber.Five), C(CardNumber.King),
            }, HandAction.Split, HandAction.Stand, HandAction.Hit);

            var hands = game.Opponents[0].Hands;
            Assert.Equal(2, hands.Count);
            Assert.Equal(18, hands[0].GetScore());
            Assert.Equal(HandResult.OpponentWon, hands[0].HandResult);
            Assert.Equal(23, hands[1].GetScore());
            Assert.Equal(HandResult.DealerWon, hands[1].HandResult);
            Assert.Equal(-Bet, hands[1].BetResult);
            Assert.Equal(1000, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_StandAndWin_WinsTheBet() {
            // player 10 + 9 = 19 stands, dealer 10 + 7 = 17
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Ten), C(CardNumber.Nine), C(CardNumber.Ten), C(CardNumber.Seven),
            }, HandAction.Stand);

            Assert.Equal(HandResult.OpponentWon, game.Opponents[0].Hands[0].HandResult);
            Assert.Equal(1000 + Bet, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_StandAndLose_LosesTheBet() {
            // player 10 + 6 = 16 stands, dealer 10 + 7 = 17
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Ten), C(CardNumber.Six), C(CardNumber.Ten), C(CardNumber.Seven),
            }, HandAction.Stand);

            Assert.Equal(HandResult.DealerWon, game.Opponents[0].Hands[0].HandResult);
            Assert.Equal(1000 - Bet, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_Push_KeepsTheBet() {
            // player 10 + 7 = 17 stands, dealer 10 + 7 = 17
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Ten), C(CardNumber.Seven), C(CardNumber.Ten, CardSuit.Club), C(CardNumber.Seven, CardSuit.Club),
            }, HandAction.Stand);

            Assert.Equal(HandResult.Push, game.Opponents[0].Hands[0].HandResult);
            Assert.Equal(1000, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_DealerBusts_PlayerWins() {
            // player 10 + 2 = 12 stands, dealer 10 + 6 = 16 hits a K and busts
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Ten), C(CardNumber.Two, CardSuit.Club), C(CardNumber.Ten, CardSuit.Club), C(CardNumber.Six), C(CardNumber.King),
            }, HandAction.Stand);

            Assert.True(game.Dealer.Hands[0].GetScore() > 21);
            Assert.Equal(HandResult.OpponentWon, game.Opponents[0].Hands[0].HandResult);
            Assert.Equal(1000 + Bet, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_Double_DoublesTheBet() {
            // player 6 + 5 = 11 doubles and gets a 10 (21), dealer 10 + 7 = 17
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Six), C(CardNumber.Five), C(CardNumber.Ten), C(CardNumber.Seven), C(CardNumber.Ten, CardSuit.Club),
            }, HandAction.Double);

            var hand = game.Opponents[0].Hands[0];
            Assert.Equal(2 * Bet, hand.Bet);
            Assert.Equal(HandResult.OpponentWon, hand.HandResult);
            Assert.Equal(1000 + 2 * Bet, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_PlayerBlackjack_PaysThreeToTwo() {
            // player A + K, dealer 10 + 7
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Ace), C(CardNumber.King), C(CardNumber.Ten), C(CardNumber.Seven),
            });

            Assert.Equal(HandResult.OpponentWon, game.Opponents[0].Hands[0].HandResult);
            Assert.Equal(1000 + Bet * BlackjackSettings.GetBlackjackSettings().BlackjackPayoutMultplier, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_DealerBlackjack_LosesTheBet() {
            // player 10 + 9, dealer K face down and A face up
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Ten), C(CardNumber.Nine), C(CardNumber.King), C(CardNumber.Ace),
            });

            Assert.Equal(HandResult.DealerWon, game.Opponents[0].Hands[0].HandResult);
            Assert.Equal(1000 - Bet, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_DealerBlackjackWithTenShowing_EndsTheRoundBeforeThePlayerActs() {
            // player 10 + 6, dealer A face down and K face up; no scripted actions, so the
            // test fails if the player is asked to act
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Ten), C(CardNumber.Six), C(CardNumber.Ace), C(CardNumber.King),
            });

            var hand = game.Opponents[0].Hands.Single();
            Assert.Equal(2, hand.DealtCards.Count);
            Assert.Equal(HandResult.DealerWon, hand.HandResult);
            Assert.Equal(1000 - Bet, bankroll.DollarsRemaining);
        }

        [Fact]
        public async Task Test_PlayerBlackjackAgainstDealerBlackjackWithTenShowing_Pushes() {
            // player A + K, dealer A face down and 10 face up
            var (game, bankroll) = await PlayAsync(new() {
                C(CardNumber.Two), C(CardNumber.Ace), C(CardNumber.King), C(CardNumber.Ace, CardSuit.Club), C(CardNumber.Ten),
            });

            Assert.Equal(HandResult.Push, game.Opponents[0].Hands[0].HandResult);
            Assert.Equal(1000, bankroll.DollarsRemaining);
        }
    }
}
