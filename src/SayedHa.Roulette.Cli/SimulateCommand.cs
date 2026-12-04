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
using System.CommandLine;
using System.Diagnostics;
using System.Drawing;

namespace SayedHa.Roulette.Cli {
    public class SimulateCommand : CommandBase {
        private IReporter _reporter;
        private readonly IDefaultGameSettingsFile _gameSettingsFile;

        public SimulateCommand(IReporter reporter, IDefaultGameSettingsFile gameSettingsFile) {
            _reporter = reporter;
            _gameSettingsFile = gameSettingsFile;
        }
        public override Command CreateCommand() {
            var outputPath = OptionOutputPath();
            var filenamePrefix = OptionFilenamePrefix();
            var settingsFilePath = OptionSettingsFilePath();
            var numberOfSpins = OptionNumberOfSpins();
            var rouletteType = OptionRouletteType();
            var enableCsvOutput = OptionEnableCsvOutput();
            var enableNumberDetails = OptionEnableNumberDetails();
            var enableConsoleLogger = OptionEnableConsoleLogger();
            var enableMartingale = OptionEnableMartingale();
            var enableBondMartingale = OptionEnableBondMartingale();
            var enableGreen = OptionEnableGreen();
            var stopWhenBankrupt = OptionStopWhenBankrupt();
            var initialBankroll = OptionInitialBankroll();
            var minimumBet = OptionMinimumBet();
            var maximumBet = OptionMaximumBet();
            var allowNegativeBankroll = OptionAllowNegativeBankroll();
            var verbose = OptionVerbose();

            var command = new Command(name: "simulate", description: "This can be used to simulate a large number of spins on a roulette wheel and play using various method. Reports will be generated in the output folder.") {
                outputPath,
                filenamePrefix,
                settingsFilePath,
                numberOfSpins,
                rouletteType,
                enableCsvOutput,
                enableNumberDetails,
                enableConsoleLogger,
                enableMartingale,
                enableBondMartingale,
                enableGreen,
                stopWhenBankrupt,
                initialBankroll,
                minimumBet,
                maximumBet,
                allowNegativeBankroll,
                verbose
            };
            command.SetAction(parseResult => ExecuteSimulateAsync(new SimulateCommandOptions {
                OutputPath = parseResult.GetValue(outputPath),
                FilenamePrefix = parseResult.GetValue(filenamePrefix),
                SettingsFilePath = parseResult.GetValue(settingsFilePath),
                NumberOfSpins = GetValueIfPassed(parseResult, numberOfSpins),
                RouletteType = parseResult.GetValue(rouletteType),
                EnableCsvOutput = GetValueIfPassed(parseResult, enableCsvOutput),
                EnableNumberDetails = GetValueIfPassed(parseResult, enableNumberDetails),
                EnableConsoleLogger = GetValueIfPassed(parseResult, enableConsoleLogger),
                EnableMartingale = GetValueIfPassed(parseResult, enableMartingale),
                EnableBondMartingale = GetValueIfPassed(parseResult, enableBondMartingale),
                EnableGreen = GetValueIfPassed(parseResult, enableGreen),
                EnableStopWhenBankrupt = GetValueIfPassed(parseResult, stopWhenBankrupt),
                InitialBankroll = parseResult.GetValue(initialBankroll),
                MinimumBet = GetValueIfPassed(parseResult, minimumBet),
                MaximumBet = GetValueIfPassed(parseResult, maximumBet),
                AllowNegativeBankroll = GetValueIfPassed(parseResult, allowNegativeBankroll),
                Verbose = parseResult.GetValue(verbose),
            }));
            return command;
        }

        private async Task ExecuteSimulateAsync(SimulateCommandOptions options) {
            _reporter.EnableVerbose = options.Verbose;

            if (options.RouletteType != RouletteType.American &&
                options.RouletteType != RouletteType.European) {
                throw new ArgumentException($"Value for roulette type must be '{RouletteType.American}' or '{RouletteType.European}'");
            }

            _reporter.WriteLine(_rouletteText);
            _reporter.WriteLine(string.Empty);
            if (options.Verbose) {
                WriteOptionsToLog(options);
            }

            var gameSettings = GetGameSettingsFrom(options);
            var watch = Stopwatch.StartNew();
            var gameController = new RouletteGameController(gameSettings, options.OutputPath, options.FilenamePrefix);
            await gameController.PlayAll();
            watch.Stop();
            Console.WriteLine($"num spins: {options.NumberOfSpins:N0}\ntime: {watch.Elapsed.TotalSeconds}\nfilenames: '{options.FilenamePrefix}*'");
        }

