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
using SayedHa.Blackjack.Tests.TestSupport;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace SayedHa.Blackjack.Tests {
    /// <summary>
    /// Drives the roulette recorders with a fixed sequence of spins and checks the files and
    /// summaries they write, so a change in the betting math or the output format shows up.
    /// </summary>
    public class RouletteRecorderTests {
        private static readonly Board AmericanBoard = Board.BuildBoard(new GameSettings());

        // the board starts at 1 and alternates red and black, then adds the green cells
        private static GameCell Red => Cell("1");
        private static GameCell Black => Cell("2");
        private static GameCell Zero => Cell("0");
        private static GameCell DoubleZero => Cell("00");

        private static GameCell Cell(string text) => AmericanBoard.Cells!.Single(c => c.Text == text);

        public RouletteRecorderTests() {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        }

        private static async Task SpinAsync(IGameRecorder recorder, params GameCell[] spins) {
            foreach (var spin in spins) {
                await recorder.RecordSpinAsync(spin);
            }
        }

        private static async Task<string> GetTextSummaryAsync(IConsoleSummaryGameRecorder recorder) {
            using var stream = new MemoryStream();
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, leaveOpen: true)) {
                await recorder.WriteTextSummaryToAsync(writer);
            }
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private static async Task<string[]> GetRollupLinesAsync(IGameRollupRecorder recorder) {
            using var stream = new MemoryStream();
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, leaveOpen: true)) {
                await recorder.WriteGameSummaryHeaderToAsync(writer);
                await recorder.WriteGameSummaryToAsync(writer);
            }
            return Encoding.UTF8.GetString(stream.ToArray()).Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.RemoveEmptyEntries);
        }

        [Fact]
        public async Task Test_Martingale_DoublesBetOnLossAndResetsOnWin() {
            using var folder = new TempFolder();
            var recorder = new MartingaleBettingRecorder(folder.FullPath, "t-", GameCellColor.Black, minimumBet: 1, initialBankroll: 100, enableCsvWriter: true);

            await SpinAsync(recorder, Black, Red, Red, Black);
            await recorder.GameCompleted();

            var csvPath = folder.Combine("t-martingale-Black-details.csv");
            Assert.Equal(new[] {
                "'spin number','spin value',bankroll,bet,'win or loss',payout",
                "1,2,100,1,Win,1",
                "2,1,101,1,Loss,-1",
                "3,1,100,2,Loss,-2",
                "4,2,98,4,Win,4",
            }, TestFiles.ReadSharedLines(csvPath));

            var summary = TestFiles.ReadShared(folder.Combine("t-martingale-Black.txt"));
            Assert.Contains("Martingale betting method - # spins: 4", summary);
            Assert.Contains("  current bankroll:                  $102", summary);
            Assert.Contains("  max bankroll:                      $102", summary);
            Assert.Contains("  min bankroll:                      $98", summary);
            Assert.Contains("  average bankroll:                  $99", summary);
            Assert.Contains("  max bet placed:                    $4", summary);
            Assert.Contains("  max payout:                        $4", summary);
            Assert.Contains("  max bet lost:                      $2", summary);
            Assert.Contains("  maximum num consecutive wins:      1", summary);
            Assert.Contains("  maximum num consecutive losses:    2", summary);
            Assert.Contains("  spin when went bankrupt:           0", summary);
        }

        [Fact]
        public async Task Test_Martingale_RollupLine() {
            var recorder = new MartingaleBettingRecorder("unused", "t-", GameCellColor.Red, minimumBet: 5, initialBankroll: 1000, enableCsvWriter: false) {
                EnableFileOutput = false
            };

            await SpinAsync(recorder, Black, Black, Red);

            Assert.Equal(new[] {
                "minimumBet,maximumBetPlayed,initialBankroll,endingBankroll,maxBankroll,minBankroll,averageBankroll,maxBetWon,maxBetLost,maxBetPlayed,maxNumConsecutiveWins,maxNumConsecutiveLosses,spinWhenGoneBust",
                // bets 5, 10, 20: 1000 - 5 - 10 + 20
                "5,20,1000,1005,1005,985,993,20,10,20,1,2,0",
            }, await GetRollupLinesAsync(recorder));
        }

        [Fact]
        public async Task Test_Martingale_StopsWhenBankrupt() {
            var recorder = new MartingaleBettingRecorder("unused", "t-", GameCellColor.Black, minimumBet: 1, initialBankroll: 3, enableCsvWriter: false) {
                EnableFileOutput = false
            };

            await SpinAsync(recorder, Red, Red, Red, Red);

            Assert.True(recorder.IsBankrupt);
            var summary = await GetTextSummaryAsync(recorder);
            Assert.Contains("# spins: 2", summary);
            Assert.Contains("  current bankroll:                  $0", summary);
            Assert.Contains("  spin when went bankrupt:           2", summary);
        }

        [Fact]
        public async Task Test_Martingale_BetIsCappedAtMaximumBet() {
            using var folder = new TempFolder();
            var recorder = new MartingaleBettingRecorder(folder.FullPath, "t-", GameCellColor.Black, minimumBet: 1, initialBankroll: 100, enableCsvWriter: true) {
                MaximumBet = 3
            };

            await SpinAsync(recorder, Red, Red, Red, Red);
            await recorder.GameCompleted();

            var bets = TestFiles.ReadSharedLines(folder.Combine("t-martingale-Black-details.csv"))
                .Skip(1)
                .Select(line => line.Split(',')[3]);
            Assert.Equal(new[] { "1", "2", "3", "3" }, bets);
        }

        [Fact]
        public async Task Test_Martingale_BetIsLimitedToBankrollUnlessNegativeAllowed() {
            using var folder = new TempFolder();
            var limited = new MartingaleBettingRecorder(folder.FullPath, "limited-", GameCellColor.Black, minimumBet: 1, initialBankroll: 5, enableCsvWriter: true);
            var negative = new MartingaleBettingRecorder(folder.FullPath, "negative-", GameCellColor.Black, minimumBet: 1, initialBankroll: 5, enableCsvWriter: true) {
                AllowNegativeBankroll = true
            };

            await SpinAsync(limited, Red, Red, Red);
            await SpinAsync(negative, Red, Red, Red);
            await limited.GameCompleted();
            await negative.GameCompleted();

            string[] BetsIn(string file) => TestFiles.ReadSharedLines(folder.Combine(file)).Skip(1).Select(line => line.Split(',')[3]).ToArray();
            Assert.Equal(new[] { "1", "2", "2" }, BetsIn("limited-martingale-Black-details.csv"));
            Assert.Equal(new[] { "1", "2", "4" }, BetsIn("negative-martingale-Black-details.csv"));
        }

        [Fact]
        public async Task Test_Green_PaysSeventeenToOne() {
            using var folder = new TempFolder();
            var recorder = new GreenMethodRecorder(folder.FullPath, "t-", minimumBet: 1, initialBankroll: 100, enableCsvWriter: true);

            await SpinAsync(recorder, Red, Zero);
            await recorder.GameCompleted();

            Assert.Equal(new[] {
                "'spin number','spin value',bankroll,bet,'win or loss',payout",
                "1,1,100,1,Loss,-1",
                "2,0,99,1,Win,17",
            }, TestFiles.ReadSharedLines(folder.Combine("t-green-details.csv")));
            var summary = TestFiles.ReadShared(folder.Combine("t-green.txt"));
            Assert.Contains("Green only betting method - # spins: 2", summary);
            Assert.Contains("  current bankroll:                  $116", summary);
        }

        [Fact]
        public async Task Test_BondMartingale_WritesItsOwnFiles() {
            using var folder = new TempFolder();
            var recorder = new BondMartingaleBettingRecorder(folder.FullPath, "t-", minimumBet: 10, initialBankroll: 1000, enableCsvWriter: true);

            await SpinAsync(recorder, Red, Black, Zero, Cell("20"), Cell("5"));
            await recorder.GameCompleted();

            Assert.Equal(6, TestFiles.ReadSharedLines(folder.Combine("t-bondmartingale-details.csv")).Length);
            Assert.Contains("Bond martingale - # spins: 5", TestFiles.ReadShared(folder.Combine("t-bondmartingale.txt")));
        }

        [Fact]
        public async Task Test_CsvGameRecorder_WritesOneLinePerSpin() {
            using var folder = new TempFolder();
            var recorder = new CsvGameRecorder(folder.FullPath, "t-");

            await SpinAsync(recorder, Red, DoubleZero, Black);
            await recorder.GameCompleted();

            Assert.Equal(new[] { "text,color", "1,Red", "00,Green", "2,Black" }, TestFiles.ReadSharedLines(folder.Combine("t-game.csv")));
        }

        [Fact]
        public async Task Test_CsvWithStats_SummaryAndRollup() {
            using var folder = new TempFolder();
            var recorder = new CsvWithStatsGameRecorder(folder.FullPath, "t-");

            await SpinAsync(recorder, Black, Black, Red, Zero);
            await recorder.GameCompleted();

            var summary = TestFiles.ReadShared(folder.Combine("t-summary.txt"));
            Assert.StartsWith("Number of spins: 4", summary);
            Assert.Contains("------ Black ------", summary);
            Assert.Contains("------ Second18 ------", summary);

            var rollup = await GetRollupLinesAsync(recorder);
            Assert.Equal("group,avgLastSince,maxSpinsSince,maxConsecutive", rollup[0]);
            Assert.Equal(12, rollup.Length);
            Assert.StartsWith("Black,", rollup[1]);
            Assert.EndsWith(",2", rollup[1]);
            Assert.StartsWith("Green,", rollup[3]);
            Assert.EndsWith(",1", rollup[3]);
        }

        [Fact]
        public async Task Test_NumberDetails_CountsHitsPerCell() {
            using var folder = new TempFolder();
            var settings = new GameSettings();
            var recorder = new NumberDetailsRecorder(settings, folder.FullPath, "t-");

            await SpinAsync(recorder, Red, Red, Black, Red);
            await recorder.GameCompleted();

            var one = recorder.CellNumberList.Single(d => d.Cell.Text == "1");
            var two = recorder.CellNumberList.Single(d => d.Cell.Text == "2");
            Assert.Equal(3, one.NumberOfTimesHit);
            Assert.Equal(2, one.MaxConsecutiveHits);
            Assert.Equal(1, one.NumberOfTimesBackToBack);
            Assert.Equal(1, two.NumberOfTimesHit);
            Assert.Equal(38, recorder.CellNumberList.Count);

            Assert.True(File.Exists(folder.Combine("t-number-details.txt")));
            Assert.True(File.Exists(folder.Combine("t-number-details.csv")));
        }

        [Fact]
        public async Task Test_GameController_WritesFilesForEnabledRecorders() {
            using var folder = new TempFolder();
            var settings = new GameSettings {
                NumberOfSpins = 25,
                EnableCsvFileOutput = true,
                EnableNumberDetails = true,
                EnableMartingale = true,
                EnableBondMartingale = true,
                EnableGreen = true,
                InitialBankroll = 1000,
                MinimumBet = 5,
            };
            var controller = new RouletteGameController(settings, folder.FullPath, "t-");

            await controller.PlayAll();

            // the controller creates the red martingale recorder without its details csv
            var files = Directory.GetFiles(folder.FullPath).Select(Path.GetFileName).OrderBy(f => f).ToArray();
            Assert.Equal(new[] {
                "t-bondmartingale-details.csv",
                "t-bondmartingale.txt",
                "t-game.csv",
                "t-green-details.csv",
                "t-green.txt",
                "t-greenagro-details.csv",
                "t-greenagro.txt",
                "t-martingale-Black-details.csv",
                "t-martingale-Black.txt",
                "t-martingale-Red.txt",
                "t-number-details.csv",
                "t-number-details.txt",
                "t-stats.csv",
                "t-summary.txt",
            }, files);
            Assert.Equal(26, TestFiles.ReadSharedLines(folder.Combine("t-game.csv")).Length);
        }
    }
}
