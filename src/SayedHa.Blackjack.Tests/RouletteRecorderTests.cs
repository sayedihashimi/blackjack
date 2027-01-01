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
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace SayedHa.Blackjack.Tests {
    /// <summary>
    /// Drives the roulette recorders with a fixed sequence of spins and checks the files and
    /// summaries they write, so a change in the betting math or the output format shows up.
    /// </summary>
    public class RouletteRecorderTests {
        private static readonly Board AmericanBoard = Board.BuildBoard(new GameSettings());

        // on a real wheel 1 is red and 2 is black; the green cells are added after 36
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

        private static string[] CsvLines(TempFolder folder, string file) =>
            TestFiles.ReadSharedLines(folder.Combine(file)).Skip(1).ToArray();

        // ---------------------------------------------------------------- #61 max bet placed

        [Fact]
        public async Task Test_Martingale_MaxBetPlacedIsTheLargestBetPlaced() {
            var recorder = new MartingaleBettingRecorder("unused", "t-", GameCellColor.Black, minimumBet: 1, initialBankroll: 100, enableCsvWriter: false) {
                EnableFileOutput = false
            };

            // bets 1, 2, 4; the next bet would be 8
            await SpinAsync(recorder, Red, Red, Red);

            var summary = await GetTextSummaryAsync(recorder);
            Assert.Contains("  max bet placed:                    $4", summary);
        }

        // ---------------------------------------------------------------- #55 green payout

        [Fact]
        public async Task Test_Green_PaysThirtyFiveToOneOnEuropean() {
            using var folder = new TempFolder();
            var recorder = new GreenMethodRecorder(folder.FullPath, "t-", minimumBet: 1, initialBankroll: 100, enableCsvWriter: true) {
                GreenPayoutMultiplier = 35
            };

            await SpinAsync(recorder, Red, Zero);
            await recorder.GameCompleted();
            recorder.Dispose();

            Assert.Equal(new[] { "1,1,100,1,Loss,-1", "2,0,99,1,Win,35" }, CsvLines(folder, "t-green-details.csv"));
        }

        [Theory]
        [InlineData(RouletteType.American, 17)]
        [InlineData(RouletteType.European, 35)]
        public void Test_GameController_SetsGreenPayoutFromTheWheel(RouletteType rouletteType, int expected) {
            using var folder = new TempFolder();
            var settings = new GameSettings { EnableGreen = true, EnableBondMartingale = true, EnableMartingale = true, InitialBankroll = 100 };
            settings.SetRouletteType(rouletteType);

            var controller = new RouletteGameController(settings, folder.FullPath, "t-");

            var bettingRecorders = controller.Recorders.OfType<MartingaleBettingRecorder>().ToList();
            Assert.Equal(5, bettingRecorders.Count);
            Assert.All(bettingRecorders, r => Assert.Equal(expected, r.GreenPayoutMultiplier));
        }

        // ---------------------------------------------------------------- #56 Reset

        [Fact]
        public async Task Test_Green_ResetStartsTheNextGameLikeTheFirst() {
            var recorder = new GreenMethodRecorder("unused", "t-", minimumBet: 5, initialBankroll: 3000, enableCsvWriter: false) {
                EnableFileOutput = false
            };

            await SpinAsync(recorder, Red, Red);
            var firstGame = await GetRollupLinesAsync(recorder);
            recorder.Reset();
            await SpinAsync(recorder, Red, Red);
            var secondGame = await GetRollupLinesAsync(recorder);

            Assert.Equal(firstGame, secondGame);
            // the second bet is 5, not a bet sized from the whole bankroll
            Assert.StartsWith("5,5,3000,2990,", secondGame[1]);
        }

        // ---------------------------------------------------------------- #59 green aggressive

        [Fact]
        public async Task Test_GreenAggressive_GoesBackToMinimumBetAfterAWinBelowInitialBankroll() {
            using var folder = new TempFolder();
            var recorder = new GreenAgressiveMethodRecorder(folder.FullPath, "t-", minimumBet: 5, initialBankroll: 3000, enableCsvWriter: true) {
                MaximumBet = 10
            };

            var spins = Enumerable.Repeat(Red, 40).Append(Zero).Append(Red).ToArray();
            await SpinAsync(recorder, spins);
            await recorder.GameCompleted();
            recorder.Dispose();

            var lines = CsvLines(folder, "t-greenagro-details.csv");
            Assert.EndsWith(",Win,170", lines[^2]);
            // the bankroll is below 3000 after the win, so the next bet is the minimum bet
            Assert.Equal("5", lines[^1].Split(',')[3]);
        }

        // ---------------------------------------------------------------- #58 and #67 bond martingale

        [Theory]
        [InlineData(1, 0, 0, 1)]
        [InlineData(10, 0, 2, 8)]
        [InlineData(20, 1, 5, 14)]
        [InlineData(40, 2, 10, 28)]
        [InlineData(33, 1, 8, 24)]
        public void Test_BondMartingale_SplitsTheWholeBet(long bet, long green, long sixLine, long high) {
            Assert.Equal((green, sixLine, high), BondMartingaleBettingRecorder.SplitBet(bet));
        }

        [Fact]
        public async Task Test_BondMartingale_PlaysEveryChipWithAMinimumBetOfOne() {
            using var folder = new TempFolder();
            var recorder = new BondMartingaleBettingRecorder(folder.FullPath, "t-", minimumBet: 1, initialBankroll: 100, enableCsvWriter: true);

            await SpinAsync(recorder, Cell("25"), Cell("15"), Zero);
            await recorder.GameCompleted();
            recorder.Dispose();

            // a bet of 1 is all on 19 - 36
            Assert.Equal(new[] {
                "1,25,100,1,Win,1",
                "2,15,101,1,Loss,-1",
                "3,0,100,2,Loss,-2",
            }, CsvLines(folder, "t-bondmartingale-details.csv"));
        }

        [Fact]
        public async Task Test_BondMartingale_GreenHitOnAmericanIsALoss() {
            using var folder = new TempFolder();
            var recorder = new BondMartingaleBettingRecorder(folder.FullPath, "t-", minimumBet: 20, initialBankroll: 1000, enableCsvWriter: true);

            await SpinAsync(recorder, Cell("15"), Zero, Cell("25"));
            await recorder.GameCompleted();
            recorder.Dispose();

            Assert.Equal(new[] {
                // 5 on 13 - 18 returns 30
                "1,15,1000,20,Win,10",
                // 1 on 0/00 returns 18 of the 20 bet, so the bet doubles
                "2,0,1010,20,Loss,-2",
                // 28 on 19 - 36 returns 56
                "3,25,1008,40,Win,16",
            }, CsvLines(folder, "t-bondmartingale-details.csv"));
        }

        [Fact]
        public async Task Test_BondMartingale_GreenHitOnEuropeanIsAWin() {
            using var folder = new TempFolder();
            var recorder = new BondMartingaleBettingRecorder(folder.FullPath, "t-", minimumBet: 20, initialBankroll: 1000, enableCsvWriter: true) {
                GreenPayoutMultiplier = 35
            };

            await SpinAsync(recorder, Zero);
            await recorder.GameCompleted();
            recorder.Dispose();

            Assert.Equal(new[] { "1,0,1000,20,Win,16" }, CsvLines(folder, "t-bondmartingale-details.csv"));
        }

        // ---------------------------------------------------------------- #57 group stats

        [Fact]
        public async Task Test_CsvWithStats_GreenSpinUpdatesTheColorCounters() {
            using var folder = new TempFolder();
            var recorder = new CsvWithStatsGameRecorder(folder.FullPath, "t-");

            await SpinAsync(recorder, Red, Zero);
            await recorder.GameCompleted();
            recorder.Dispose();

            Assert.Equal(0, recorder.SpinsSinceLastGreen);
            Assert.Equal(1, recorder.SpinsSinceLastRed);
            Assert.Equal(2, recorder.SpinsSinceLastBlack);
            Assert.StartsWith("0,Green,1,2,0,0,0,1,Green,", CsvLines(folder, "t-stats.csv")[1]);
        }

        [Fact]
        public async Task Test_CsvWithStats_AveragesAndStandardDeviation() {
            var recorder = new CsvWithStatsGameRecorder("unused", "t-") { EnableFileOutput = false };

            await SpinAsync(recorder, Black, Black, Red, Zero);

            // spins since green: 1, 2, 3, 0
            Assert.Equal(1.5, recorder.GetAverageSpinsSince(GameCellGroup.Green), 10);
            Assert.Equal(Math.Sqrt(14.0 / 4 - 1.5 * 1.5), recorder.GetStandardDeviationSpinsSince(GameCellGroup.Green), 10);
            // consecutive black: 1, 2, 0, 0
            Assert.Equal(0.75, recorder.GetAverageConsecutive(GameCellGroup.Black), 10);
            Assert.Equal(3, recorder.GetMaxSpinsSince(GameCellGroup.Green));
            Assert.Equal(2, recorder.GetMaxConsecutive(GameCellGroup.Black));
        }

        [Fact]
        public async Task Test_CsvWithStats_ResetClearsEverything() {
            var recorder = new CsvWithStatsGameRecorder("unused", "t-") { EnableFileOutput = false };

            await SpinAsync(recorder, Black, Black, Red, Zero);
            var firstGame = await GetRollupLinesAsync(recorder);
            recorder.Reset();
            Assert.Equal(0, recorder.NumberOfSpins);
            Assert.Equal(0, recorder.SpinsSinceLastBlack);
            await SpinAsync(recorder, Black, Black, Red, Zero);
            var secondGame = await GetRollupLinesAsync(recorder);

            Assert.Equal(firstGame, secondGame);
        }

        [Fact]
        public void Test_CsvWithStats_SumOfSquaresDoesNotOverflow() {
            var recorder = new CsvWithStatsGameRecorder("unused", "t-") { EnableFileOutput = false };

            // 100,000 spins without green: the sum of squares is about 3.3e14, far past int.MaxValue
            for (int i = 0; i < 100_000; i++) {
                recorder.RecordSpin(Red);
            }

            Assert.True(recorder.GetStandardDeviationSpinsSince(GameCellGroup.Green) > 28_000);
            Assert.Equal(50_000.5, recorder.GetAverageSpinsSince(GameCellGroup.Green), 6);
        }

        // ---------------------------------------------------------------- number details

        [Fact]
        public async Task Test_NumberDetails_SpinsSinceLastHit() {
            var recorder = new NumberDetailsRecorder(new GameSettings(), "unused", "t-") { EnableFileOutput = false };

            // 1 is missed for 3 spins between hits, then for 2 spins at the end
            await SpinAsync(recorder, Red, Black, Black, Black, Red, Black, Black);
            var lines = await GetRollupLinesAsync(recorder);

            Assert.Contains("'1',2,3,1,0,0", lines);
            // 2 is hit on spins 2, 3, 4, 6 and 7
            Assert.Contains("'2',5,1,3,3,1", lines);
            // never hit: missed for all 7 spins
            Assert.Contains("'3',0,7,0,0,0", lines);
        }

        [Fact]
        public async Task Test_NumberDetails_CellNumberListIsUpToDateWithoutFileOutput() {
            var recorder = new NumberDetailsRecorder(new GameSettings(), "unused", "t-") { EnableFileOutput = false };

            await SpinAsync(recorder, new[] { Red }.Concat(Enumerable.Repeat(Black, 10)).ToArray());
            await recorder.GameCompleted();

            var one = recorder.CellNumberList.Single(d => d.Cell.Text == "1");
            Assert.Equal(10, one.SpinsSinceLastHit);
            Assert.Equal(10, one.MaxNumSpinsSinceLastHit);
        }

        [Fact]
        public async Task Test_NumberDetails_IgnoresACellFromAnotherBoard() {
            var european = new GameSettings();
            european.SetRouletteType(RouletteType.European);
            var recorder = new NumberDetailsRecorder(european, "unused", "t-") { EnableFileOutput = false };

            await SpinAsync(recorder, Red, DoubleZero, Red);

            Assert.Equal(2, recorder.CellNumberList.Single(d => d.Cell.Text == "1").NumberOfTimesHit);
            Assert.Equal(37, recorder.CellNumberList.Count);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(40)]
        public void Test_GameSettings_GreenPayoutIsAtLeastOneOnCustomWheels(int numberOfGreenCells) {
            var settings = new GameSettings();
            settings.SetCustomRouletteType(Enumerable.Range(0, numberOfGreenCells).Select(i => $"g{i}").ToArray());

            Assert.Equal(1, settings.GetGreenPayoutMultiplier());
        }

        [Fact]
        public async Task Test_NumberDetails_ResetClearsEverything() {
            var recorder = new NumberDetailsRecorder(new GameSettings(), "unused", "t-") { EnableFileOutput = false };

            await SpinAsync(recorder, Red, Red, Black);
            var firstGame = await GetRollupLinesAsync(recorder);
            recorder.Reset();
            await SpinAsync(recorder, Red, Red, Black);
            var secondGame = await GetRollupLinesAsync(recorder);

            Assert.Equal(firstGame, secondGame);
        }

        // ---------------------------------------------------------------- #62 controller

        [Fact]
        public async Task Test_GameController_RollupWritesFilesForBuiltInRecorders() {
            using var folder = new TempFolder();
            var settings = new GameSettings {
                NumberOfSpins = 50,
                EnableNumberDetails = true,
                EnableMartingale = true,
                EnableBondMartingale = true,
                EnableGreen = true,
                InitialBankroll = 1000,
                MinimumBet = 5,
                Seed = 1,
            };
            var controller = new RouletteGameController(settings, folder.FullPath, "t-");

            await controller.PlayRollup(3);

            var files = Directory.GetFiles(folder.FullPath).Select(Path.GetFileName).OrderBy(f => f).ToArray();
            Assert.Equal(new[] {
                "t-bondmartingale-rollup.csv",
                "t-green-rollup.csv",
                "t-greenagro-rollup.csv",
                "t-groupstats-rollup.csv",
                "t-martingale-Black-rollup.csv",
                "t-martingale-Red-rollup.csv",
                "t-number-details-rollup.csv",
            }, files);
            Assert.Equal(4, TestFiles.ReadSharedLines(folder.Combine("t-martingale-Black-rollup.csv")).Length);
            Assert.Equal(1 + 3 * 11, TestFiles.ReadSharedLines(folder.Combine("t-groupstats-rollup.csv")).Length);
            Assert.Equal(1 + 3 * 38, TestFiles.ReadSharedLines(folder.Combine("t-number-details-rollup.csv")).Length);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Test_GameController_AppliesStopWhenBankruptToBuiltInRecorders(bool stopWhenBankrupt) {
            using var folder = new TempFolder();
            var settings = new GameSettings {
                EnableMartingale = true, EnableBondMartingale = true, EnableGreen = true, EnableNumberDetails = true,
                StopWhenBankrupt = stopWhenBankrupt,
            };

            var controller = new RouletteGameController(settings, folder.FullPath, "t-");

            Assert.All(controller.Recorders, r => Assert.Equal(stopWhenBankrupt, r.StopWhenBankrupt));
        }

        // ---------------------------------------------------------------- #64 files

        [Fact]
        public async Task Test_GameController_WritesCompleteFilesAndClosesThem() {
            using var folder = new TempFolder();
            var settings = new GameSettings {
                NumberOfSpins = 5000,
                EnableCsvFileOutput = true,
                EnableNumberDetails = true,
                EnableMartingale = true,
                EnableGreen = true,
                EnableBondMartingale = true,
                InitialBankroll = 1_000_000,
                MinimumBet = 5,
                Seed = 1,
            };

            await new RouletteGameController(settings, folder.FullPath, "t-").PlayAll();

            foreach (var file in Directory.GetFiles(folder.FullPath)) {
                // throws if any recorder left the file open
                using var stream = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }
            Assert.Equal(5001, File.ReadAllLines(folder.Combine("t-stats.csv")).Length);
            Assert.Equal(5001, File.ReadAllLines(folder.Combine("t-game.csv")).Length);
            Assert.Equal(5001, File.ReadAllLines(folder.Combine("t-martingale-Black-details.csv")).Length);
        }

        [Fact]
        public async Task Test_Martingale_SummaryIsReplacedOnRerun() {
            using var folder = new TempFolder();
            for (int run = 0; run < 2; run++) {
                using var recorder = new MartingaleBettingRecorder(folder.FullPath, "t-", GameCellColor.Black, minimumBet: 1, initialBankroll: 100, enableCsvWriter: true);
                await SpinAsync(recorder, Black, Red);
                await recorder.GameCompleted();
            }

            var summary = File.ReadAllText(folder.Combine("t-martingale-Black.txt"));
            Assert.Single(summary.Split("Martingale betting method").Skip(1));
            Assert.Equal(3, File.ReadAllLines(folder.Combine("t-martingale-Black-details.csv")).Length);
        }

        [Fact]
        public void Test_Recorders_FilePathsWithoutAPrefixKeepTheirExtension() {
            Assert.Equal(Path.Combine("out", "martingale-Black-details.csv"),
                new MartingaleBettingRecorder("out", null, GameCellColor.Black, 1, 100, true).GetCsvFilepath());
            Assert.Equal(Path.Combine("out", "green-details.csv"), new GreenMethodRecorder("out", null, 1, 100, true).GetCsvFilepath());
            Assert.Equal(Path.Combine("out", "bondmartingale-details.csv"), new BondMartingaleBettingRecorder("out", "", 1, 100, true).GetCsvFilepath());
            Assert.Equal(Path.Combine("out", "stats.csv"), new CsvWithStatsGameRecorder("out", null).GetCsvFilePath());
        }

        // ---------------------------------------------------------------- #65 seed and early stop

        [Fact]
        public void Test_RoulettePlayer_SameSeedGivesSameSpins() {
            var first = new RoulettePlayer(seed: 7);
            var second = new RoulettePlayer(seed: 7);

            var a = Enumerable.Range(0, 100).Select(_ => first.GetRandomNum(38)).ToArray();
            var b = Enumerable.Range(0, 100).Select(_ => second.GetRandomNum(38)).ToArray();

            Assert.Equal(a, b);
        }

        [Fact]
        public void Test_RoulettePlayer_StopsWhenEveryStrategyIsBankrupt() {
            var martingale = new MartingaleBettingRecorder("unused", "t-", GameCellColor.Black, minimumBet: 1, initialBankroll: 3, enableCsvWriter: false) {
                EnableFileOutput = false
            };

            long played = new RoulettePlayer(seed: 1).Play(AmericanBoard, 100_000, new List<IGameRecorder> { martingale });

            Assert.True(martingale.IsBankrupt);
            Assert.True(played < 100_000);
        }

        [Fact]
        public void Test_RoulettePlayer_KeepsSpinningWhileAStatsRecorderIsPresent() {
            var martingale = new MartingaleBettingRecorder("unused", "t-", GameCellColor.Black, minimumBet: 1, initialBankroll: 3, enableCsvWriter: false) {
                EnableFileOutput = false
            };
            var stats = new CsvWithStatsGameRecorder("unused", "t-") { EnableFileOutput = false };

            long played = new RoulettePlayer(seed: 1).Play(AmericanBoard, 10_000, new List<IGameRecorder> { martingale, stats });

            Assert.Equal(10_000, played);
            Assert.Equal(10_000, stats.NumberOfSpins);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(25)]
        public async Task Test_PlayAll_CanceledWritesReportsForTheSpinsSoFar(int spinsBeforeCancel) {
            using var folder = new TempFolder();
            using var cts = new CancellationTokenSource();
            var settings = new GameSettings {
                NumberOfSpins = 10_000,
                InitialBankroll = 1000,
                EnableCsvFileOutput = true,
                EnableNumberDetails = true,
                EnableMartingale = true,
                EnableBondMartingale = true,
                EnableGreen = true
            };
            var controller = new RouletteGameController(settings, folder.FullPath, "t-");
            controller.AddGameRecorder(new CancelingRecorder(cts, spinsBeforeCancel));

            long played = await controller.PlayAll(cts.Token);

            Assert.Equal(spinsBeforeCancel, played);
            Assert.Contains($"Number of spins: {spinsBeforeCancel}\n", TestFiles.ReadShared(folder.Combine("t-summary.txt")));
            if (spinsBeforeCancel > 0) {
                Assert.Equal(spinsBeforeCancel + 1, TestFiles.ReadSharedLines(folder.Combine("t-game.csv")).Length);
            }
        }

        // cancels after the given number of spins, like Ctrl+C in the CLI
        private sealed class CancelingRecorder : GameRecorderBase {
            private readonly CancellationTokenSource _cts;
            private int _spinsLeft;
            public CancelingRecorder(CancellationTokenSource cts, int spins) {
                _cts = cts;
                _spinsLeft = spins;
                if (spins == 0) { cts.Cancel(); }
            }
            public override bool IsBankrupt => false;
            public override void RecordSpin(GameCell cell) {
                if (--_spinsLeft == 0) { _cts.Cancel(); }
            }
        }
    }
}
