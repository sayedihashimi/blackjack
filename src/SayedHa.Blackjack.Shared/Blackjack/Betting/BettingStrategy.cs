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

namespace SayedHa.Blackjack.Shared.Betting {
    public abstract class BettingStrategy {
        protected BettingStrategy(Bankroll bankroll) {
            Bankroll = bankroll;
        }
        public Bankroll Bankroll { get; protected set; }

        public abstract int GetNextBetAmount(Game game);

        /// <summary>
        /// The bet the game uses. By default it returns GetNextBetAmount right away; a strategy
        /// that waits for input, such as a click in a web page, overrides this.
        /// </summary>
        public virtual ValueTask<int> GetNextBetAmountAsync(Game game, CancellationToken cancellationToken = default) =>
            new(GetNextBetAmount(game));

        public static BettingStrategy CreateNewDefaultBettingStrategy(ILogger logger) {
            return CreateNewDefaultBettingStrategy(Bankroll.CreateNewDefaultBankroll(logger));
        }
        public static BettingStrategy CreateNewDefaultBettingStrategy(Bankroll bankroll) {
            return BlackjackSettings.GetBlackjackSettings().CreateBettingStrategy(bankroll);
        }
    }
}
