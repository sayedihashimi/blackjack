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
using SayedHa.Blackjack.Cli;
using SayedHa.Blackjack.Cli.Play;
using SayedHa.Blackjack.Tests.TestSupport;
using System.IO;
using Xunit;

namespace SayedHa.Blackjack.Tests {
    public class PlaySettingsTests {
        [Fact]
        public void Test_Load_NoFile_ReturnsTheDefaults() {
            using var folder = new TempFolder();
            var file = new PlaySettingsFile(folder.Combine("play.settings.json"));

            var settings = file.Load(out var warning);

            Assert.Null(warning);
            Assert.Equal(6, settings.Decks);
            Assert.Equal(1000, settings.Bankroll);
            Assert.False(settings.Hints);
            Assert.False(settings.ShowCount);
            Assert.False(settings.Fast);
            Assert.Null(settings.Bet);
            Assert.Equal(5, settings.StartingBet);
        }

        [Fact]
        public void Test_SaveAndLoad_RoundTrips() {
            using var folder = new TempFolder();
            var file = new PlaySettingsFile(Path.Combine(folder.FullPath, "sub", "play.settings.json"));
            var expected = new PlaySettings { Decks = 2, Bankroll = 10000, Hints = true, ShowCount = true, Bet = 100, Fast = true };

            Assert.Null(file.Save(expected));
            var settings = file.Load(out var warning);

            Assert.Null(warning);
            Assert.Equal(expected, settings);
        }

        [Fact]
        public void Test_Load_BadJson_ReturnsTheDefaultsWithAWarning() {
            using var folder = new TempFolder();
            var path = folder.Combine("play.settings.json");
            File.WriteAllText(path, "{ not json");

            var settings = new PlaySettingsFile(path).Load(out var warning);

            Assert.Equal(new PlaySettings(), settings);
            Assert.Contains(path, warning);
        }

        [Fact]
        public void Test_Load_OutOfRangeValues_AreReplacedWithTheDefaults() {
            using var folder = new TempFolder();
            var path = folder.Combine("play.settings.json");
            File.WriteAllText(path, """{ "Decks": 3, "Bankroll": 2, "Bet": 7, "Hints": true }""");

            var settings = new PlaySettingsFile(path).Load(out var warning);

            Assert.Null(warning);
            Assert.Equal(new PlaySettings { Hints = true }, settings);
        }

        [Fact]
        public void Test_CommandLineOptions_OverrideTheSavedSettings() {
            var saved = new PlaySettings { Decks = 2, Bankroll = 10000, Hints = true, Bet = 50 };
            var options = new PlayCommand.PlayCommandOptions { Decks = 8, Hints = false, Fast = true };

            var settings = options.ApplyTo(saved);

            Assert.True(options.HasSettings);
            Assert.Equal(new PlaySettings { Decks = 8, Bankroll = 10000, Hints = false, Bet = 50, Fast = true }, settings);
            Assert.False(new PlayCommand.PlayCommandOptions { Setup = true }.HasSettings);
        }
    }
}
