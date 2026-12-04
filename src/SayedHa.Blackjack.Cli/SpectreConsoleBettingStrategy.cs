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
using SayedHa.Blackjack.Shared.Betting;
using Spectre.Console;

namespace SayedHa.Blackjack.Cli {
    public class SpectreConsoleBettingStrategy : BettingStrategy {
        public SpectreConsoleBettingStrategy(Bankroll bankroll) : base(bankroll) {
        }

        public override int GetNextBetAmount(Game game) {
            var betAmountPrompt = new SelectionPrompt<int>()
                .Title("Bet amount?")
                .AddChoices(GetAvailableBetAmounts());
            betAmountPrompt.Converter = amount => amount.ToString("C0");
            return AnsiConsole.Prompt(betAmountPrompt);
        }
        private int[] GetAvailableBetAmounts() => BetAmounts.GetAvailableBetAmounts(Bankroll.DollarsRemaining);
    }
}
