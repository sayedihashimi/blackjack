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
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;


namespace SayedHa.Blackjack.Shared.Roulette {
    public class GameSettings {
        public GameSettings() {
            SetRouletteType(RouletteType.American);
        }
        // array because some games have 0,0 + 00 and 0 + 00 + OTHER
        [JsonIgnore]
        public string[] SpecialCells { get; set; } = new string[2] { "0", "00" };
        public int NumberOfSpins { get; set; } = 100;
        public bool EnableConsoleLogger { get; set; } = false;
        public bool EnableCsvFileOutput { get; set; } = false;
        public bool EnableNumberDetails { get; set; } = false;
        public bool EnableMartingale { get; set; } = false;
        public bool EnableBondMartingale { get; set; } = false;
        public bool EnableGreen { get; set; }
        private RouletteType _rouletteType = RouletteType.American;
        // [JsonConverter(typeof(StringEnumConverter))]
        public RouletteType RouletteType {
            get => _rouletteType;
            set => SetRouletteType(value);
        }
        public bool StopWhenBankrupt { get; set; } = true;
        public long InitialBankroll { get; set; }
        public int MinimumBet { get; set; } = 1;
        public long MaximumBet { get; set; } = 50000;
        public bool AllowNegativeBankroll { get; set; }
        /// <summary>
        /// Seed for the random number generator. When set, a run can be reproduced exactly.
        /// </summary>
        public int? Seed { get; set; }

        /// <summary>
        /// What a winning bet that covers all the green cells pays, to 1.
        /// 17 for American (0/00 split), 35 for European (single 0).
        /// Never less than 1, so a custom wheel with no green cells, or a lot of them, still gives a usable payout.
        /// </summary>
        public int GetGreenPayoutMultiplier() =>
            SpecialCells is { Length: > 0 } ? Math.Max(1, 36 / SpecialCells.Length - 1) : 1;

        public void SetRouletteType(RouletteType rouletteType) {
            _rouletteType = rouletteType;
            switch (rouletteType) {
                case RouletteType.American:
                    SpecialCells = new string[2] { "0", "00" };
                    break;
                case RouletteType.European:
                    SpecialCells = new string[1] { "0" };
                    break;
                case RouletteType.Custom:
                    Console.Error.WriteLine($"For RouletteType.Custom call SetCustomRouletteType");
                    break;
                // throw new ArgumentOutOfRangeException($"For RouletteType.Custom call SetCustomRouletteType");
                default:
                    throw new ArgumentOutOfRangeException(nameof(rouletteType));
            }
        }
        public void SetCustomRouletteType(string[] specialCells) {
            RouletteType = RouletteType.Custom;
            SpecialCells = specialCells;
        }
    }

    public interface IGameSettingsFactory {
        string GetJsonFor(GameSettings settings);
        Task<GameSettings?> ReadFromJsonFileAsync(string filepath);
        Task SaveSettingsToJsonFileAsync(string filepath, GameSettings settings);
    }

    public class GameSettingsFactory : IGameSettingsFactory {

        /// <summary>
        /// The options the settings files are written and read with.
        /// </summary>
        public static JsonSerializerOptions JsonOptions { get; } = new JsonSerializerOptions {
            Converters ={
                new JsonStringEnumConverter()
            }
        };
        private JsonSerializerOptions _options = JsonOptions;

        public async Task SaveSettingsToJsonFileAsync(string filepath, GameSettings settings) {
            using FileStream createStream = File.Create(filepath);
            await JsonSerializer.SerializeAsync<GameSettings>(createStream, settings, _options);
            await createStream.FlushAsync();
        }
        public async Task<GameSettings?> ReadFromJsonFileAsync(string filepath) {
            Debug.Assert(!string.IsNullOrEmpty(filepath));
            using FileStream readStream = File.OpenRead(filepath);
            try {
                Console.WriteLine($"Reading settings file from '{filepath}'");
                return await JsonSerializer.DeserializeAsync<GameSettings>(readStream, _options);
            }
            catch (Exception ex) {
                Console.WriteLine($"Error reading settings file at '{filepath}'. Error:\n{ex}");
                return null;
            }
        }

        public string GetJsonFor(GameSettings settings) =>
           JsonSerializer.Serialize(settings);
    }
}
