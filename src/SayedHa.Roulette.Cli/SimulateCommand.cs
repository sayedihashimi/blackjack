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
using System.Text.Json;
using System.Text.Json.Nodes;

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
            var seed = OptionSeed();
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
                seed,
                verbose
            };
            command.SetAction(parseResult => ExecuteSimulateAsync(new SimulateCommandOptions {
                OutputPath = parseResult.GetValue(outputPath),
                FilenamePrefix = parseResult.GetValue(filenamePrefix),
                SettingsFilePath = parseResult.GetValue(settingsFilePath),
                NumberOfSpins = GetValueIfPassed(parseResult, numberOfSpins),
                RouletteType = GetValueIfPassed(parseResult, rouletteType),
                EnableCsvOutput = GetValueIfPassed(parseResult, enableCsvOutput),
                EnableNumberDetails = GetValueIfPassed(parseResult, enableNumberDetails),
                EnableConsoleLogger = GetValueIfPassed(parseResult, enableConsoleLogger),
                EnableMartingale = GetValueIfPassed(parseResult, enableMartingale),
                EnableBondMartingale = GetValueIfPassed(parseResult, enableBondMartingale),
                EnableGreen = GetValueIfPassed(parseResult, enableGreen),
                EnableStopWhenBankrupt = GetValueIfPassed(parseResult, stopWhenBankrupt),
                InitialBankroll = GetValueIfPassed(parseResult, initialBankroll),
                MinimumBet = GetValueIfPassed(parseResult, minimumBet),
                MaximumBet = GetValueIfPassed(parseResult, maximumBet),
                AllowNegativeBankroll = GetValueIfPassed(parseResult, allowNegativeBankroll),
                Seed = GetValueIfPassed(parseResult, seed),
                Verbose = parseResult.GetValue(verbose),
            }));
            return command;
        }

        private async Task ExecuteSimulateAsync(SimulateCommandOptions options) {
            _reporter.EnableVerbose = options.Verbose;

            if (options.RouletteType.HasValue &&
                options.RouletteType != RouletteType.American &&
                options.RouletteType != RouletteType.European) {
                throw new ArgumentException($"Value for roulette type must be '{RouletteType.American}' or '{RouletteType.European}'");
            }

            _reporter.WriteLine(_rouletteText);
            _reporter.WriteLine(string.Empty);

            var gameSettings = await GetGameSettingsAsync(options);
            if (options.Verbose) {
                WriteOptionsToLog(options, gameSettings);
            }
            var watch = Stopwatch.StartNew();
            var gameController = new RouletteGameController(gameSettings, options.OutputPath, options.FilenamePrefix);
            long spinsPlayed = await PlayUntilDoneOrCtrlCAsync(gameController);
            watch.Stop();
            if (spinsPlayed < gameSettings.NumberOfSpins) {
                Console.WriteLine($"Stopped early, after {spinsPlayed:N0} of {gameSettings.NumberOfSpins:N0} spins.");
            }
            Console.WriteLine($"num spins: {spinsPlayed:N0}\ntime: {watch.Elapsed.TotalSeconds}\nfilenames: '{options.FilenamePrefix}*'");
        }

        /// <summary>
        /// Plays the game. The first Ctrl+C stops the spins and the reports are still written,
        /// a second Ctrl+C ends the process.
        /// </summary>
        private static async Task<long> PlayUntilDoneOrCtrlCAsync(RouletteGameController gameController) {
            // not disposed, because the task below can outlive this method
            var cts = new CancellationTokenSource();
            int presses = 0;
            ConsoleCancelEventHandler onCancel = (_, e) => {
                if (Interlocked.Increment(ref presses) > 1) {
                    return;
                }
                e.Cancel = true;
                // Writing to the console can block, for example while text is selected in the terminal, and a
                // blocked handler also blocks the next Ctrl+C. So write from another thread, before the spins
                // stop so the message comes before the report.
                _ = Task.Run(() => {
                    try {
                        Console.WriteLine("Stopping, the report covers the spins so far. Press Ctrl+C again to exit immediately.");
                    }
                    finally {
                        cts.Cancel();
                    }
                });
            };
            Console.CancelKeyPress += onCancel;
            try {
                return await gameController.PlayAll(cts.Token);
            }
            finally {
                Console.CancelKeyPress -= onCancel;
            }
        }

        private void WriteOptionsToLog(SimulateCommandOptions options, GameSettings gameSettings) {
            _reporter.WriteLine($"outputPath: {options.OutputPath}");
            _reporter.WriteLine($"filename prefix: {options.FilenamePrefix}");
            _reporter.WriteLine($"settingsFilePath: {options.SettingsFilePath}");
            _reporter.WriteLine($"num spins: {options.NumberOfSpins}");
            // the type the simulation uses, after the settings files and the defaults
            _reporter.WriteLine($"roulette type: {gameSettings.RouletteType}");
            _reporter.WriteLine($"seed: {gameSettings.Seed}");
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

        /// <summary>
        /// Gets the settings for the simulation. Each source overrides the ones before it, property by property:
        /// the GameSettings defaults, the settings saved by `roulette config`, the file passed in
        /// --settings-file-path, and the options passed on the command line.
        /// </summary>
        protected async Task<GameSettings> GetGameSettingsAsync(SimulateCommandOptions options) {
            var merged = new JsonObject();
            var configFilePath = _gameSettingsFile.SettingsFilePath;
            if (!string.IsNullOrEmpty(configFilePath) && File.Exists(configFilePath)) {
                await MergeJsonFileAsync(merged, configFilePath, isRequired: false);
            }
            if (!string.IsNullOrEmpty(options.SettingsFilePath)) {
                await MergeJsonFileAsync(merged, options.SettingsFilePath, isRequired: true);
            }

            var gameSettings = merged.Deserialize<GameSettings>(GameSettingsFactory.JsonOptions) ?? new GameSettings();
            // --initial-bankroll has a default of 10000; it applies when no settings file sets a bankroll.
            // `roulette config` saves every setting, so a saved bankroll of 0 means it was never set.
            if (options.InitialBankroll is null && gameSettings.InitialBankroll <= 0) {
                gameSettings.InitialBankroll = DefaultInitialBankroll;
            }
            ApplyOptions(gameSettings, options);
            return gameSettings;
        }

        /// <summary>
        /// The initial bankroll used when it isn't passed and no settings file sets it.
        /// </summary>
        public const long DefaultInitialBankroll = 10000;

        private async Task MergeJsonFileAsync(JsonObject merged, string filePath, bool isRequired) {
            if (!File.Exists(filePath)) {
                throw new FileNotFoundException($"Settings file not found: '{filePath}'", filePath);
            }
            JsonObject fileSettings;
            try {
                fileSettings = JsonNode.Parse(await File.ReadAllTextAsync(filePath)) as JsonObject;
            }
            catch (JsonException ex) when (!isRequired) {
                _reporter.WriteLine($"Unable to read the saved settings at '{filePath}', ignoring them. Error: {ex.Message}");
                return;
            }
            if (fileSettings is null) {
                if (isRequired) {
                    throw new JsonException($"The settings file must contain a JSON object: '{filePath}'");
                }
                return;
            }
            _reporter.WriteVerbose($"Using settings from '{filePath}'{Environment.NewLine}");
            foreach (var (name, value) in fileSettings) {
                merged[name] = value?.DeepClone();
            }
        }

        protected static void ApplyOptions(GameSettings gameSettings, SimulateCommandOptions options) {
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

            if (options.RouletteType != null && options.RouletteType.HasValue) {
                gameSettings.SetRouletteType(options.RouletteType.Value);
            }
            if (options.Seed is not null) {
                gameSettings.Seed = options.Seed;
            }
        }

        public class SimulateCommandOptions {
            public string SettingsFilePath { get; set; }
            public int? NumberOfSpins { get; set; }
            public RouletteType? RouletteType { get; set; }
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
            public int? Seed { get; set; }
            public bool Verbose { get; internal set; }
        }

        protected Option<string> OptionSettingsFilePath() =>
            new Option<string>("--settings-file-path") {
                Description = "Path to the roulette settings file (JSON) to configure how to play."
            };
        protected Option<int> OptionNumberOfSpins() =>
            new Option<int>("--number-of-spins") {
                Description = "Number of spins of the roulette wheel. Default is 100."
            };
        protected Option<int> OptionSeed() =>
            new Option<int>("--seed") {
                Description = "Seed for the random number generator. Runs with the same seed and settings produce the same spins."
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
