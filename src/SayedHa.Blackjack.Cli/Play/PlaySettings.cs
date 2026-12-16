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
#nullable enable
using SayedHa.Blackjack.Shared.Betting;
using SayedHa.Blackjack.Shared.Play;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SayedHa.Blackjack.Cli.Play {
    /// <summary>
    /// The settings of blackjack play. They are remembered between sessions in <see cref="PlaySettingsFile"/>.
    /// </summary>
    public sealed record PlaySettings {
        public const int DefaultDecks = 6;
        public const int DefaultBankroll = 1000;

        public int Decks { get; init; } = DefaultDecks;
        public int Bankroll { get; init; } = DefaultBankroll;
        public bool Hints { get; init; }
        public bool ShowCount { get; init; }
        /// <summary>The bet for the first hand of a session. Null means the smallest bet.</summary>
        public int? Bet { get; init; }
        /// <summary>When true, the dealer's cards are dealt without a pause.</summary>
        public bool Fast { get; init; }

        [JsonIgnore]
        public int StartingBet => Bet ?? BetAmounts.MinimumBet;

        public static bool IsValidDecks(int decks) => TableSettings.DeckChoices.Contains(decks);
        public static bool IsValidBankroll(int bankroll) => bankroll >= BetAmounts.MinimumBet;
        public static bool IsValidBet(int bet) => bet >= BetAmounts.MinimumBet && bet % BetAmounts.MinimumBet == 0;

        /// <summary>Replaces values that are out of range, such as ones from an edited file, with the defaults.</summary>
        public PlaySettings Normalize() => this with {
            Decks = IsValidDecks(Decks) ? Decks : DefaultDecks,
            Bankroll = IsValidBankroll(Bankroll) ? Bankroll : DefaultBankroll,
            Bet = Bet is int bet && IsValidBet(bet) ? bet : null,
        };
    }

    /// <summary>
    /// Reads and saves <see cref="PlaySettings"/> in the user's profile folder, next to where
    /// roulette config saves its settings.
    /// </summary>
    public sealed class PlaySettingsFile {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        public PlaySettingsFile(string? filePath = null) {
            FilePath = filePath ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify),
                "sayedha.blackjack",
                "play.settings.json");
        }

        public string FilePath { get; }

        /// <summary>
        /// Returns the saved settings, or the defaults when there is no file. When the file can't
        /// be read, returns the defaults and sets <paramref name="warning"/>.
        /// </summary>
        public PlaySettings Load(out string? warning) {
            warning = null;
            if (!File.Exists(FilePath)) {
                return new PlaySettings();
            }
            try {
                var settings = JsonSerializer.Deserialize<PlaySettings>(File.ReadAllText(FilePath), JsonOptions);
                return (settings ?? new PlaySettings()).Normalize();
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) {
                warning = $"Couldn't read the settings in '{FilePath}', so the defaults are used. {ex.Message}";
                return new PlaySettings();
            }
        }

        /// <summary>Saves the settings. Returns a warning when they couldn't be saved, or null.</summary>
        public string? Save(PlaySettings settings) {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonOptions));
                return null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                return $"Couldn't save the settings to '{FilePath}'. {ex.Message}";
            }
        }
    }
}
