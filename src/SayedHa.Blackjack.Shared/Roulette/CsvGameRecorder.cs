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

namespace SayedHa.Blackjack.Shared.Roulette {
    public class CsvGameRecorder : GameRecorderBase {
        public CsvGameRecorder(string outputPath) : base() {
            Debug.Assert(!string.IsNullOrEmpty(outputPath));
            OutputPath = outputPath;
        }
        public CsvGameRecorder(string outputPath, string? filenamePrefix) : this(outputPath) {
            FilenamePrefix = filenamePrefix;
        }
        public virtual string GetCsvFilePath() => GetOutputFilePath("game.csv");
        protected StreamWriter? StreamWriter { get; set; }
        private protected CsvLineBuilder Line { get; } = new CsvLineBuilder();

        public override bool IsBankrupt => false;

        protected bool isInitalized = false;
        private bool disposedValue;

        /// <summary>
        /// When false, no per-spin csv file is written. Subclasses can still record stats.
        /// </summary>
        protected virtual bool ShouldWriteCsv => EnableFileOutput;

        protected void Initalize() {
            isInitalized = true;
            StreamWriter = CreateOutputFileWriter(GetCsvFilePath());
            WriteHeader();
        }
        protected virtual void WriteHeader() {
            StreamWriter!.WriteLine("text,color");
        }
        protected virtual void WriteLineFor(GameCell cell) {
            Line.Append(cell.Text).Append(',').Append(ColorText(cell.Color)).WriteLineTo(StreamWriter!);
        }
        public override void RecordSpin(GameCell cell) {
            WriteCsvLine(cell);
        }

        protected void WriteCsvLine(GameCell cell) {
            if (!ShouldWriteCsv) { return; }
            if (!isInitalized) {
                Initalize();
            }
            WriteLineFor(cell);
        }

        protected static string ColorText(GameCellColor color) => color switch {
            GameCellColor.Red => "Red",
            GameCellColor.Black => "Black",
            GameCellColor.Green => "Green",
            _ => color.ToString()
        };

        public override async Task GameCompleted() {
            if (StreamWriter != null) {
                await StreamWriter.FlushAsync();
            }
        }

        protected override void Dispose(bool disposing) {
            if (!disposedValue) {
                if (disposing && StreamWriter is not null) {
                    StreamWriter.Flush();
                    StreamWriter.Dispose();
                    StreamWriter = null;
                }
                disposedValue = true;
            }
            base.Dispose(disposing);
        }
    }
}
