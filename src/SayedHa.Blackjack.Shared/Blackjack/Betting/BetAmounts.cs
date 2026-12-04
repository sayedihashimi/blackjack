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

namespace SayedHa.Blackjack.Shared.Betting {
    /// <summary>
    /// The bets a person can choose from when they play, based on how much money they have left.
    /// </summary>
    public static class BetAmounts {
        /// <summary>
        /// The smallest regular bet. With less than this left, the only bet is what remains.
        /// </summary>
        public const int MinimumBet = 5;

        public static int[] GetAvailableBetAmounts(float dollarsRemaining) => dollarsRemaining switch {
            >= 50000 => new[] { 5, 10, 25, 50, 75, 100, 250, 500, 1000, 2500, 5000, 10000, 20000, 50000 },
            >= 20000 => new[] { 5, 10, 25, 50, 75, 100, 250, 500, 1000, 2500, 5000, 10000, 20000 },
            >= 10000 => new[] { 5, 10, 25, 50, 75, 100, 250, 500, 1000, 2500, 5000, 10000 },
            >= 5000 => new[] { 5, 10, 25, 50, 75, 100, 250, 500, 1000, 2500, 5000 },
            >= 2500 => new[] { 5, 10, 25, 50, 75, 100, 250, 500, 1000, 2500 },
            >= 1000 => new[] { 5, 10, 25, 50, 75, 100, 250, 500, 1000 },
            >= 500 => new[] { 5, 10, 25, 50, 75, 100, 250, 500 },
            >= 250 => new[] { 5, 10, 25, 50, 100, 250, },
            >= 100 => new[] { 5, 10, 25, 50, 75, 100 },
            >= 75 => new[] { 5, 10, 25, 50, 75 },
            >= 50 => new[] { 5, 10, 25, 50 },
            >= 25 => new[] { 5, 10, 25 },
            >= 10 => new[] { 5, 10 },
            >= 5 => new[] { 5 },
            > 0 => new[] { (int)Math.Floor(dollarsRemaining) },
            _ => new int[] { }
        };
    }
}
