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
using System.CommandLine;

namespace SayedHa.Blackjack.Cli {
    public class BlackjackProgram {
        private BlackjackAppSettings _appSettings;

        AnalyzeCommand _analyzeCommand;
        PlayCommand _playCommand;

        public BlackjackProgram(IOptions<BlackjackAppSettings> appSettings, AnalyzeCommand analyzeCommand, PlayCommand playCommand) {
            _appSettings = appSettings.Value;
            _analyzeCommand = analyzeCommand;
            _playCommand = playCommand;
        }
        public Task<int> Execute(string[] args) {
            var rootCommand = new RootCommand {
                _analyzeCommand.CreateCommand(),
                _playCommand.CreateCommand()
            };

            return rootCommand.Parse(args).InvokeAsync();
        }
    }
    public sealed class BlackjackAppSettings {
        public required bool UseRandomNumberGenerator { get; set; }
    }
}