        private void WriteOptionsToLog(SimulateCommandOptions options) {
            _reporter.WriteLine($"outputPath: {options.OutputPath}");
            _reporter.WriteLine($"filename prefix: {options.FilenamePrefix}");
            _reporter.WriteLine($"settingsFilePath: {options.SettingsFilePath}");
            _reporter.WriteLine($"num spins: {options.NumberOfSpins}");
            _reporter.WriteLine($"roulette type: {options.RouletteType}");
            _reporter.WriteLine($"enableCsv: {options.EnableCsvOutput}");
            _reporter.WriteLine($"enableNumDetails: {options.EnableNumberDetails}");
            _reporter.WriteLine($"console logger: {options.EnableConsoleLogger}");
            _reporter.WriteLine($"martingale: {options.EnableMartingale}");
            _reporter.WriteLine($"bond martingale: {options.EnableBondMartingale}");
            _reporter.WriteLine($"green: {options.EnableGreen}");
            _reporter.WriteLine($"stop when bankrupt: {options.EnableStopWhenBankrupt}");
            _reporter.WriteLine($"initial bankroll: {options.InitialBankroll}");
            _reporter.WriteLine($"min bet: {options.MinimumBet}");
            _reporter.WriteLine($"max bet: {options.MaximumBet}");
            _reporter.WriteLine($"allow neg bankroll: {options.AllowNegativeBankroll}");
            _reporter.WriteLine($"verbose: {options.Verbose}");
        }

        protected GameSettings GetGameSettingsFrom(SimulateCommandOptions options) {
            var gameSettings = new GameSettings();

            if (options.NumberOfSpins != null && options.NumberOfSpins.HasValue) {
                gameSettings.NumberOfSpins = options.NumberOfSpins.Value;
            }
            if (options.EnableConsoleLogger != null && options.EnableConsoleLogger.HasValue) {
                gameSettings.EnableConsoleLogger = options.EnableConsoleLogger.Value;
            }
            if (options.EnableCsvOutput != null && options.EnableCsvOutput.HasValue) {
                gameSettings.EnableCsvFileOutput = options.EnableCsvOutput.Value;
            }
            if (options.EnableNumberDetails != null && options.EnableNumberDetails.HasValue) {
                gameSettings.EnableNumberDetails = options.EnableNumberDetails.Value;
            }
            if (options.EnableMartingale != null && options.EnableMartingale.HasValue) {
                gameSettings.EnableMartingale = options.EnableMartingale.Value;
            }
            if (options.EnableBondMartingale != null && options.EnableBondMartingale.HasValue) {
                gameSettings.EnableBondMartingale = options.EnableBondMartingale.Value;
            }
            if (options.EnableGreen != null && options.EnableGreen.HasValue) {
                gameSettings.EnableGreen = options.EnableGreen.Value;
            }
            if (options.EnableStopWhenBankrupt != null && options.EnableStopWhenBankrupt.HasValue) {
                gameSettings.StopWhenBankrupt = options.EnableStopWhenBankrupt.Value;
            }
            if (options.AllowNegativeBankroll != null && options.AllowNegativeBankroll.HasValue) {
                gameSettings.AllowNegativeBankroll = options.AllowNegativeBankroll.Value;
            }
            if (options.InitialBankroll != null && options.InitialBankroll.HasValue) {
                gameSettings.InitialBankroll = options.InitialBankroll.Value;
            }
            if (options.MinimumBet != null && options.MinimumBet.HasValue) {
                gameSettings.MinimumBet = options.MinimumBet.Value;
            }
            if (options.MaximumBet != null && options.MaximumBet.HasValue) {
                gameSettings.MaximumBet = options.MaximumBet.Value;
            }

            gameSettings.SetRouletteType(gameSettings.RouletteType);

            return gameSettings;
        }

        public class SimulateCommandOptions {
            public string SettingsFilePath { get; set; }
            public int? NumberOfSpins { get; set; }
            public RouletteType RouletteType { get; set; }
            public bool? EnableCsvOutput { get; set; }
            public bool? EnableNumberDetails { get; set; }
            public bool? EnableConsoleLogger { get; set; }
            public bool? EnableMartingale { get; set; }
            public bool? EnableBondMartingale { get; set; }
            public bool? EnableGreen { get; set; }
            public bool? EnableStopWhenBankrupt { get; set; }
            public string OutputPath { get; set; }
            public string FilenamePrefix { get; set; }
            public long? InitialBankroll { get; set; }
            public int? MinimumBet { get; set; }
            public long? MaximumBet { get; set; }
            public bool? AllowNegativeBankroll { get; set; }
            public bool Verbose { get; internal set; }
        }

