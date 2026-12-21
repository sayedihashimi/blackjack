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
using Newtonsoft.Json;
using SayedHa.Blackjack.Shared.Roulette;
using System;
using System.Collections.Generic;
using System.CommandLine;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reflection;
using System.Runtime.Versioning;
using SayedHa.Blackjack.Shared;

namespace SayedHa.Roulette.Cli {
    public class ConfigCommand : CommandBase {
        private readonly IReporter _reporter;
        private readonly IDefaultGameSettingsFile _defaultGameSettingsFile;

        public ConfigCommand(IReporter reporter, IDefaultGameSettingsFile defaultGameSettingsFile) {
            _reporter = reporter;
            _defaultGameSettingsFile = defaultGameSettingsFile;
        }

        public override Command CreateCommand() {
            var rouletteType = OptionRouletteType();
            var initialBankroll = OptionInitialBankroll();
            var numSpins = OptionNumberOfSpins();
            var minBet = OptionMinBet();
            var maxBet = OptionMaxBet();
            var stopWhenBankrupt = OptionStopWhenBankrupt();
            var enableReportNumberDetails = EnableReportNumberDetails();
            var enablePlayerMartingale = EnablePlayerMartingale();
            var enablePlayerBondMartingale = EnablePlayerBondMartingale();
            var enablePlayerGreen = EnablePlayerGreen();
            var enableConsoleLogger = EnableConsoleLogger();
            var enableCsvFileOutput = EnableCsvFileOutput();
            var printSettings = OptionPrintSettings();
            var verbose = OptionVerbose();

            var command = new Command(name: "config", description: "enables you to set config settings that will be persisted in a temp file") {
                rouletteType,
                initialBankroll,
                numSpins,
                minBet,
                maxBet,
                stopWhenBankrupt,
                enableReportNumberDetails,
                enablePlayerMartingale,
                enablePlayerBondMartingale,
                enablePlayerGreen,
                enableConsoleLogger,
                enableCsvFileOutput,
                printSettings,
                verbose,
            };
            command.SetAction(parseResult => SaveConfigAsync(new ConfigCommandArgs {
                rouletteType = parseResult.GetValue(rouletteType),
                initialBankroll = GetValueIfPassed(parseResult, initialBankroll),
                numSpins = GetValueIfPassed(parseResult, numSpins),
                minBet = GetValueIfPassed(parseResult, minBet),
                maxBet = GetValueIfPassed(parseResult, maxBet),
                stopWhenBankrupt = GetValueIfPassed(parseResult, stopWhenBankrupt),
                enableReportNumberDetails = GetValueIfPassed(parseResult, enableReportNumberDetails),
                enablePlayerMartingale = GetValueIfPassed(parseResult, enablePlayerMartingale),
                enablePlayerBondMartingale = GetValueIfPassed(parseResult, enablePlayerBondMartingale),
                enablePlayerGreen = GetValueIfPassed(parseResult, enablePlayerGreen),
                enableConsoleLogger = GetValueIfPassed(parseResult, enableConsoleLogger),
                enableCsvFileOutput = GetValueIfPassed(parseResult, enableCsvFileOutput),
                printSettings = GetValueIfPassed(parseResult, printSettings),
                verbose = GetValueIfPassed(parseResult, verbose),
            }));
            return command;
        }

