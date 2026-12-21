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
namespace SayedHa.Blackjack.Shared.Roulette {
    /// <summary>
    /// Green betting method:
    /// 1. start with one unit bet on green: the "0 &amp; 00" split on an American wheel (17:1),
    ///    or "0" on a European wheel (35:1). See <see cref="MartingaleBettingRecorder.GreenPayoutMultiplier"/>.
    /// 2. if you lose, increase the bet so that a win at the current payout recoups the losses since the last win
    /// 3. when you win, go back to 1 unit bet
    /// </summary>
    public class GreenMethodRecorder : MartingaleBettingRecorder {
        public GreenMethodRecorder(string outputPath, string? filenamePrefix, int minimumBet, long initialBankroll, bool enableCsvWriter) :
            base(outputPath,filenamePrefix, GameCellColor.Green, minimumBet, initialBankroll,enableCsvWriter) {
        }

        /// <summary>
        /// The bet, in multiples of MinimumBet, that recoups the losses since the last win.
        /// </summary>
        protected long GetRecoupBet() =>
            MinimumBet * (long)Math.Ceiling(Math.Abs(((double)CurrentBankroll - BankrollOnLastWin) / (GreenPayoutMultiplier * (double)MinimumBet)));

        protected override long GetNextBetAmount(WinOrLoss spinResult, long currentBet, long intialBankroll, long currentBankroll) {
            long nextBetAmount = GetRecoupBet();
            return spinResult switch {
                WinOrLoss.Win => MinimumBet,
                WinOrLoss.Loss => nextBetAmount < MaximumBet ? nextBetAmount : MaximumBet,
                _ => throw new ArgumentException(nameof(spinResult))
            };
        }
        public override string GetMethodDisplayName() => "Green only betting method";
        public override string GetMethodCompactName() => "green";

        protected override long GetPayoutForWin(long currentBet) => currentBet * GreenPayoutMultiplier;
    }

    public sealed class GreenAgressiveMethodRecorder : GreenMethodRecorder {
        public GreenAgressiveMethodRecorder(string outputPath,string? filenamePrefix, int minimumBet, long initialBankroll, bool enableCsvWriter) :
            base(outputPath, filenamePrefix, minimumBet, initialBankroll, enableCsvWriter) {
        }

        public override string GetMethodDisplayName() => "Green aggressive only betting method";
        public override string GetMethodCompactName() => "greenagro";

        /// <summary>
        /// For every $1,000 of profit over the initial bankroll, bets grow by one more MinimumBet.
        /// </summary>
        private int GetProfitMultiplier() {
            int multiplier = (int)Math.Floor(((double)CurrentBankroll - InitialBankroll) / 1000);
            return multiplier > 0 ? multiplier : 1;
        }

        protected override long GetNextBetAmount(WinOrLoss spinResult, long currentBet, long intialBankroll, long currentBankroll) {
            var betAmount = spinResult switch {
                // below the initial bankroll, go back to the minimum bet
                WinOrLoss.Win => CurrentBankroll < InitialBankroll ? MinimumBet : MinimumBet * GetProfitMultiplier(),
                WinOrLoss.Loss => GetProfitMultiplier() * GetRecoupBet(),
                _ => throw new ArgumentException(nameof(spinResult))
            };

            return betAmount < MaximumBet ? betAmount : MaximumBet;
        }
    }

}
