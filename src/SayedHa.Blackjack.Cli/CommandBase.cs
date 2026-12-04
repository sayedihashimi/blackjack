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
using System.CommandLine;

namespace SayedHa.Blackjack.Cli {
    public interface ICommand {
        Command CreateCommand();
    }
    public abstract class CommandBase : ICommand {
        public abstract Command CreateCommand();

        protected Option<bool> OptionVerbose() =>
            new Option<bool>("--verbose") {
                Description = "enables verbose output"
            };

        /// <summary>
        /// Returns the value of an option, or null when it was not passed on the command line.
        /// A bool option has an implicit result even when it is not passed, so check Implicit.
        /// </summary>
        protected static T? GetValueIfPassed<T>(ParseResult parseResult, Option<T> option) where T : struct =>
            parseResult.GetResult(option) is { Implicit: false } ? parseResult.GetValue(option) : null;

        public bool EnableVerbose { get; set; }
    }
}
