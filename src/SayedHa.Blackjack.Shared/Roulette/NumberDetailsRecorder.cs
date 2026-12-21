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
    /// This will keep track of individual numbers.
    ///
    /// Only the cell that was hit is updated on each spin. The number of spins since a cell was
    /// last hit is worked out from the spin it was last hit on, see <see cref="UpdateSpinsSinceLastHit"/>.
    /// </summary>
    public sealed class NumberDetailsRecorder : GameRecorderBase,IGameRollupRecorder, IConsoleSummaryGameRecorder {
        public NumberDetailsRecorder(GameSettings gameSettings,string outputPath) {
            OutputPath = outputPath;
            if(gameSettings == null) {
               throw new ArgumentNullException(nameof(gameSettings));
            }
            GameSettings = gameSettings;
            _details = new List<NumberDetails>();
            _detailsByValue = Array.Empty<NumberDetails?>();
            BuildDetails();
        }
        public NumberDetailsRecorder(GameSettings gameSettings, string outputPath, string? filenamePrefix) :this(gameSettings,outputPath) {
            FilenamePrefix = filenamePrefix;
        }
        private readonly List<NumberDetails> _details;
        /// <summary>
        /// The details for each cell, with SpinsSinceLastHit and MaxNumSpinsSinceLastHit up to date.
        /// </summary>
        public List<NumberDetails> CellNumberList {
            get {
                UpdateSpinsSinceLastHit();
                return _details;
            }
        }
        private NumberDetails?[] _detailsByValue;
        private GameSettings GameSettings { get; set; }

        private long NumRedBlackSwaps { get; set; }

        public override bool IsBankrupt => false;

        private long _numberOfSpins = 0;

        private GameCellColor? _lastColor;
        private NumberDetails? _lastHit;

        private void BuildDetails() {
            _details.Clear();
            var board = Board.BuildBoard(GameSettings);
            _detailsByValue = new NumberDetails?[board.Cells!.Max(c => c.Value) + 1];
            foreach (var cell in board.Cells!) {
                var details = new NumberDetails(cell);
                _details.Add(details);
                _detailsByValue[cell.Value] = details;
            }
        }

        public override void RecordSpin(GameCell cell) {
            // ignore a cell that isn't on this recorder's board
            if ((uint)cell.Value >= (uint)_detailsByValue.Length || _detailsByValue[cell.Value] is not { } item) {
                return;
            }
            _numberOfSpins++;

            if (_lastHit is not null && _lastHit != item) {
                _lastHit.ConsecutiveHits = 0;
            }

            // the misses since the previous hit of this cell
            long missesBeforeThisHit = _numberOfSpins - item.LastHitSpin - 1;
            if (item.MaxNumSpinsSinceLastHit < missesBeforeThisHit) {
                item.MaxNumSpinsSinceLastHit = (int)missesBeforeThisHit;
            }

            item.NumberOfTimesHit++;
            item.ConsecutiveHits++;
            item.SpinsSinceLastHit = 0;
            item.LastHitSpin = _numberOfSpins;

            // 2 because we just incremented ConsecutiveHits
            if (item.ConsecutiveHits >= 2) {
                item.NumberOfTimesBackToBack++;
            }
            if (item.ConsecutiveHits >= 3) {
                item.NumberOfTimesThreeInARow++;
            }
            if (item.MaxConsecutiveHits < item.ConsecutiveHits) {
                item.MaxConsecutiveHits = item.ConsecutiveHits;
            }
            _lastHit = item;

            if(_numberOfSpins > 1 &&
                cell.Color != _lastColor &&
                (cell.Color == GameCellColor.Black || cell.Color == GameCellColor.Red) &&
                (_lastColor == GameCellColor.Black || _lastColor == GameCellColor.Red)) {
                NumRedBlackSwaps++;
            }

            _lastColor = cell.Color;
        }

        /// <summary>
        /// Brings SpinsSinceLastHit and MaxNumSpinsSinceLastHit up to date for every cell.
        /// Called before the details are reported.
        /// </summary>
        private void UpdateSpinsSinceLastHit() {
            foreach (var item in _details) {
                item.SpinsSinceLastHit = (int)(_numberOfSpins - item.LastHitSpin);
                if (item.MaxNumSpinsSinceLastHit < item.SpinsSinceLastHit) {
                    item.MaxNumSpinsSinceLastHit = item.SpinsSinceLastHit;
                }
            }
        }

        public string GetFilepath()=> GetOutputFilePath("number-details.txt");
        public string GetCsvFilepath() => GetOutputFilePath("number-details.csv");

        public async Task WriteReport() {
            if(!EnableFileOutput || string.IsNullOrEmpty(GetFilepath())) {
                return;
            }
            UpdateSpinsSinceLastHit();

            using var writer = new StreamWriter(GetFilepath(), false);
            using var csvWriter = new StreamWriter(GetCsvFilepath(), false);

            await writer.WriteLineAsync($"Number of spins: {_numberOfSpins:N0}\n");
            await writer.WriteLineAsync("Number details ".PadRight(60,'-'));
            await writer.WriteLineAsync(string.Empty);

            double swapRate = _numberOfSpins == 0 ? 0 : (double)NumRedBlackSwaps / _numberOfSpins;
            await writer.WriteLineAsync($"Number of black and red swaps: {NumRedBlackSwaps:N0}, {swapRate:P}");
            await writer.WriteLineAsync(string.Empty);

            await csvWriter.WriteLineAsync($"cell,numHits,maxSinceLast,maxConsecutive,numBackToBack,numThreeInARow");
            foreach(var item in _details) {
                var key = item.Cell;
                await writer.WriteLineAsync($"---- {key.Text} ---".PadRight(11,'-'));
                await writer.WriteLineAsync($"Number of hits:                  {item.NumberOfTimesHit:N0}");
                await writer.WriteLineAsync($"Max # spins since last hit:      {item.MaxNumSpinsSinceLastHit:N0}");
                await writer.WriteLineAsync($"Max # of consecutive hits:       {item.MaxConsecutiveHits:N0}");
                await writer.WriteLineAsync($"Number of times two in a row:    {item.NumberOfTimesBackToBack:N0}");
                await writer.WriteLineAsync($"Number of times three in a row:  {item.NumberOfTimesThreeInARow:N0}");
                await writer.WriteLineAsync(string.Empty);

                await csvWriter.WriteLineAsync($"'{key.Text}',{item.NumberOfTimesHit},{item.MaxNumSpinsSinceLastHit},{item.MaxConsecutiveHits},{item.NumberOfTimesBackToBack},{item.NumberOfTimesThreeInARow}");
            }

            await writer.FlushAsync();
            await csvWriter.FlushAsync();
        }
        public override async Task GameCompleted() {
            await WriteReport();
        }

        public async Task WriteGameSummaryHeaderToAsync(StreamWriter writer) {
            await writer.WriteLineAsync("boardPosition,numHits,maxNumSpinsSinceLastHit,maxNumConsecutiveHits,numTimesHitBackToBack,numTimesHitThreeInARow");
        }

        public async Task WriteGameSummaryToAsync(StreamWriter writer) {
            UpdateSpinsSinceLastHit();
            foreach(var item in _details) {
                await writer.WriteAsync($"'{item.Cell.Text}',");
                await writer.WriteAsync($"{item.NumberOfTimesHit},");
                await writer.WriteAsync($"{item.MaxNumSpinsSinceLastHit},");
                await writer.WriteAsync($"{item.MaxConsecutiveHits},");
                await writer.WriteAsync($"{item.NumberOfTimesBackToBack},");
                await writer.WriteAsync($"{item.NumberOfTimesThreeInARow}");
                await writer.WriteLineAsync(string.Empty);
            }
        }

        public string GetMethodDisplayName() => "Number details";

        public string GetMethodCompactName() => "number-details";
        public override void Reset() {
            _numberOfSpins = 0;
            NumRedBlackSwaps = 0;
            _lastColor = null;
            _lastHit = null;
            BuildDetails();
        }

        public async Task WriteTextSummaryToAsync(StreamWriter writer) {
            await writer.WriteLineAsync($"For details on individual cells see the file '{GetFilepath()}' and '{GetCsvFilepath()}'\n");
        }
    }

    public class NumberDetails {
        public NumberDetails(GameCell cell) {
            Cell = cell;

        }
        public GameCell Cell { get; set; }
        public long NumberOfTimesHit { get; set; }
        public int MaxConsecutiveHits { get; set; }
        public int MaxNumSpinsSinceLastHit { get; set; }
        public int NumberOfTimesBackToBack { get; set; }
        public int NumberOfTimesThreeInARow { get; set; }
        public int SpinsSinceLastHit { get; internal set; }
        public int ConsecutiveHits { get; internal set; }
        /// <summary>
        /// The spin (1-based) this cell was last hit on, 0 if it hasn't been hit.
        /// </summary>
        internal long LastHitSpin { get; set; }
    }
}
