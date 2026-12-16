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
using System.Diagnostics;
using System.Text;

namespace SayedHa.Blackjack.Shared {
    public class DealerHand : Hand {
        public DealerHand(ILogger logger) : base(0, logger) {

        }

        public Card? DealersVisibleCard {
            get => DealtCards != null && DealtCards.Count >= 2 ? DealtCards[1] : null;
        }
        public Card? DealersHiddenCard {
            get => DealtCards != null && DealtCards.Count >= 1 ? DealtCards[0] : null;
        }
    }
    public class Hand {
        private ILogger _logger = NullLogger.Instance;
        public Hand(float bet, ILogger logger, float? betResult = null) {
            Debug.Assert(bet >= 0);
            Bet = bet;
            _logger = logger ?? NullLogger.Instance;
            if(betResult is not null) {
                BetResult = betResult;
            }
        }

        // TODO: Still not sure if this property is needed, let's see.
        public HandStatus Status { get; protected internal set; } = HandStatus.InPlay;
        public HandResult HandResult { get; protected internal set; } = HandResult.InPlay;

        public float Bet { get; set; }
        /// <summary>
        /// The amount won or lost in this hand. Negative for amounts paid to the dealer
        /// and positive amounts for hands that have won.
        /// </summary>
        public float? BetResult { get; set; }

        private List<Card> _dealtCards = new List<Card>();
        public List<Card> DealtCards {
            get {
                return _dealtCards;
            }
            internal set {
                _dealtCards = value;
                _scoreCached = ComputeScore();
            }
        }
        protected int _scoreCached;

        /// <summary>
        /// Adds the card to the DealtCards
        /// </summary>
        /// <returns>Returns the card that was passed in</returns>
        public Card ReceiveCard(Card card) {
            Debug.Assert(card != null);
            DealtCards.Add(card);
            _scoreCacheBusted = true;
            // TODO:Perf This call is taking up a lot of CPU time
            //_scoreCached = ComputeScore();

            return card;
        }
        public (Card card1, Card card2) ReceiveCards(Card card1, Card card2) {
            Debug.Assert(card1 is not null);
            Debug.Assert(card2 is not null);

            DealtCards.Add(card1);
            DealtCards.Add(card2);
            _scoreCacheBusted = true;
            // _scoreCached = ComputeScore();
            return (card1, card2);
        }

        //public int GetScore() {
        //    return _scoreCached;
        //}

        public int GetScore() => _scoreCacheBusted switch {
            false => _scoreCached,
            true  => ComputeScore()
        };

        /// <summary>
        /// Call this mehtod at the end of the game to indicate if the hand was a win/loss
        /// </summary>
        /// <param name="result"></param>
        public void SetHandResult(HandResult result, float betResult) {
            HandResult = result;
            BetResult = betResult;
        }
        /// <summary>
        /// Call this method when no other actions can be taken on the Hand.
        /// The most common case that this is used is when a hand has been completed
        /// and the dealer moves on to play the next hand.
        /// For example, after a double down is executed, this should be called
        /// to prevent any other actions on this hand.
        /// </summary>
        public void MarkHandAsClosed() {
            Status = HandStatus.Closed;
        }

        protected internal bool _scoreCacheBusted = true;
        /// <summary>
        /// Returns the score for the DealtCards
        /// Note: this assumes that only the Ace card has multiple values, if that ever changes
        /// this method must be updated.
        /// </summary>
        /// <returns>numeric score of DealtCards</returns>
        public int ComputeScore() {
            if(DealtCards?.Count == 0) return 0;

            // count every ace as 1, then let as many aces count as 11 as fit under the max score
            int lowTotal = 0;
            int numAces = 0;
            foreach (var card in DealtCards!) {
                if (card.Number == CardNumber.Ace) {
                    numAces++;
                    lowTotal += 1;
                }
                else {
                    lowTotal += card.Number.GetValues()[0];
                }
            }
            var bestScore = GetBestScore(lowTotal, numAces);

            _scoreCached = bestScore;
            _scoreCacheBusted = false;

            return bestScore;
        }

        /// <summary>
        /// The best score of a hand: the highest total at or under the max score, or the lowest total when every
        /// total is over. Each ace counted as 11 instead of 1 adds 10.
        /// </summary>
        /// <param name="lowTotal">The total with every ace counted as 1.</param>
        /// <param name="numAces">The number of aces in the hand.</param>
        internal static int GetBestScore(int lowTotal, int numAces) {
            int acesAsEleven = Math.Max(0, (BlackjackSettings.GetBlackjackSettings().MaxScore - lowTotal) / 10);
            return lowTotal + 10 * Math.Min(numAces, acesAsEleven);
        }

