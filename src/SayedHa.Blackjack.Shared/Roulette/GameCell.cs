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
    public class GameCell {
        private GameCell() { }
        /// <summary>
        /// Numeric value 1 - 36.
        /// Green cells are numbered after 36 (37 for "0", 38 for "00").
        /// </summary>
        public int Value { get; init; }
        public GameCellColor Color { get; init; }
        public string? Text { get; init; }

        public override string ToString() {
            return $"{Text} {Color}";
        }
        private List<GameCellGroup>? _groups;
        public List<GameCellGroup> CellGroups {
            get {
                if (_groups is null) {
                    _groups = GetGroups(this);
                }
                return _groups;
            }
        }

        private int _groupMask = -1;
        /// <summary>
        /// Bit (1 &lt;&lt; (int)group) is set for each group the cell is in.
        /// The factory computes it when the cell is created, so reading it per spin is a field read.
        /// </summary>
        public int GroupMask {
            get {
                if (_groupMask < 0) {
                    int mask = 0;
                    foreach (var group in CellGroups) {
                        mask |= 1 << (int)group;
                    }
                    _groupMask = mask;
                }
                return _groupMask;
            }
        }

        private string? _groupsText;
        /// <summary>
        /// The cell's groups joined with '|'.
        /// </summary>
        public string GroupsText => _groupsText ??= CellGroups.Count > 0 ? string.Join("|", CellGroups) : "(none)";

        public bool IsInGroup(GameCellGroup group) =>
            (GroupMask & (1 << (int)group)) != 0;

        protected List<GameCellGroup> GetGroups(GameCell cell) {
            var result = new List<GameCellGroup>();

            if( cell.Color != GameCellColor.Green && cell.Value != int.MaxValue && cell.Value != int.MinValue) {
                // first twelve
                if (cell.Value >= 1 && cell.Value <= 12)
                    result.Add(GameCellGroup.First12);
                if (cell.Value >= 13 && cell.Value <= 24)
                    result.Add(GameCellGroup.Second12);
                if (cell.Value >= 25 && cell.Value <= 36)
                    result.Add(GameCellGroup.Third12);

                // 1st and 2nd 18
                if (cell.Value >= 1 && cell.Value <= 18)
                    result.Add(GameCellGroup.First18);
                if (cell.Value >= 19 && cell.Value <= 36)
                    result.Add(GameCellGroup.Second18);

                // columns
                switch (cell.Value % 3) {
                    case 1:
                        result.Add(GameCellGroup.FirstColumn);
                        break;
                    case 2:
                        result.Add(GameCellGroup.SecondColumn);
                        break;
                    case 0:
                        result.Add(GameCellGroup.ThirdColumn);
                        break;
                    default: throw new ArgumentOutOfRangeException(cell.Value.ToString());
                }
            }

            // colors
            switch (cell.Color) {
                case GameCellColor.Red:
                    result.Add(GameCellGroup.Red);
                    break;
                case GameCellColor.Black:
                    result.Add(GameCellGroup.Black);
                    break;
                case GameCellColor.Green:
                    result.Add(GameCellGroup.Green);
                    break;
                default: throw new ArgumentOutOfRangeException(cell.Color.ToString());
            }

            return result;
        }

        public override bool Equals(object? obj) {
            return obj is GameCell cell &&
                   Value == cell.Value &&
                   Color == cell.Color &&
                   Text == cell.Text;
        }

        public override int GetHashCode() {
            return HashCode.Combine(Value, Color, Text);
        }

        public class GameCellFactory {
            public GameCell NewCell(int value, GameCellColor color) => Precompute(new GameCell {
                Value = value,
                Text = value.ToString(),
                Color = color
            });
            public GameCell NewCell(int value,string text, GameCellColor color) => Precompute(new GameCell {
                Value = value,
                Text = text,
                Color = color
            });
            private static GameCell Precompute(GameCell cell) {
                _ = cell.GroupMask;
                _ = cell.GroupsText;
                return cell;
            }
        }

    }
    public enum GameCellColor {
        Red,
        Black,
        Green
    }
    public enum GameCellGroup {
        Red,
        Black,
        Green,
        First12,
        Second12,
        Third12,
        First18,
        Second18,
        FirstColumn,
        SecondColumn,
        ThirdColumn
    }
}