        protected Option<string> OptionSettingsFilePath() =>
            new Option<string>("--settings-file-path") {
                Description = "Path to the roulette settings file (JSON) to configure how to play."
            };
        protected Option<int> OptionNumberOfSpins() =>
            new Option<int>("--number-of-spins") {
                Description = "Number of spins of the roulette wheel. Default is 10001"
            };
        protected Option<RouletteType> OptionRouletteType() {
            var opt = new Option<RouletteType>("--roulette-type") {
                Description = $"Sets the roulette type, values include 'American' and 'European', default is {RouletteType.American}",
                DefaultValueFactory = _ => RouletteType.American
            };
            opt.AcceptOnlyFromAmong(RouletteType.American.ToString(), RouletteType.European.ToString());
            return opt;
        }
        protected Option<bool> OptionEnableCsvOutput() =>
            new Option<bool>("--enable-csv-output") {
                Description = "Enables output of a .csv file with all the spins."
            };
        protected Option<bool> OptionEnableNumberDetails() =>
            new Option<bool>("--enable-number-details") {
                Description = "Details on each individual number (cell) will be written to a file."
            };
        protected Option<bool> OptionEnableMartingale() =>
            new Option<bool>("--enable-martingale") {
                Description = "Enables martingale play style simulation."
            };
        protected Option<bool> OptionEnableBondMartingale() =>
            new Option<bool>("--enable-bond-martingale") {
                Description = "Enables Bond martingale play style simulation."
            };
        protected Option<bool> OptionEnableGreen() =>
            new Option<bool>("--enable-green") {
                Description = "Enables playing on green cells only."
            };
        protected Option<bool> OptionEnableConsoleLogger() =>
            new Option<bool>("--enable-console-logger") {
                Description = "When enabled will log every spin to the console. Enabling this will significantly slow down the play time."
            };
        protected Option<bool> OptionStopWhenBankrupt() =>
            new Option<bool>("--enable-stop-when-bankrupt") {
                Description = "When enabled the play will end when the bankroll goes to zero."
            };
        // TODO: args to add: rollup-num-games,
        protected Option<string> OptionOutputPath() =>
            new Option<string>("--output-path") {
                Description = "Path to folder where the results should be written. Default is the current directory.",
                DefaultValueFactory = _ => Path.GetFullPath(Directory.GetCurrentDirectory())
            };
        protected Option<string> OptionFilenamePrefix() =>
            new Option<string>("--filename-prefix") {
                Description = "Prefix for all the files that are generated when the simulation is executed."
            };
        protected Option<long> OptionInitialBankroll() =>
            new Option<long>("--initial-bankroll") {
                Description = "The initial bankroll that the player has when starting the simulation.",
                DefaultValueFactory = _ => 10000
            };
        protected Option<int> OptionMinimumBet() =>
            new Option<int>("--minimum-bet") {
                Description = "Minimum bet on each spin."
            };
        protected Option<long> OptionMaximumBet() =>
            new Option<long>("--maximum-bet") {
                Description = "Maximum bet on each spin."
            };
        protected Option<bool> OptionAllowNegativeBankroll() =>
            new Option<bool>("--allow-negative-bankroll") {
                Description = "When enabled a negative bankroll will be allowed, otherwise the game will end when the bankroll gets to zero."
            };

        private readonly string _rouletteText = @"
                                   88
                                   88              ,d      ,d
                                   88              88      88
8b,dPPYba,  ,adPPYba,  88       88 88  ,adPPYba, MM88MMM MM88MMM ,adPPYba,
88P'   ""Y8 a8""     ""8a 88       88 88 a8P_____88   88      88   a8P_____88
88         8b       d8 88       88 88 8PP""""""""""""""   88      88   8PP""""""""""""""
88         ""8a,   ,a8"" ""8a,   ,a88 88 ""8b,   ,aa   88,     88,  ""8b,   ,aa
88          `""YbbdP""'   `""YbbdP'Y8 88  `""Ybbd8""'   ""Y888   ""Y888 `""Ybbd8""'

";
    }
}