        /// <summary>
        /// True when the score counts an ace as 11, such as Soft 17 for an ace and a six.
        /// </summary>
        public bool IsSoft() {
            int lowTotal = 0;
            int numAces = 0;
            foreach (var card in DealtCards) {
                if (card.Number == CardNumber.Ace) {
                    numAces++;
                    lowTotal += 1;
                }
                else {
                    lowTotal += card.Number.GetValues()[0];
                }
            }
            return numAces > 0 && GetBestScore(lowTotal, numAces) != lowTotal;
        }

        public IList<HandAction> GetValidActions(int dollarsRemaining) {
            var actions = (this.Status, this.GetScore(), this.DealtCards.Count) switch {
                (HandStatus.Closed, _, _) => new List<HandAction>() { HandAction.Stand },
                (_, >= 21, _) => new List<HandAction>() { HandAction.Stand },
                (HandStatus.InPlay, < 21, <= 2) => new List<HandAction> { HandAction.Stand, HandAction.Hit, HandAction.Double, HandAction.Split },
                (HandStatus.InPlay, < 21, > 2) => new List<HandAction> { HandAction.Stand, HandAction.Hit },
                _ => throw new NotImplementedException()
            };

            // filter out the double down or split if the DollarsRemaining don't allow it
            if (dollarsRemaining < (int)Math.Floor(Bet)*2 &&
                actions.Contains(HandAction.Double)) {
                actions.Remove(HandAction.Double);
            }
            if (dollarsRemaining < (int)Math.Floor(Bet) * 2 &&
                actions.Contains(HandAction.Split)) {
                actions.Remove(HandAction.Split);
            }
            if(actions.Contains(HandAction.Split) && 
                (DealtCards.Count != 2 || DealtCards[0].Number != DealtCards[1].Number)) {
                actions.Remove(HandAction.Split);
            }

            return actions;
        }

        public bool DoesHandHaveBlackjack() => (DealtCards[0].Number, DealtCards[1].Number) switch {
            (CardNumber.Ace, CardNumber.Ten) => true,
            (CardNumber.Ace, CardNumber.Jack) => true,
            (CardNumber.Ace, CardNumber.Queen) => true,
            (CardNumber.Ace, CardNumber.King) => true,
            (CardNumber.Ten, CardNumber.Ace) => true,
            (CardNumber.Jack, CardNumber.Ace) => true,
            (CardNumber.Queen, CardNumber.Ace) => true,
            (CardNumber.King, CardNumber.Ace) => true,
            _ => false
        };
        /// <summary>
        /// The dealer has blackjack with an ace and a ten-value card, in either order: the dealer
        /// checks the hidden card when the visible card is an ace or a ten-value card.
        /// </summary>
        public bool DoesDealerHaveBlackjack() => DoesHandHaveBlackjack();
        public override string ToString() {
            var sb = new StringBuilder();
            sb.Append("[");
            for(var i = 0; i < DealtCards.Count; i++) {
                sb.Append(DealtCards[i]);
                if (i < DealtCards.Count - 1) {
                    sb.Append(",");
                }
            }
            sb.Append(']');
            sb.Append($" Score={GetScore()}. Result={HandResult}");
            
            return sb.ToString().Trim();
        }
        public string ToString(bool hideFirstCard=true, bool useSymbols=true,bool includeScore = false,bool includeBrackets = false, bool includeResult = false) {
            var sb = new StringBuilder();
            if (includeBrackets) {
                sb.Append("[");
            }            
            for (var i = 0; i < DealtCards.Count; i++) {
                if(hideFirstCard && i == 0) {
                    sb.Append("??");
                }
                else {
                    sb.Append(DealtCards[i].ToString(useSymbols));
                }
                
                if (i < DealtCards.Count - 1) {
                    sb.Append(",");
                }
            }
            if (includeBrackets) {
                sb.Append(']');
            }
            if (includeScore) {
                if (hideFirstCard) {
                    sb.Append($" Score=??");
                }
                else {
                    sb.Append($" Score={GetScore()}");
                }
            }
            if (includeResult) {
                sb.Append($" Result={HandResult}");
            }

            return sb.ToString().Trim();
        }
    }
    public enum HandResult {
        InPlay,
        DealerWon,
        OpponentWon,
        Push
    }
    public enum HandStatus {
        InPlay,
        // Closed hand is one that cannot take any more actions. For example after a Double down has been executed,
        // no more actions can be taken on that hand.
        // It doesn't mean that it's a lost hand.
        Closed
    }
}
