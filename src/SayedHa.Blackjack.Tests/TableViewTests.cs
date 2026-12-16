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
using SayedHa.Blackjack.Cli.Play;
using SayedHa.Blackjack.Shared;
using SayedHa.Blackjack.Shared.Play;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using static SayedHa.Blackjack.Tests.TestSupport.PlayTestSupport;

namespace SayedHa.Blackjack.Tests {
    public class TableViewTests {
        private static Hand HandOf(float bet, params Card[] cards) {
            var hand = new Hand(bet, NullLogger.Instance);
            foreach (var card in cards) {
                hand.ReceiveCard(card);
            }
            return hand;
        }

        [Theory]
        [InlineData(HandResult.OpponentWon, 25f, "Won +$25")]
        [InlineData(HandResult.DealerWon, -25f, "Lost -$25")]
        [InlineData(HandResult.Push, 0f, "Push $0")]
        [InlineData(HandResult.InPlay, null, "")]
        public void Test_ResultText_SignsTheAmount(HandResult result, float? betResult, string expected) {
            var hand = HandOf(25, C(CardNumber.Ten), C(CardNumber.Eight));
            if (betResult is float amount) {
                hand.SetHandResult(result, amount);
            }

            Assert.Equal(expected, TableView.ResultText(hand));
        }

        [Fact]
        public void Test_ResultMarkup_WinIsGreen_LossIsRed_PushHasNoColour() {
            var won = HandOf(25, C(CardNumber.Ten), C(CardNumber.Eight));
            won.SetHandResult(HandResult.OpponentWon, 25);
            var lost = HandOf(25, C(CardNumber.Ten), C(CardNumber.Eight));
            lost.SetHandResult(HandResult.DealerWon, -25);
            var push = HandOf(25, C(CardNumber.Ten), C(CardNumber.Eight));
            push.SetHandResult(HandResult.Push, 0);

            Assert.Equal("[green]Won +$25[/]", TableView.ResultMarkup(won));
            Assert.Equal("[red]Lost -$25[/]", TableView.ResultMarkup(lost));
            Assert.Equal("Push $0", TableView.ResultMarkup(push));
        }

        [Fact]
        public void Test_ResultText_Blackjack() {
            var hand = HandOf(25, C(CardNumber.Ace), C(CardNumber.King));
            hand.SetHandResult(HandResult.OpponentWon, 37.5f);

            Assert.Equal("Blackjack +$38", TableView.ResultText(hand));
        }

        public static IEnumerable<object[]> ScoreCases() {
            yield return new object[] { new[] { C(CardNumber.Ten), C(CardNumber.Seven) }, "17" };
            yield return new object[] { new[] { C(CardNumber.Ace), C(CardNumber.Six) }, "Soft 17" };
            yield return new object[] { new[] { C(CardNumber.Ace), C(CardNumber.Six), C(CardNumber.Ten) }, "17" };
            yield return new object[] { new[] { C(CardNumber.Ace), C(CardNumber.Ace), C(CardNumber.Five) }, "Soft 17" };
            yield return new object[] { new[] { C(CardNumber.Ace), C(CardNumber.Queen) }, "Blackjack" };
            yield return new object[] { new[] { C(CardNumber.Ace), C(CardNumber.Five), C(CardNumber.Five) }, "21" };
            yield return new object[] { new[] { C(CardNumber.Ten), C(CardNumber.Six), C(CardNumber.Eight) }, "Bust 24" };
        }

        [Theory]
        [MemberData(nameof(ScoreCases))]
        public void Test_ScoreText(Card[] cards, string expected) {
            Assert.Equal(expected, TableView.ScoreText(HandOf(5, cards)));
        }

        [Fact]
        public void Test_ScoreText_HiddenHoleCard() {
            Assert.Equal("?", TableView.ScoreText(HandOf(0, C(CardNumber.Ten), C(CardNumber.Seven)), hideFirstCard: true));
        }

        [Fact]
        public void Test_CardMarkup_RedSuitsAreRed() {
            Assert.Equal("[[ [red]10♥[/] ]]", TableView.CardMarkup(C(CardNumber.Ten, CardSuit.Heart)));
            Assert.Equal("[[ Q♠ ]]", TableView.CardMarkup(C(CardNumber.Queen, CardSuit.Spade)));
        }

        [Theory]
        [InlineData(new[] { CardNumber.Ace, CardNumber.Six }, true)]
        [InlineData(new[] { CardNumber.Ace, CardNumber.Six, CardNumber.Ten }, false)]
        [InlineData(new[] { CardNumber.Ten, CardNumber.Seven }, false)]
        [InlineData(new[] { CardNumber.Ace, CardNumber.Ace }, true)]
        [InlineData(new[] { CardNumber.Ace, CardNumber.King }, true)]
        public void Test_Hand_IsSoft(CardNumber[] numbers, bool expected) {
            Assert.Equal(expected, HandOf(5, numbers.Select(n => C(n)).ToArray()).IsSoft());
        }
    }
}
