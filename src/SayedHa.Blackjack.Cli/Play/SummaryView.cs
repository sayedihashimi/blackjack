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
using SayedHa.Blackjack.Shared.Play;
using Spectre.Console;
using Spectre.Console.Rendering;
using System.Globalization;

namespace SayedHa.Blackjack.Cli.Play {
    /// <summary>The session summary that blackjack play shows when the session ends.</summary>
    public static class SummaryView {
        public static IRenderable Render(SessionSummary summary, bool includeStrategy) {
            var parts = new List<IRenderable>();

            var grid = new Table {
                Title = new TableTitle("[bold]Session summary[/]"),
                Border = TableBorder.SimpleHeavy,
            };
            grid.HideHeaders();
            grid.AddColumn(string.Empty);
            grid.AddColumn(new TableColumn(string.Empty).RightAligned());

            var changeColor = Math.Round(summary.NetWinnings) switch { > 0 => "green", < 0 => "red", _ => "default" };
            grid.AddRow("Starting bankroll", Money.Format(summary.InitialBankroll));
            grid.AddRow("Final bankroll", Money.Format(summary.FinalBankroll));
            grid.AddRow("Change", $"[{changeColor}]{Money.FormatChange(summary.NetWinnings)}[/]");
            if (summary.BankrollResets > 0) {
                grid.AddRow("Bankroll resets", summary.BankrollResets.ToString(CultureInfo.InvariantCulture));
            }
            grid.AddRow("Hands played", summary.HandsPlayed.ToString(CultureInfo.InvariantCulture));
            grid.AddRow("Hands won", summary.HandsWon.ToString(CultureInfo.InvariantCulture));
            grid.AddRow("Hands lost", summary.HandsLost.ToString(CultureInfo.InvariantCulture));
            grid.AddRow("Hands pushed", summary.HandsPushed.ToString(CultureInfo.InvariantCulture));
            grid.AddRow("Blackjacks", summary.Blackjacks.ToString(CultureInfo.InvariantCulture));
            grid.AddRow("Average bet", Money.Format(summary.AverageBet));

            if (includeStrategy) {
                grid.AddRow("Moves that matched basic strategy", summary.StrategyAccuracy is double accuracy
                    ? $"{Math.Round(accuracy * 100).ToString(CultureInfo.InvariantCulture)}% ({summary.DecisionsMatchingStrategy} of {summary.Decisions})"
                    : "no moves");
                grid.AddRow("Hints asked for", summary.HintsRequested.ToString(CultureInfo.InvariantCulture));
                grid.AddRow("Mistakes", summary.WrongActions.ToString(CultureInfo.InvariantCulture));
            }
            parts.Add(grid);

            if (includeStrategy && summary.WrongActionsByGuidance.Count > 0) {
                var errorsTable = new Table {
                    Title = new TableTitle("[bold red]Mistakes[/]"),
                    Border = TableBorder.SimpleHeavy,
                };
                errorsTable.AddColumn(new TableColumn("Times").RightAligned());
                errorsTable.AddColumn("Guidance");
                foreach (var item in summary.WrongActionsByGuidance) {
                    errorsTable.AddRow(item.Value.ToString(CultureInfo.InvariantCulture), Markup.Escape(item.Key));
                }
                parts.Add(errorsTable);
            }

            parts.Add(new Markup("This is an open source app, code is available at [link]https://github.com/sayedihashimi/blackjack[/]"));
            return new Rows(parts);
        }
    }
}
