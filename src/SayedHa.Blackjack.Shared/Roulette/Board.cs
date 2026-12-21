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
    public class Board {
        public List<GameCell>? Cells { get; set; }

        /// <summary>
        /// The red numbers on a real roulette wheel; the other numbers from 1 to 36 are black.
        /// </summary>
        public static readonly IReadOnlySet<int> RedNumbers = new HashSet<int> {
            1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36
        };

        public static Board BuildBoard(GameSettings settings) {
            var factory = new GameCell.GameCellFactory();
            var cells = new List<GameCell>();
            // build a list of GameCells for 1 - 36 with the colors of a real wheel, then add special cells
            for (int i = 1; i <= 36; i++) {
                cells.Add(factory.NewCell(i, RedNumbers.Contains(i) ? GameCellColor.Red : GameCellColor.Black));
            }

            // add special cells as specified in settings
            if (settings?.SpecialCells?.Length > 0) {
                int currentValue = 37;
                foreach (var special in settings.SpecialCells) {
                    cells.Add(factory.NewCell(currentValue++, special, GameCellColor.Green));
                }
            }

            return new Board { Cells = cells };
        }
    }
}
