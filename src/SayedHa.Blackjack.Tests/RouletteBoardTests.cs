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
using SayedHa.Blackjack.Shared.Roulette;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace SayedHa.Blackjack.Tests {
    public class RouletteBoardTests {
        [Fact]
        public void CreateBoard_Default() {
            var board = Board.BuildBoard(new GameSettings());

            Assert.NotNull(board);
            Assert.NotNull(board.Cells);
            Assert.Equal(38, board.Cells!.Count);
            // 1 is red
            Assert.Equal(GameCellColor.Red, board.Cells[0].Color);
            // 2 is black
            Assert.Equal(GameCellColor.Black, board.Cells[1].Color);
            // 3 is red
            Assert.Equal(GameCellColor.Red, board.Cells[2].Color);
            // last two are green
            Assert.Equal(GameCellColor.Green, board.Cells[^1].Color);
            Assert.Equal(GameCellColor.Green, board.Cells[^2].Color);
        }

        [Fact]
        public void CreateBoard_UsesTheColorsOfARealWheel() {
            var board = Board.BuildBoard(new GameSettings());
            int[] red = { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };

            foreach (var cell in board.Cells!.Where(c => c.Value <= 36)) {
                var expected = red.Contains(cell.Value) ? GameCellColor.Red : GameCellColor.Black;
                Assert.True(expected == cell.Color, $"{cell.Value} should be {expected}");
            }
            Assert.Equal(18, board.Cells!.Count(c => c.Color == GameCellColor.Red));
            Assert.Equal(18, board.Cells!.Count(c => c.Color == GameCellColor.Black));
            // on a real wheel 11 is black and 12 is red; a board that alternates colors has them the other way round
            Assert.Equal(GameCellColor.Black, board.Cells!.Single(c => c.Value == 11).Color);
            Assert.Equal(GameCellColor.Red, board.Cells!.Single(c => c.Value == 12).Color);
        }

        [Fact]
        public void CreateBoard_European() {
            var settings = new GameSettings();
            settings.SetRouletteType(RouletteType.European);

            var board = Board.BuildBoard(settings);

            Assert.Equal(37, board.Cells!.Count);
            Assert.Equal("0", board.Cells!.Single(c => c.Color == GameCellColor.Green).Text);
            Assert.Equal(35, settings.GetGreenPayoutMultiplier());
            Assert.Equal(17, new GameSettings().GetGreenPayoutMultiplier());
        }

        [Fact]
        public void GameCell_GroupMaskMatchesGroups() {
            var board = Board.BuildBoard(new GameSettings());

            foreach (var cell in board.Cells!) {
                foreach (GameCellGroup group in Enum.GetValues<GameCellGroup>()) {
                    Assert.Equal(cell.CellGroups.Contains(group), cell.IsInGroup(group));
                }
            }
        }
    }
}
