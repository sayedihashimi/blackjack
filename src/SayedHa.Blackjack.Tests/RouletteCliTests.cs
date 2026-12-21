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
using SayedHa.Roulette.Cli;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace SayedHa.Blackjack.Tests {
    /// <summary>
    /// Runs the roulette CLI from its arguments, the way a user does, and checks what each
    /// command did. These tests do not depend on the System.CommandLine API, so they stay the
    /// same when the CLI moves to a newer System.CommandLine.
    /// </summary>
    [Collection(ConsoleCollection.Name)]
    public class RouletteCliTests : IDisposable {
        private readonly TempFolder _folder = new TempFolder();
        private readonly RecordingReporter _reporter = new RecordingReporter();
        private readonly DefaultGameSettingsFile _settingsFile;

        public RouletteCliTests() {
            _settingsFile = new DefaultGameSettingsFile(_reporter, new GameSettingsFactory()) {
                SettingsFilePath = Path.Combine(_folder.FullPath, "settings", "roulette.settings.json")
            };
        }

        public void Dispose() => _folder.Dispose();

        private async Task<int> RunAsync(params string[] args) {
            using var console = new ConsoleCapture();
            var exitCode = await new RouletteCliProgram(_reporter, _settingsFile).Execute(args);
            ConsoleOut = console.Out;
            ConsoleError = console.Error;
            return exitCode;
        }

        private string ConsoleOut { get; set; } = string.Empty;
        private string ConsoleError { get; set; } = string.Empty;

        private Task<GameSettings?> ReadSavedSettingsAsync() =>
            new GameSettingsFactory().ReadFromJsonFileAsync(_settingsFile.SettingsFilePath);

        // ---------------------------------------------------------------- help and errors

        [Fact]
        public async Task Test_Help_ListsCommands() {
            var exitCode = await RunAsync("--help");

            Assert.Equal(0, exitCode);
            Assert.Contains("simulate", ConsoleOut);
            Assert.Contains("config", ConsoleOut);
        }

        [Fact]
        public async Task Test_SimulateHelp_ListsOptions() {
            var exitCode = await RunAsync("simulate", "--help");

            Assert.Equal(0, exitCode);
            foreach (var option in new[] {
                "--output-path", "--filename-prefix", "--settings-file-path", "--number-of-spins", "--roulette-type",
                "--enable-csv-output", "--enable-number-details", "--enable-console-logger", "--enable-martingale",
                "--enable-bond-martingale", "--enable-green", "--enable-stop-when-bankrupt", "--initial-bankroll",
                "--minimum-bet", "--maximum-bet", "--allow-negative-bankroll", "--seed", "--verbose" }) {
                Assert.Contains(option, ConsoleOut);
            }
        }

        [Fact]
        public async Task Test_ConfigHelp_ListsOptions() {
            var exitCode = await RunAsync("config", "--help");

            Assert.Equal(0, exitCode);
            foreach (var option in new[] {
                "--rouletteType", "--initialBankroll", "--numSpins", "--minBet", "--maxBet", "--stopWhenBankrupt",
                "--enableReportNumberDetails", "--enablePlayerMartingale", "--enablePlayerBondMartingale",
                "--enablePlayerGreen", "--enableConsoleLogger", "--enableCsvFileOutput", "--printSettings", "--verbose" }) {
                Assert.Contains(option, ConsoleOut);
            }
        }

        [Fact]
        public async Task Test_UnknownCommand_Fails() {
            var exitCode = await RunAsync("spin");

            Assert.NotEqual(0, exitCode);
        }

        // ---------------------------------------------------------------- config

        [Fact]
        public async Task Test_Config_SavesPassedValues() {
            var exitCode = await RunAsync("config", "--numSpins", "500", "--initialBankroll", "2500",
                "--enableCsvFileOutput", "true", "--enablePlayerMartingale", "true", "--stopWhenBankrupt", "false");

            Assert.Equal(0, exitCode);
            var settings = await ReadSavedSettingsAsync();
            Assert.NotNull(settings);
            Assert.Equal(500, settings!.NumberOfSpins);
            Assert.Equal(2500, settings.InitialBankroll);
            Assert.True(settings.EnableCsvFileOutput);
            Assert.True(settings.EnableMartingale);
            Assert.False(settings.StopWhenBankrupt);
            Assert.False(settings.EnableGreen);
        }

        [Fact]
        public async Task Test_Config_KeepsValuesNotPassed() {
            Assert.Equal(0, await RunAsync("config", "--numSpins", "42", "--initialBankroll", "7", "--minBet", "3", "--maxBet", "90"));
            Assert.Equal(0, await RunAsync("config", "--enablePlayerGreen", "true"));

            var settings = await ReadSavedSettingsAsync();
            Assert.Equal(42, settings!.NumberOfSpins);
            Assert.Equal(7, settings.InitialBankroll);
            Assert.Equal(3, settings.MinimumBet);
            Assert.Equal(90, settings.MaximumBet);
            Assert.True(settings.EnableGreen);
        }

        [Fact]
        public async Task Test_Config_SavesMinAndMaxBet() {
            Assert.Equal(0, await RunAsync("config", "--minBet", "25", "--maxBet", "500"));

            var settings = await ReadSavedSettingsAsync();
            Assert.Equal(25, settings!.MinimumBet);
            Assert.Equal(500, settings.MaximumBet);
        }

        [Fact]
        public async Task Test_Config_ReportsSettingsSavedOnlyWhenASettingIsPassed() {
            Assert.Equal(0, await RunAsync("config", "--minBet", "25"));
            Assert.Contains("settings saved", _reporter.Lines);

            _reporter.Lines.Clear();
            Assert.Equal(0, await RunAsync("config", "--printSettings", "true"));
            Assert.DoesNotContain("settings saved", _reporter.Lines);
        }

        [Fact]
        public async Task Test_Config_KeepsBooleanValuesNotPassed() {
            Assert.Equal(0, await RunAsync("config", "--enablePlayerGreen", "true"));
            Assert.Equal(0, await RunAsync("config", "--enableConsoleLogger", "true"));

            var settings = await ReadSavedSettingsAsync();
            Assert.True(settings!.EnableGreen);
            Assert.True(settings.EnableConsoleLogger);
        }

        [Fact]
        public async Task Test_Config_BooleanOptionWithoutValueMeansTrue() {
            Assert.Equal(0, await RunAsync("config", "--enablePlayerBondMartingale"));

            var settings = await ReadSavedSettingsAsync();
            Assert.True(settings!.EnableBondMartingale);
        }

        [Theory]
        [InlineData("American")]
        [InlineData("European")]
        public async Task Test_Config_SetsRouletteType(string rouletteType) {
            Assert.Equal(0, await RunAsync("config", "--rouletteType", rouletteType));

            var settings = await ReadSavedSettingsAsync();
            Assert.Equal(Enum.Parse<RouletteType>(rouletteType), settings!.RouletteType);
        }

        [Fact]
        public async Task Test_Config_RejectsUnknownRouletteType() {
            var exitCode = await RunAsync("config", "--rouletteType", "Martian");

            Assert.NotEqual(0, exitCode);
            Assert.False(File.Exists(_settingsFile.SettingsFilePath));
        }

        [Fact]
        public async Task Test_Config_RejectsNonNumericSpins() {
            var exitCode = await RunAsync("config", "--numSpins", "lots");

            Assert.NotEqual(0, exitCode);
            Assert.False(File.Exists(_settingsFile.SettingsFilePath));
        }

        [Fact]
        public async Task Test_Config_PrintSettings() {
            Assert.Equal(0, await RunAsync("config", "--numSpins", "123", "--printSettings", "true"));

            var printed = string.Join("\n", _reporter.Lines);
            Assert.Contains("settings:", printed);
            Assert.Contains("123", printed);
        }

        [Fact]
        public async Task Test_Config_ReportsWhenNoSettingsFileExists() {
            Assert.Equal(0, await RunAsync("config", "--numSpins", "5"));

            Assert.Contains(_reporter.Lines, line => line.StartsWith("No settings file found at"));
            Assert.True(File.Exists(_settingsFile.SettingsFilePath));
        }

        // ---------------------------------------------------------------- simulate

        private string[] SimulateArgs(params string[] extra) =>
            new[] { "simulate", "--output-path", _folder.FullPath, "--filename-prefix", "t-" }.Concat(extra).ToArray();

        private string[] OutputFiles() =>
            Directory.GetFiles(_folder.FullPath).Select(f => Path.GetFileName(f)!).OrderBy(f => f).ToArray();

        [Fact]
        public async Task Test_Simulate_WritesCsvForEachSpin() {
            var exitCode = await RunAsync(SimulateArgs("--number-of-spins", "37", "--enable-csv-output", "true"));

            Assert.Equal(0, exitCode);
            Assert.Equal(new[] { "t-game.csv", "t-stats.csv", "t-summary.txt" }, OutputFiles());
            Assert.Equal(38, TestFiles.ReadSharedLines(Path.Combine(_folder.FullPath, "t-game.csv")).Length);
            Assert.Contains("num spins: 37", ConsoleOut);
        }

        [Fact]
        public async Task Test_Simulate_DefaultsTo100Spins() {
            // --number-of-spins has no default on the option, so the GameSettings default applies
            var exitCode = await RunAsync(SimulateArgs("--enable-csv-output", "true"));

            Assert.Equal(0, exitCode);
            Assert.Equal(101, TestFiles.ReadSharedLines(Path.Combine(_folder.FullPath, "t-game.csv")).Length);
        }

        [Fact]
        public async Task Test_Simulate_WithoutCsvWritesOnlySummary() {
            var exitCode = await RunAsync(SimulateArgs("--number-of-spins", "10"));

            Assert.Equal(0, exitCode);
            Assert.Equal(new[] { "t-summary.txt" }, OutputFiles());
        }

        [Fact]
        public async Task Test_Simulate_EnablesEachPlayStyle() {
            var exitCode = await RunAsync(SimulateArgs("--number-of-spins", "20",
                "--enable-martingale", "true", "--enable-bond-martingale", "true", "--enable-green", "true",
                "--enable-number-details", "true", "--initial-bankroll", "500", "--minimum-bet", "5", "--maximum-bet", "40"));

            Assert.Equal(0, exitCode);
            Assert.Equal(new[] {
                "t-bondmartingale-details.csv", "t-bondmartingale.txt",
                "t-green-details.csv", "t-green.txt",
                "t-greenagro-details.csv", "t-greenagro.txt",
                "t-martingale-Black-details.csv", "t-martingale-Black.txt", "t-martingale-Red.txt",
                "t-number-details.csv", "t-number-details.txt",
                "t-summary.txt",
            }, OutputFiles());

            var martingale = TestFiles.ReadShared(Path.Combine(_folder.FullPath, "t-martingale-Black.txt"));
            Assert.Contains("  initial bet:                       $5", martingale);
            Assert.Contains("  initial bankroll:                  $500", martingale);

            var bets = TestFiles.ReadSharedLines(Path.Combine(_folder.FullPath, "t-martingale-Black-details.csv"))
                .Skip(1)
                .Select(line => long.Parse(line.Split(',')[3]));
            Assert.All(bets, bet => Assert.InRange(bet, 0, 40));
        }

        [Fact]
        public async Task Test_Simulate_VerboseWritesOptions() {
            var exitCode = await RunAsync(SimulateArgs("--number-of-spins", "3", "--minimum-bet", "7", "--verbose", "true"));

            Assert.Equal(0, exitCode);
            Assert.True(_reporter.EnableVerbose);
            Assert.Contains($"outputPath: {_folder.FullPath}", _reporter.Lines);
            Assert.Contains("filename prefix: t-", _reporter.Lines);
            Assert.Contains("num spins: 3", _reporter.Lines);
            Assert.Contains("min bet: 7", _reporter.Lines);
            Assert.Contains("roulette type: American", _reporter.Lines);
        }

        [Fact]
        public async Task Test_Simulate_RejectsUnknownRouletteType() {
            var exitCode = await RunAsync(SimulateArgs("--roulette-type", "Martian"));

            Assert.NotEqual(0, exitCode);
            Assert.Empty(OutputFiles());
        }

        [Fact]
        public async Task Test_Simulate_EuropeanHasNoDoubleZero() {
            var exitCode = await RunAsync(SimulateArgs("--number-of-spins", "2000", "--enable-csv-output", "true", "--roulette-type", "European"));

            Assert.Equal(0, exitCode);
            var cells = GameCells();
            Assert.Contains("0", cells);
            Assert.DoesNotContain("00", cells);
        }

        // the cells of t-game.csv, one per spin
        private string[] GameCells() =>
            TestFiles.ReadSharedLines(Path.Combine(_folder.FullPath, "t-game.csv")).Skip(1).Select(l => l.Split(',')[0]).ToArray();

        // writes a settings file outside the output folder and returns its path
        private string WriteSettingsFile(string json) {
            var path = Path.Combine(_folder.FullPath, "input", "simulate.settings.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json);
            return path;
        }

        // 2000 American spins with no 00 has a probability of about (37/38)^2000, so a 00 shows up
        private const string ManySpins = "2000";

        [Fact]
        public async Task Test_Simulate_UsesSettingsFilePath() {
            var path = WriteSettingsFile("""{ "NumberOfSpins": 50, "RouletteType": "European", "EnableCsvFileOutput": true }""");

            var exitCode = await RunAsync(SimulateArgs("--settings-file-path", path));

            Assert.Equal(0, exitCode);
            var cells = GameCells();
            Assert.Equal(50, cells.Length);
            Assert.DoesNotContain("00", cells);
        }

        [Fact]
        public async Task Test_Simulate_UsesSavedConfigSettings() {
            Assert.Equal(0, await RunAsync("config", "--rouletteType", "European"));

            var exitCode = await RunAsync(SimulateArgs("--number-of-spins", ManySpins, "--enable-csv-output", "true"));

            Assert.Equal(0, exitCode);
            Assert.DoesNotContain("00", GameCells());
        }

        [Fact]
        public async Task Test_Simulate_SettingsFileOverridesSavedConfig() {
            Assert.Equal(0, await RunAsync("config", "--rouletteType", "European", "--numSpins", "30"));
            // the file sets the type but not the number of spins, so the saved 30 spins still apply
            var path = WriteSettingsFile("""{ "RouletteType": "American", "EnableCsvFileOutput": true }""");

            var exitCode = await RunAsync(SimulateArgs("--settings-file-path", path));

            Assert.Equal(0, exitCode);
            Assert.Equal(30, GameCells().Length);
            Assert.Contains("roulette type: American", await VerboseRouletteTypeAsync("--settings-file-path", path));
        }

        [Fact]
        public async Task Test_Simulate_CommandLineOverridesSettingsFile() {
            var path = WriteSettingsFile("""{ "NumberOfSpins": 50, "RouletteType": "American", "EnableCsvFileOutput": true }""");

            var exitCode = await RunAsync(SimulateArgs("--settings-file-path", path, "--number-of-spins", ManySpins, "--roulette-type", "European"));

            Assert.Equal(0, exitCode);
            var cells = GameCells();
            Assert.Equal(2000, cells.Length);
            Assert.DoesNotContain("00", cells);
        }

        [Fact]
        public async Task Test_Simulate_MissingSettingsFileFails() {
            var exitCode = await RunAsync(SimulateArgs("--settings-file-path", Path.Combine(_folder.FullPath, "missing.json")));

            Assert.NotEqual(0, exitCode);
            Assert.Empty(OutputFiles());
        }

        [Fact]
        public async Task Test_Simulate_UsesSavedInitialBankroll() {
            Assert.Equal(0, await RunAsync("config", "--initialBankroll", "777"));

            Assert.Equal(0, await RunAsync(SimulateArgs("--number-of-spins", "5", "--enable-martingale", "true")));

            Assert.Contains("  initial bankroll:                  $777", TestFiles.ReadShared(Path.Combine(_folder.FullPath, "t-martingale-Black.txt")));
        }

        [Fact]
        public async Task Test_Simulate_DefaultInitialBankrollAfterConfigWithoutBankroll() {
            // config saves every setting, including the GameSettings default bankroll of 0
            Assert.Equal(0, await RunAsync("config", "--enablePlayerGreen", "true"));

            Assert.Equal(0, await RunAsync(SimulateArgs("--number-of-spins", "5", "--enable-martingale", "true")));

            Assert.Contains($"  initial bankroll:                  ${10000:N0}", TestFiles.ReadShared(Path.Combine(_folder.FullPath, "t-martingale-Black.txt")));
        }

        [Fact]
        public async Task Test_Simulate_DefaultInitialBankrollWithoutSettings() {
            Assert.Equal(0, await RunAsync(SimulateArgs("--number-of-spins", "5", "--enable-martingale", "true")));

            Assert.Contains($"  initial bankroll:                  ${10000:N0}",TestFiles.ReadShared(Path.Combine(_folder.FullPath, "t-martingale-Black.txt")));
        }

        [Fact]
        public async Task Test_Simulate_SameSeedGivesSameSpins() {
            Assert.Equal(0, await RunAsync(SimulateArgs("--number-of-spins", "200", "--enable-csv-output", "true", "--seed", "42")));
            var first = GameCells();
            Assert.Equal(0, await RunAsync(SimulateArgs("--number-of-spins", "200", "--enable-csv-output", "true", "--seed", "42")));
            var second = GameCells();
            Assert.Equal(0, await RunAsync(SimulateArgs("--number-of-spins", "200", "--enable-csv-output", "true", "--seed", "43")));
            var third = GameCells();

            Assert.Equal(first, second);
            Assert.NotEqual(first, third);
        }

        [Fact]
        public async Task Test_SimulateHelp_ShowsTheRealDefaultNumberOfSpins() {
            Assert.Equal(0, await RunAsync("simulate", "--help"));

            Assert.Contains("Default is 100.", ConsoleOut);
            Assert.DoesNotContain("10001", ConsoleOut);
        }

        // runs a short verbose simulation and returns the "roulette type:" line it logs
        private async Task<string> VerboseRouletteTypeAsync(params string[] extra) {
            _reporter.Lines.Clear();
            var args = new[] { "simulate", "--output-path", _folder.FullPath, "--filename-prefix", "v-" }
                .Concat(extra).Concat(new[] { "--number-of-spins", "1", "--verbose", "true" }).ToArray();
            var exitCode = await RunAsync(args);
            Assert.True(exitCode == 0, $"exit code {exitCode}: {ConsoleError}");
            return _reporter.Lines.Single(l => l.StartsWith("roulette type:"));
        }

        private sealed class RecordingReporter : SayedHa.Roulette.Cli.IReporter {
            private string _pending = string.Empty;
            public List<string> Lines { get; } = new List<string>();
            public bool EnableVerbose { get; set; }
            public void Write(string output) => _pending += output;
            public void WriteLine(string output) { Lines.Add(_pending + output); _pending = string.Empty; }
            public void WriteLine() => WriteLine(string.Empty);
            public void WriteLine(string output, string prefix) => WriteLine(prefix + output);
            public void WriteVerbose(string output) { if (EnableVerbose) { Write(output); } }
            public void WriteVerboseLine(string output, bool includePrefix = true) {
                if (EnableVerbose) { WriteLine(includePrefix ? "verbose: " + output : output); }
            }
            public void WriteVerboseLine() { if (EnableVerbose) { WriteLine(); } }
        }
    }
}
