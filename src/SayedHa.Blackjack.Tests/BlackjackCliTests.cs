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
using Microsoft.Extensions.Options;
using SayedHa.Blackjack.Cli;
using SayedHa.Blackjack.Shared;
using SayedHa.Blackjack.Tests.TestSupport;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace SayedHa.Blackjack.Tests {
    /// <summary>
    /// Runs the blackjack CLI from its arguments, the way a user does. These tests do not depend
    /// on the System.CommandLine API, so they stay the same when the CLI moves to a newer
    /// System.CommandLine. The play command is interactive, so only its help and option checks are covered here;
    /// ConsoleGameTests plays whole sessions.
    /// </summary>
    [Collection(ConsoleCollection.Name)]
    public class BlackjackCliTests {
        private readonly ConsoleReporter _reporter = new ConsoleReporter();

        private async Task<(int exitCode, string output)> RunAsync(params string[] args) {
            var appSettings = new BlackjackAppSettings { UseRandomNumberGenerator = false };
            var program = new BlackjackProgram(
                Options.Create(appSettings),
                new AnalyzeCommand(_reporter),
                new PlayCommand(_reporter, appSettings));

            using var console = new ConsoleCapture();
            var exitCode = await program.Execute(args);
            return (exitCode, console.Out);
        }

        [Fact]
        public async Task Test_Help_ListsCommands() {
            var (exitCode, output) = await RunAsync("--help");

            Assert.Equal(0, exitCode);
            Assert.Contains("analyze", output);
            Assert.Contains("play", output);
        }

        [Fact]
        public async Task Test_AnalyzeHelp_ListsOptions() {
            var (exitCode, output) = await RunAsync("analyze", "--help");

            Assert.Equal(0, exitCode);
            foreach (var option in new[] {
                "--numGamesToPlay", "--outputPath", "--enableConsoleLogger", "--enableFileLogger",
                "--enableMultiThread", "--blackjackPlayerSettingsFilepath", "--verbose" }) {
                Assert.Contains(option, output);
            }
        }

        [Fact]
        public async Task Test_PlayHelp_ListsOptions() {
            var (exitCode, output) = await RunAsync("play", "--help");

            Assert.Equal(0, exitCode);
            Assert.Contains("Play blackjack", output);
            foreach (var option in new[] {
                "--decks", "--bankroll", "--bet", "--hints", "--no-hints", "--show-count", "--no-show-count",
                "--fast", "--no-fast", "--setup", "--verbose" }) {
                Assert.Contains(option, output);
            }
        }

        [Theory]
        [InlineData("--decks", "3", "--decks must be 2, 4, 6, 8 or 10.")]
        [InlineData("--bankroll", "0", "--bankroll must be at least 5.")]
        [InlineData("--bet", "7", "--bet must be a multiple of 5, at least 5.")]
        [InlineData("--hints", "--no-hints", "Use --hints or --no-hints, not both.")]
        [InlineData("--fast", "--no-fast", "Use --fast or --no-fast, not both.")]
        public async Task Test_Play_RejectsInvalidOptions(string option, string value, string expectedError) {
            var appSettings = new BlackjackAppSettings { UseRandomNumberGenerator = false };
            var program = new BlackjackProgram(Options.Create(appSettings), new AnalyzeCommand(_reporter), new PlayCommand(_reporter, appSettings));

            using var console = new ConsoleCapture();
            var exitCode = await program.Execute(new[] { "play", option, value });

            Assert.NotEqual(0, exitCode);
            Assert.Contains(expectedError, console.Error + console.Out);
        }

        [Fact]
        public async Task Test_UnknownCommand_Fails() {
            var (exitCode, _) = await RunAsync("deal");

            Assert.NotEqual(0, exitCode);
        }

        [Fact]
        public async Task Test_Analyze_RejectsNonNumericGameCount() {
            var (exitCode, _) = await RunAsync("analyze", "--numGamesToPlay", "lots", "--enableConsoleLogger", "false");

            Assert.NotEqual(0, exitCode);
        }

        [Fact]
        public async Task Test_Analyze_WritesOneLogPerStrategy() {
            using var folder = new TempFolder();

            var (exitCode, _) = await RunAsync("analyze", "--numGamesToPlay", "3", "--outputPath", folder.FullPath,
                "--enableConsoleLogger", "false", "--enableFileLogger", "true");

            Assert.Equal(0, exitCode);
            // the analyzer writes into a new folder named after the current time
            var runFolder = Assert.Single(Directory.GetDirectories(folder.FullPath));
            var logs = Directory.GetFiles(runFolder, "game.*.log");
            Assert.NotEmpty(logs);
            Assert.All(logs, log => {
                var text = TestFiles.ReadShared(log);
                Assert.Contains("Playing 3 games with strategy", text);
                Assert.Contains("Game 3", text);
                Assert.DoesNotContain("Game 4", text);
            });
        }

        [Fact]
        public async Task Test_Analyze_DefaultsToTenGames() {
            using var folder = new TempFolder();

            var (exitCode, _) = await RunAsync("analyze", "--outputPath", folder.FullPath, "--enableConsoleLogger", "false");

            Assert.Equal(0, exitCode);
            // file logging is on by default
            var runFolder = Assert.Single(Directory.GetDirectories(folder.FullPath));
            var log = Directory.GetFiles(runFolder, "game.*.log").First();
            Assert.Contains("Playing 10 games with strategy", TestFiles.ReadShared(log));
        }

        [Fact]
        public async Task Test_Analyze_ConsoleLoggerWritesToConsole() {
            var (exitCode, output) = await RunAsync("analyze", "--numGamesToPlay", "1", "--enableFileLogger", "false");

            Assert.Equal(0, exitCode);
            Assert.Contains("Playing 1 games with strategy", output);
        }

        [Fact]
        public async Task Test_Analyze_MultiThread() {
            using var folder = new TempFolder();

            var (exitCode, _) = await RunAsync("analyze", "--numGamesToPlay", "2", "--outputPath", folder.FullPath,
                "--enableConsoleLogger", "false", "--enableMultiThread", "true");

            Assert.Equal(0, exitCode);
            var runFolder = Assert.Single(Directory.GetDirectories(folder.FullPath));
            Assert.NotEmpty(Directory.GetFiles(runFolder, "game.*.log"));
        }

        [Fact]
        public async Task Test_Analyze_VerboseSetsReporter() {
            var (exitCode, _) = await RunAsync("analyze", "--numGamesToPlay", "1", "--enableConsoleLogger", "false",
                "--enableFileLogger", "false", "--verbose", "true");

            Assert.Equal(0, exitCode);
            Assert.True(_reporter.EnableVerbose);
        }
    }
}
