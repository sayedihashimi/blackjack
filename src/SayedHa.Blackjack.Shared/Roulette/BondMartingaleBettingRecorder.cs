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
    /// Three bets are placed at once:
    ///  1. 70% of bet on 19 - 36 (pays 1:1)
    ///     (variations include any other bet that covers half the numbers)
    ///  2. 25% of bet on 13 - 18, a six line (pays 5:1)
    ///  3. 5% of bet on 0 (or 0 &amp; 00 for American), see <see cref="MartingaleBettingRecorder.GreenPayoutMultiplier"/>
    ///
    /// The bet is split into whole chips: the green and six line parts are rounded down and the
    /// rest goes on 19 - 36, so every chip of the bet is played.
    ///
    /// A spin is a win when it returns more than the whole bet. On an American wheel a hit on
    /// 0/00 returns 90% of the bet, so it is a loss.
    ///
    /// If you lose, double the bet
    /// If you win, go back to the original bet
    /// </summary>
    public sealed class BondMartingaleBettingRecorder : MartingaleBettingRecorder {
        public BondMartingaleBettingRecorder(string outputPath,string? filenamePrefix, int minimumBet, long initialBankroll, bool enableCsvWriter) :
            base(outputPath, filenamePrefix, GameCellColor.Green, minimumBet, initialBankroll, enableCsvWriter) {
            // Note: GameCellColor.Green is not used, GetNetResult is overridden
        }
        public override string GetMethodDisplayName() => "Bond martingale";
        public override string GetMethodCompactName() => "bondmartingale";

        /// <summary>
        /// Splits the bet into the amounts on green, on 13 - 18 and on 19 - 36.
        /// </summary>
        public static (long green, long sixLine, long high) SplitBet(long bet) {
            long green = bet * 5 / 100;
            long sixLine = bet * 25 / 100;
            return (green, sixLine, bet - green - sixLine);
        }

        protected override long GetNetResult(GameCell cell, long bet) {
            var (green, sixLine, high) = SplitBet(bet);
            long returned = cell switch {
                { Color: GameCellColor.Green } => green * (GreenPayoutMultiplier + 1),
                { Value: >= 19 and <= 36 } => high * 2,
                { Value: >= 13 and <= 18 } => sixLine * 6,
                _ => 0
            };
            return returned - bet;
        }
    }
}
