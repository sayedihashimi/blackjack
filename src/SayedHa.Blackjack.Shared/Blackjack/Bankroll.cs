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

namespace SayedHa.Blackjack.Shared {
    public class Bankroll {
        public Bankroll(int initialBankroll, ILogger logger) {
            InitialBankroll = initialBankroll;
            DollarsRemaining = InitialBankroll;
            Logger = logger;
        }
        protected ILogger Logger { get; init; }
        public float DollarsRemaining { 
            get; 
            set; 
        }
        public float InitialBankroll { get; protected set; }
        /// <summary>
        /// Starts over with a new initial bankroll: both the initial bankroll and the money
        /// remaining become <paramref name="initialBankroll"/>.
        /// </summary>
        public void ResetTo(int initialBankroll) {
            InitialBankroll = initialBankroll;
            DollarsRemaining = initialBankroll;
        }
        public static Bankroll CreateNewDefaultBankroll(ILogger logger) {
            return new Bankroll(BlackjackSettings.GetBlackjackSettings().BankrollAmount, logger);
        }
        public List<float> Transactions { get; protected set; }=new List<float>();
        /// <summary>
        /// When false, AddToDollarsRemaining doesn't add to Transactions. Simulations that play millions of games
        /// with a betting strategy that doesn't read Transactions turn it off.
        /// </summary>
        public bool RecordTransactions { get; set; } = true;

        public float AddToDollarsRemaining(float amount, string participantName) {
            // Logger.LogLine($"Bankroll update for '{participantName}': {amount}");
            if (RecordTransactions) {
                Transactions.Add(amount);
            }
            DollarsRemaining += amount;
            return DollarsRemaining;
        }

    }
}
