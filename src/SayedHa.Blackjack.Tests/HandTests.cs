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
using System.Collections.Generic;
using Xunit;

namespace SayedHa.Blackjack.Tests {
    public class HandTests {
        [Fact]
        public void Test_Score_TwoCards_NoAce_NotOver21_1() {
            var hand1 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                        new Card{Number=CardNumber.Nine, Suit=CardSuit.Diamond },
                        new Card{Number=CardNumber.Two, Suit=CardSuit.Heart }
                    }
            };
            Assert.Equal(11, hand1.GetScore());
        }

        [Fact]
        public void Test_Score_TwoCards_NoAce_NotOver21_2() {
            var hand2 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                        new Card{Number=CardNumber.Eight, Suit=CardSuit.Club },
                        new Card{Number=CardNumber.Eight, Suit=CardSuit.Spade }
                    }
            };
            Assert.Equal(16, hand2.GetScore());
        }
        [Fact]
        public void Test_Score_TwoCards_NoAce_NotOver21_3() {
            var hand3 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                        new Card{Number=CardNumber.King, Suit=CardSuit.Diamond },
                        new Card{Number=CardNumber.King, Suit=CardSuit.Heart }
                    }
            };
            Assert.Equal(20, hand3.GetScore());
        }
        [Fact]
        public void Test_Score_TwoCards_NoAce_NotOver21_4() {
            var hand4 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                        new Card{Number=CardNumber.Queen, Suit=CardSuit.Diamond },
                        new Card{Number=CardNumber.Jack, Suit=CardSuit.Heart }
                    }
            };
            Assert.Equal(20, hand4.GetScore());
        }

        [Fact]
        public void Test_Score_ThreeCards_NoAce_21OrOver_1() {
            var hand1 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Nine, Suit=CardSuit.Diamond },
                    new Card{Number=CardNumber.Two, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.King, Suit=CardSuit.Heart }
                }
            };
            Assert.Equal(21, hand1.GetScore());
        }
        [Fact]
        public void Test_Score_ThreeCards_NoAce_21OrOver_2() {
            var hand2 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Eight, Suit=CardSuit.Club },
                    new Card{Number=CardNumber.Eight, Suit=CardSuit.Spade },
                    new Card{Number=CardNumber.Jack, Suit=CardSuit.Heart }
                }
            };
            Assert.Equal(26, hand2.GetScore());
        }

        [Fact]
        public void Test_Score_ThreeCards_NoAce_21OrOver_3() {
            var hand3 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Six, Suit=CardSuit.Diamond },
                    new Card{Number=CardNumber.King, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Five, Suit=CardSuit.Club }
                }
            };
            Assert.Equal(21, hand3.GetScore());
        }

        [Fact]
        public void Test_Score_ThreeCards_NoAce_21OrOver_4() {
            var hand4 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Queen, Suit=CardSuit.Diamond },
                    new Card{Number=CardNumber.Jack, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Ten, Suit=CardSuit.Club }
                }
            };
            Assert.Equal(30, hand4.GetScore());
        }

        [Fact]
        public void Test_Score_WithAce_NotOver21_1() {
            var hand1 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                        new Card{Number=CardNumber.Ace, Suit=CardSuit.Diamond },
                        new Card{Number=CardNumber.King, Suit=CardSuit.Heart }
                    }
            };
            Assert.Equal(21, hand1.GetScore());
        }

        [Fact]
        public void Test_Score_WithAce_NotOver21_2() {
            var hand2 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                        new Card{Number=CardNumber.Two, Suit=CardSuit.Club },
                        new Card{Number=CardNumber.Three, Suit=CardSuit.Spade },
                        new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart }
                    }
            };
            Assert.Equal(16, hand2.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_NotOver21_3() {
            var hand3 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                        new Card{Number=CardNumber.Eight, Suit=CardSuit.Diamond },
                        new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                        new Card{Number=CardNumber.Two, Suit=CardSuit.Club }
                    }
            };
            Assert.Equal(21, hand3.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_NotOver21_4() {
            var hand4 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                        new Card{Number=CardNumber.Queen, Suit=CardSuit.Diamond },
                        new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                        new Card{Number=CardNumber.Ten, Suit=CardSuit.Club }
                    }
            };
            Assert.Equal(21, hand4.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_NotOver21_5() {
            var hand5 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                        new Card{Number=CardNumber.Queen, Suit=CardSuit.Diamond },
                        new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                        new Card{Number=CardNumber.Three, Suit=CardSuit.Club },
                    }
            };
            Assert.Equal(14, hand5.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_NotOver21_6() {
            var hand6 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Heart },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Club },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Spade }
                }
            };
            Assert.Equal(14, hand6.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_NotOver21_7() {
            var hand7 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Three, Suit = CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Spade },
                    new Card{Number=CardNumber.Two, Suit = CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Club },
                    new Card{Number=CardNumber.Two, Suit = CardSuit.Heart },

                }
            };
            Assert.Equal(19, hand7.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_NotOver21_8() {
            var hand8 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Three, Suit = CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Spade },
                    new Card{Number=CardNumber.Two, Suit = CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Club },
                    new Card{Number=CardNumber.Two, Suit = CardSuit.Heart },
                    new Card{Number=CardNumber.Two, Suit = CardSuit.Spade },
                }
            };
            Assert.Equal(21, hand8.GetScore());
        }


        [Fact]
        public void Test_Score_WithAce_Over21_1() {
            var hand1 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Diamond },
                    new Card{Number=CardNumber.King, Suit=CardSuit.Heart }
                }
            };
            Assert.Equal(12, hand1.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_Over21_2() {
            var hand2 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Ten, Suit=CardSuit.Diamond },
                    new Card{Number=CardNumber.Six, Suit=CardSuit.Club },
                    new Card{Number=CardNumber.Eight, Suit=CardSuit.Spade },
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart }
                }
            };
            Assert.Equal(25, hand2.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_Over21_3() {
            var hand3 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Eight, Suit=CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Ten, Suit=CardSuit.Club },
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                }
            };
            Assert.Equal(22, hand3.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_Over21_4() {
            var hand4 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Queen, Suit=CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Ten, Suit=CardSuit.Club },
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                }
            };
            Assert.Equal(22, hand4.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_Over21_5() {
            var hand5 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Jack, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Queen, Suit=CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Three, Suit=CardSuit.Club },
                }
            };
            Assert.Equal(25, hand5.GetScore());
        }
        [Fact]
        public void Test_Score_WithAce_Over21_6() {
            var hand6 = new Hand(5, NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Diamond },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Heart },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Club },
                    new Card{Number=CardNumber.Ace, Suit = CardSuit.Spade },
                    new Card{Number=CardNumber.Queen, Suit=CardSuit.Heart },
                    new Card{Number=CardNumber.Nine, Suit=CardSuit.Heart },
                }
            };
            Assert.Equal(23, hand6.GetScore());
        }

        [Fact]
        public void Test_GetScore_MatchesTheRuleForEveryHandOfUpToFourCards() {
            // the best total is the highest one at or under 21; counting one ace as 11 adds 10
            var cardNumbers = (CardNumber[])System.Enum.GetValues(typeof(CardNumber));
            int checkedHands = 0;
            void Check(List<CardNumber> numbers) {
                int low = 0;
                bool hasAce = false;
                foreach (var number in numbers) {
                    hasAce |= number == CardNumber.Ace;
                    low += number == CardNumber.Ace ? 1 : number.GetValues()[0];
                }
                int expected = hasAce && low + 10 <= 21 ? low + 10 : low;

                var hand = new Hand(5, NullLogger.Instance);
                foreach (var number in numbers) {
                    hand.ReceiveCard(new Card { Number = number, Suit = CardSuit.Club });
                }
                Assert.True(expected == hand.GetScore(), $"{string.Join(",", numbers)}: expected {expected}, got {hand.GetScore()}");
                // asking again (from the cache) gives the same answer
                Assert.Equal(expected, hand.GetScore());
                checkedHands++;
            }
            void Build(List<CardNumber> numbers, int maxCards) {
                if (numbers.Count >= 1) { Check(numbers); }
                if (numbers.Count == maxCards) { return; }
                foreach (var number in cardNumbers) {
                    numbers.Add(number);
                    Build(numbers, maxCards);
                    numbers.RemoveAt(numbers.Count - 1);
                }
            }
            Build(new List<CardNumber>(), 4);
            Assert.True(checkedHands > 20000);
        }

        [Theory]
        [InlineData(CardNumber.Ace, CardNumber.King, true)]
        [InlineData(CardNumber.King, CardNumber.Ace, true)]
        [InlineData(CardNumber.Ace, CardNumber.Ten, true)]
        [InlineData(CardNumber.Jack, CardNumber.Ace, true)]
        [InlineData(CardNumber.Ace, CardNumber.Nine, false)]
        [InlineData(CardNumber.Ten, CardNumber.King, false)]
        public void Test_DoesDealerHaveBlackjack_EitherOrder(CardNumber hidden, CardNumber visible, bool expected) {
            var hand = new DealerHand(NullLogger.Instance) {
                DealtCards = new List<Card> {
                    new Card { Number = hidden, Suit = CardSuit.Spade },
                    new Card { Number = visible, Suit = CardSuit.Heart }
                }
            };
            Assert.Equal(expected, hand.DoesDealerHaveBlackjack());
        }
    }
}
