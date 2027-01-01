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
    public class RouletteGameController {
        /// <summary>
        /// Per-spin csv files take about 100 MB per million spins; above this many spins a warning is shown.
        /// </summary>
        public const int LargeCsvSpinCount = 1_000_000;

        public RouletteGameController(GameSettings gameSettings, string outputPath, string? filenamePrefix) {
            GameSettings = gameSettings;
            this.OutputPath = outputPath;
            this.FilenamePrefix = filenamePrefix ?? string.Empty;

            InitFromGameSettings();

            Board = Board.BuildBoard(GameSettings);
        }
        public GameSettings GameSettings { get; protected init; }
        public string OutputPath { get; protected init; }
        public string FilenamePrefix { get; protected init; }
        public List<IGameRecorder> Recorders { get; protected init; } = new List<IGameRecorder>();
        public List<IGameRollupRecorder> RollupRecorders { get; protected init; } = new List<IGameRollupRecorder>();
        protected Board Board { get; init; }

        protected void InitFromGameSettings() {
            Debug.Assert(GameSettings != null);
            Debug.Assert(!string.IsNullOrEmpty(OutputPath));

            if (GameSettings.EnableConsoleLogger) {
                AddGameRecorder(new ConsoleGameRecorder());
            }

            if (GameSettings.EnableCsvFileOutput) {
                AddGameRecorder(new CsvGameRecorder(OutputPath, FilenamePrefix));
            }
            if (GameSettings.EnableNumberDetails) {
                AddGameRecorder(new NumberDetailsRecorder(GameSettings, OutputPath, FilenamePrefix));
            }

            if (GameSettings.EnableMartingale) {
                AddGameRecorder(new MartingaleBettingRecorder(OutputPath, FilenamePrefix, GameCellColor.Black, GameSettings.MinimumBet, GameSettings.InitialBankroll, true) {
                    MaximumBet = GameSettings.MaximumBet,
                    AllowNegativeBankroll = GameSettings.AllowNegativeBankroll
                });
                AddGameRecorder(new MartingaleBettingRecorder(OutputPath, FilenamePrefix, GameCellColor.Red, GameSettings.MinimumBet, GameSettings.InitialBankroll, false) {
                    MaximumBet = GameSettings.MaximumBet,
                    AllowNegativeBankroll = GameSettings.AllowNegativeBankroll
                });
            }
            if (GameSettings.EnableGreen) {
                AddGameRecorder(new GreenMethodRecorder(OutputPath, FilenamePrefix, GameSettings.MinimumBet, GameSettings.InitialBankroll, true) {
                    MaximumBet = GameSettings.MaximumBet,
                    AllowNegativeBankroll = GameSettings.AllowNegativeBankroll
                });
                AddGameRecorder(new GreenAgressiveMethodRecorder(OutputPath, FilenamePrefix, GameSettings.MinimumBet, GameSettings.InitialBankroll, true) {
                    MaximumBet = GameSettings.MaximumBet,
                    AllowNegativeBankroll = GameSettings.AllowNegativeBankroll
                });
            }
            if (GameSettings.EnableBondMartingale) {
                AddGameRecorder(new BondMartingaleBettingRecorder(OutputPath, FilenamePrefix, GameSettings.MinimumBet, GameSettings.InitialBankroll, true) {
                    MaximumBet = GameSettings.MaximumBet,
                    AllowNegativeBankroll = GameSettings.AllowNegativeBankroll
                });
            }

            // always add the csv stats recorder because it creates the summary file
            var csvWithStatsRecorder = new CsvWithStatsGameRecorder(OutputPath, FilenamePrefix);
            csvWithStatsRecorder.EnableWriteCsvFile = GameSettings.EnableCsvFileOutput;
            AddGameRecorder(csvWithStatsRecorder);
        }

        /// <summary>
        /// Adds a recorder and applies the game settings that every recorder shares.
        /// </summary>
        public void AddGameRecorder(IGameRecorder recorder) {
            recorder.StopWhenBankrupt = GameSettings.StopWhenBankrupt;
            if (recorder is MartingaleBettingRecorder bettingRecorder) {
                bettingRecorder.GreenPayoutMultiplier = GameSettings.GetGreenPayoutMultiplier();
            }
            Recorders.Add(recorder);
            if (recorder is IGameRollupRecorder rollupRecorder) {
                RollupRecorders.Add(rollupRecorder);
            }
        }

        /// <summary>
        /// Plays all the spins, writes the reports and returns the number of spins played.
        /// When cancellationToken is canceled the spins stop, and the reports cover the spins played so far.
        /// </summary>
        public async Task<long> PlayAll(CancellationToken cancellationToken = default) {
            Console.WriteLine($"Starting play for {GameSettings.NumberOfSpins} spins of {GameSettings.RouletteType} roulette.");
            if (GameSettings.EnableCsvFileOutput && GameSettings.NumberOfSpins >= LargeCsvSpinCount) {
                Console.WriteLine($"Warning: csv output is enabled, the per-spin csv files will take about {GameSettings.NumberOfSpins / 10_000:N0} MB each.");
            }

            var player = new RoulettePlayer(GameSettings.Seed);
            long spinsPlayed = player.Play(Board, GameSettings.NumberOfSpins, Recorders, cancellationToken);

            foreach (var recorder in Recorders) {
                await recorder.GameCompleted();
                if(recorder is IConsoleSummaryGameRecorder summaryRecorder) {
                    using var sw = new StreamWriter(Console.OpenStandardOutput());
                    await summaryRecorder.WriteTextSummaryToAsync(sw);
                    Console.WriteLine();
                    sw.Flush();
                }

                recorder.Dispose();
            }
            return spinsPlayed;
        }

        public async Task PlayRollup(int numGames) {
            foreach (var recorder in Recorders) {
                recorder.EnableFileOutput = false;
            }

            // create a file for each rollup recorder
            var recorderWriterMap = new Dictionary<IGameRollupRecorder, StreamWriter>();
            try {
                foreach (var rollupRecorder in RollupRecorders) {
                    string filepath = Path.Combine(OutputPath, $"{FilenamePrefix}{rollupRecorder.GetMethodCompactName()}-rollup.csv");
                    Console.WriteLine($"filepath: {filepath}");
                    var stream = new StreamWriter(filepath, false);
                    recorderWriterMap.Add(rollupRecorder, stream);
                }

                var player = new RoulettePlayer(GameSettings.Seed);
                foreach (var rollupRecorder in RollupRecorders) {
                    await rollupRecorder.WriteGameSummaryHeaderToAsync(recorderWriterMap[rollupRecorder]);
                }
                for (int i = 0; i < numGames; i++) {
                    player.Play(Board, GameSettings.NumberOfSpins, Recorders);

                    foreach (var rollupRecorder in RollupRecorders) {
                        await rollupRecorder.WriteGameSummaryToAsync(recorderWriterMap[rollupRecorder]);
                        rollupRecorder.Reset();
                    }
                }
            }
            finally {
                foreach (var stream in recorderWriterMap.Values) {
                    await stream.FlushAsync();
                    await stream.DisposeAsync();
                }
            }
        }
    }
}
