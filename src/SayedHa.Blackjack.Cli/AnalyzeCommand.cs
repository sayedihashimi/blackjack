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
using SayedHa.Blackjack.Shared;
using System.CommandLine;

namespace SayedHa.Blackjack.Cli {
    public class AnalyzeCommand : CommandBase {
        private IReporter _reporter;
        public AnalyzeCommand(IReporter reporter) {
            _reporter = reporter;
        }
        public override Command CreateCommand() {
            var numGamesToPlayOption = OptionNumGamesToPlay();
            var outputPathOption = OptionOutputPath();
            var enableConsoleLoggerOption = OptionEnableConsoleLogger();
            var enableFileLoggerOption = OptionEnableFileLogger();
            var enableMultiThreadOption = OptionEnableMultiThread();
            var blackjackPlayerSettingsFilepathOption = OptionBlackjackPlayerSettingsFilePath();
            var verboseOption = OptionVerbose();

            var command = new Command(name: "analyze", description: "will perform analysis with the specified parameters") {
                numGamesToPlayOption,
                outputPathOption,
                enableConsoleLoggerOption,
                enableFileLoggerOption,
                enableMultiThreadOption,
                blackjackPlayerSettingsFilepathOption,
                verboseOption,
            };
            command.SetAction(parseResult => AnalyzeAsync(
                parseResult.GetValue(numGamesToPlayOption),
                parseResult.GetValue(outputPathOption),
                parseResult.GetValue(enableConsoleLoggerOption),
                parseResult.GetValue(enableFileLoggerOption),
                parseResult.GetValue(enableMultiThreadOption),
                parseResult.GetValue(blackjackPlayerSettingsFilepathOption),
                parseResult.GetValue(verboseOption)));
            return command;
        }

        private async Task AnalyzeAsync(int numGamesToPlay, string outputPath, bool enableConsoleLogger, bool enableFilelogger, bool enableMultiThread, string blackjackPlayerSettingsFilepath, bool verbose) {
            _reporter.EnableVerbose = verbose;

            if(EnableVerbose) {
                _reporter.WriteLine(string.Empty);
                _reporter.WriteLine($"numGamesToPlay: {numGamesToPlay}");
                _reporter.WriteLine($"outputPath: {outputPath}");
                _reporter.WriteLine($"enableConsoleLogger: {enableConsoleLogger}");
                _reporter.WriteLine($"enableFilelogger: {enableFilelogger}");
                _reporter.WriteLine($"enableMultiThread: {enableMultiThread}");
                _reporter.WriteLine($"blackjackPlayerSettingsFilepath: {blackjackPlayerSettingsFilepath}");
                _reporter.WriteLine($"verbose: {verbose}");
                _reporter.WriteVerbose("verbose message here");
                _reporter.WriteLine(string.Empty);
            }

            var analyzer = new Analyzer {
                NumGamesToPlay = numGamesToPlay,
                OutputPath = outputPath,
                EnableConsoleLogger = enableConsoleLogger,
                EnableFileLogger = enableFilelogger,
                EnableMultiThread = enableMultiThread,
                PathToBlackjackSettingsFile = blackjackPlayerSettingsFilepath
            };
            await analyzer.AnalyzeAsync();
        }
        // usage
        // [numGamesToPlay] [outputPath] [enableConsoleLogger] [enableFileLogger] [enableMultiThread] [blackjackPlayerSettingsFilepath] [verbose]

        protected Option<int> OptionNumGamesToPlay() =>
            new Option<int>("--numGamesToPlay") {
                Description = "number of games to play",
                DefaultValueFactory = _ => 10
            };

        protected Option<string> OptionOutputPath() =>
            new Option<string>("--outputPath") {
                Description = "output path, folder path for where files will be written"
            };

        protected Option<bool> OptionEnableConsoleLogger() =>
            new Option<bool>("--enableConsoleLogger") {
                Description = "Option to enable or disable the console logger.",
                DefaultValueFactory = _ => true
            };

        protected Option<bool> OptionEnableFileLogger() =>
            new Option<bool>("--enableFileLogger") {
                Description = "Option to enable file logger, the outputPath parameter must be passed for log files",
                DefaultValueFactory = _ => true
            };

        protected Option<bool> OptionEnableMultiThread() =>
            new Option<bool>("--enableMultiThread") {
                Description = "Option to enable multi threading. When running many different strategies multi-threading may improve the perf.",
                DefaultValueFactory = _ => false
            };

        protected Option<string> OptionBlackjackPlayerSettingsFilePath() =>
            new Option<string>("--blackjackPlayerSettingsFilepath") {
                Description = "Path to json file with settings for the blackjack player"
            };

        //protected Option OptionBetAmount() {
        //    var opt = new Option(new string[] { "--betAmount" }, "Base bet amount in dollars") {
        //        Argument = new Argument<int>(name: "betAmount")
        //    };
        //    opt.Argument.SetDefaultValue(1);
        //    return opt;
        //}
        //protected Option OptionBankrollAmount() {
        //    var opt = new Option(new string[] { "--bankrollAmount" }, "Total amount that the player has in total") {
        //        Argument = new Argument<int>(name: "bankrollAmount")
        //    };
        //    opt.Argument.SetDefaultValue(0);
        //    return opt;
        //}
        //protected Option OptionBlackjackPayoutMultplier() {
        //    var opt = new Option(new string[] { "--blackjackPayoutMultplier" }, "Payout multiplier when player has blackjack") {
        //        Argument = new Argument<float>(name: "blackjackPayoutMultplier")
        //    };
        //    opt.Argument.SetDefaultValue(1.5);
        //    return opt;
        //}
        //protected Option OptionNumberOfDecks() {
        //    var opt = new Option(new string[] { "--numberOfDecks" }, "Number of decks to play wiht") {
        //        Argument = new Argument<int>(name: "numberOfDecks")
        //    };
        //    opt.Argument.SetDefaultValue(6);
        //    return opt;
        //}
    }
}
