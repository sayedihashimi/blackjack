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
    /// GameRecorders are responsible for capturing the results of the game.
    /// If the game results are to be persisted anywhere, the game recorder
    /// should be the one persisting the data as well.
    /// </summary>
    public interface IGameRecorder : IDisposable {
        public bool EnableFileOutput { get; set; }
        /// <summary>
        /// Records one spin. Recorders are CPU-bound, so this is synchronous to keep the per-spin cost low.
        /// </summary>
        public void RecordSpin(GameCell cell);
        public Task RecordSpinAsync(GameCell cell);
        public Task GameCompleted();
        public string? OutputPath { get; set; }
        public string? FilenamePrefix { get; set; }
        public bool StopWhenBankrupt { get; set; }
        public bool IsBankrupt { get; }
        /// <summary>
        /// True for recorders that only observe the spins (stats, csv, console).
        /// Spins continue while any of these is present, even if every betting recorder is bankrupt.
        /// </summary>
        public bool IsObserver { get; }
    }

    /// <summary>
    /// Implemented by recorders that have a summary that should be written to the console
    /// when the game is completed.
    /// </summary>
    public interface IConsoleSummaryGameRecorder : IGameRecorder {
        public Task WriteTextSummaryToAsync(StreamWriter writer);
    }

    public interface IGameRollupRecorder {
        public Task WriteGameSummaryHeaderToAsync(StreamWriter writer);
        public Task WriteGameSummaryToAsync(StreamWriter writer);
        public string GetMethodDisplayName();
        public string GetMethodCompactName();
        public void Reset();
    }

    public abstract class GameRecorderBase : IGameRecorder {
        /// <summary>
        /// Buffer size used for the per-spin output files.
        /// </summary>
        protected const int FileBufferSize = 1 << 16;

        public bool EnableFileOutput { get; set; } = true;
        public string? OutputPath { get; set; }
        public string? FilenamePrefix { get; set; }
        public bool StopWhenBankrupt { get; set; } = true;
        public abstract bool IsBankrupt { get; }
        public virtual bool IsObserver => true;
        public int MinimumBet { get; init; } = 1;
        public long MaximumBet { get; set; }=long.MaxValue;
        public bool AllowNegativeBankroll { get; set; } = false;
        public virtual void Reset() { }

        /// <summary>
        /// Returns the path of an output file: OutputPath/{FilenamePrefix}{filename}.
        /// </summary>
        protected string GetOutputFilePath(string filename) =>
            Path.Combine(OutputPath!, $"{FilenamePrefix}{filename}");

        protected static StreamWriter CreateOutputFileWriter(string filepath) =>
            new StreamWriter(filepath, append: false, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false), FileBufferSize);

        protected virtual void Dispose(bool disposing) {
        }
        public void Dispose() {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        public abstract void RecordSpin(GameCell cell);

        public Task RecordSpinAsync(GameCell cell) {
            RecordSpin(cell);
            return Task.CompletedTask;
        }

        public virtual Task GameCompleted() {
            return Task.CompletedTask;
        }
    }
}