        // Only the values that are passed in change; the others keep their saved values.
        private async Task SaveConfigAsync(ConfigCommandArgs config) {
            var settings = await _defaultGameSettingsFile.GetOrCreateGameSettingsFileAsync();
            // only set properties which have a non-null value
            if(config.rouletteType != null) {
                if(!Enum.TryParse(config.rouletteType,out RouletteType rouletteTypeConverted)) {
                    throw new ArgumentOutOfRangeException(nameof(config.rouletteType));
                }
                settings.RouletteType = rouletteTypeConverted;
            }
            settings.InitialBankroll = config.initialBankroll ?? settings.InitialBankroll;
            settings.NumberOfSpins = config.numSpins ?? settings.NumberOfSpins;
            settings.MinimumBet = config.minBet ?? settings.MinimumBet;
            settings.MaximumBet = config.maxBet ?? settings.MaximumBet;
            settings.StopWhenBankrupt = config.stopWhenBankrupt ?? settings.StopWhenBankrupt;
            settings.EnableNumberDetails = config.enableReportNumberDetails ?? settings.EnableNumberDetails;
            settings.EnableMartingale = config.enablePlayerMartingale ?? settings.EnableMartingale;
            settings.EnableBondMartingale = config.enablePlayerBondMartingale ?? settings.EnableBondMartingale;
            settings.EnableGreen = config.enablePlayerGreen ?? settings.EnableGreen;
            settings.EnableConsoleLogger = config.enableConsoleLogger ?? settings.EnableConsoleLogger;
            settings.EnableCsvFileOutput = config.enableCsvFileOutput ?? settings.EnableCsvFileOutput;

            // save the settings now
            await _defaultGameSettingsFile.SaveGameSettingsConfigAsync(settings);

            var wasSettingPassed = config.rouletteType != null || config.initialBankroll != null || config.numSpins != null ||
                                    config.minBet != null || config.maxBet != null || config.stopWhenBankrupt != null ||
                                    config.enableReportNumberDetails != null || config.enablePlayerMartingale != null ||
                                    config.enablePlayerBondMartingale != null || config.enablePlayerGreen != null ||
                                    config.enableConsoleLogger != null || config.enableCsvFileOutput != null;
            if (wasSettingPassed) {
                _reporter.WriteLine($"settings saved");
            }

            if (config.printSettings != null && (bool)config.printSettings) {
                _reporter.WriteLine($"settings:\n{new GameSettingsFactory().GetJsonFor(settings)}");
            }

        }

        public Option<int> OptionNumberOfSpins() =>
            new Option<int>("--numSpins") {
                Description = "number of spins"
            };
        public Option<long> OptionInitialBankroll() =>
            new Option<long>("--initialBankroll") {
                Description = "initial bankroll (amount of money to play)"
            };
        // Option with a value that needs to be selected from a list of allowed values.
        public Option<string> OptionRouletteType() {
            var opt = new Option<string>("--rouletteType");
            opt.AcceptOnlyFromAmong("American", "European");
            return opt;
        }
        public Option<int> OptionMinBet() =>
            new Option<int>("--minBet") {
                Description = "minimum bet for the table"
            };

        public Option<int> OptionMaxBet() =>
            new Option<int>("--maxBet") {
                Description = "maximum bet for the table"
            };
        public Option<bool> OptionStopWhenBankrupt() =>
            new Option<bool>("--stopWhenBankrupt") {
                Description = "stop when the bankroll gets to zero"
            };
        public Option<bool> EnableReportNumberDetails() =>
            new Option<bool>("--enableReportNumberDetails") {
                Description = "if true number details will be include when executed"
            };
        public Option<bool> EnablePlayerMartingale() =>
            new Option<bool>("--enablePlayerMartingale") {
                Description = "sets the default value if the martingale player will be used"
            };
        public Option<bool> EnablePlayerBondMartingale() =>
            new Option<bool>("--enablePlayerBondMartingale") {
                Description = "sets the default value if the bond margingale player will be used"
            };
        public Option<bool> EnablePlayerGreen() =>
            new Option<bool>("--enablePlayerGreen") {
                Description = "sets the default value if the green player will be used"
            };

        public Option<bool> EnableConsoleLogger() =>
            new Option<bool>("--enableConsoleLogger") {
                Description = "sets the default value if the console logger will be enabled"
            };
        public Option<bool> EnableCsvFileOutput() =>
            new Option<bool>("--enableCsvFileOutput") {
                Description = "sets the default value if the CSV file output will be enabled"
            };
        public Option<bool> OptionPrintSettings() =>
            new Option<bool>("--printSettings") {
                Description = "settings will be printed out"
            };

        internal class ConfigCommandArgs {
            public string rouletteType { get; set; }
            public long? initialBankroll { get; set; }
            public int? numSpins { get; set; }
            public int? minBet { get; set; }
            public int? maxBet { get; set; }
            public bool? stopWhenBankrupt { get; set; }
            public bool? enableReportNumberDetails { get; set; }
            public bool? enablePlayerMartingale { get; internal set; }
            public bool? enablePlayerBondMartingale { get; internal set; }
            public bool? enablePlayerGreen { get; internal set; }
            public bool? enableConsoleLogger { get; internal set; }
            public bool? enableCsvFileOutput { get; internal set; }
            public bool? printSettings { get; internal set; }
            public bool? verbose { get; set; }
        }
    }
}
