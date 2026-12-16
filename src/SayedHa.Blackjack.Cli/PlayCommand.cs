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
using SayedHa.Blackjack.Cli.Play;
using SayedHa.Blackjack.Shared;
using Spectre.Console;
using System.CommandLine;

namespace SayedHa.Blackjack.Cli {
    public class PlayCommand : CommandBase {
        private readonly IReporter _reporter;
        private readonly BlackjackAppSettings _appSettings;

        public PlayCommand(IReporter reporter, BlackjackAppSettings appSettings) {
            _reporter = reporter;
            _appSettings = appSettings;
        }

        /// <summary>Where the settings are remembered. Tests point it at a temporary file.</summary>
        public PlaySettingsFile SettingsFile { get; set; } = new PlaySettingsFile();

        public override Command CreateCommand() {
            var decks = new Option<int?>("--decks") {
                Description = "Number of decks: 2, 4, 6, 8 or 10. Default: 6.",
                HelpName = "2|4|6|8|10",
            };
            decks.Validators.Add(result => {
                if (result.GetValue(decks) is int value && !PlaySettings.IsValidDecks(value)) {
                    result.AddError("--decks must be 2, 4, 6, 8 or 10.");
                }
            });
            var bankroll = new Option<int?>("--bankroll") {
                Description = "Starting bankroll in dollars. Default: 1000.",
                HelpName = "amount",
            };
            bankroll.Validators.Add(result => {
                if (result.GetValue(bankroll) is int value && !PlaySettings.IsValidBankroll(value)) {
                    result.AddError("--bankroll must be at least 5.");
                }
            });
            var bet = new Option<int?>("--bet") {
                Description = "The bet for the first hand, a multiple of 5. Default: the smallest bet.",
                HelpName = "amount",
            };
            bet.Validators.Add(result => {
                if (result.GetValue(bet) is int value && !PlaySettings.IsValidBet(value)) {
                    result.AddError("--bet must be a multiple of 5, at least 5.");
                }
            });
            var hints = new Option<bool>("--hints") { Description = "Point out moves that don't follow basic strategy." };
            var noHints = new Option<bool>("--no-hints") { Description = "Turn hints off." };
            var showCount = new Option<bool>("--show-count") { Description = "Show the running and true count." };
            var noShowCount = new Option<bool>("--no-show-count") { Description = "Hide the count." };
            var fast = new Option<bool>("--fast") { Description = "Deal the dealer's cards without a pause." };
            var noFast = new Option<bool>("--no-fast") { Description = "Pause between the dealer's cards." };
            var setup = new Option<bool>("--setup") { Description = "Open the settings panel before the first hand." };
            var verbose = OptionVerbose();

            var command = new Command(name: "play", description: "Play blackjack. Settings given here are remembered for the next session.") {
                decks, bankroll, bet, hints, noHints, showCount, noShowCount, fast, noFast, setup, verbose
            };
            command.Validators.Add(result => {
                foreach (var (on, off) in new[] { (hints, noHints), (showCount, noShowCount), (fast, noFast) }) {
                    if (result.GetValue(on) && result.GetValue(off)) {
                        result.AddError($"Use {on.Name} or {off.Name}, not both.");
                    }
                }
            });
            command.SetAction((parseResult, cancellationToken) => HandlePlayCommandAsync(new PlayCommandOptions {
                Decks = parseResult.GetValue(decks),
                Bankroll = parseResult.GetValue(bankroll),
                Bet = parseResult.GetValue(bet),
                Hints = OnOff(parseResult.GetValue(hints), parseResult.GetValue(noHints)),
                ShowCount = OnOff(parseResult.GetValue(showCount), parseResult.GetValue(noShowCount)),
                Fast = OnOff(parseResult.GetValue(fast), parseResult.GetValue(noFast)),
                Setup = parseResult.GetValue(setup),
                Verbose = parseResult.GetValue(verbose),
            }, cancellationToken));
            return command;
        }

        private static bool? OnOff(bool on, bool off) => on ? true : off ? false : null;

        private Task<int> HandlePlayCommandAsync(PlayCommandOptions options, CancellationToken cancellationToken) {
            if (Console.IsInputRedirected) {
                _reporter.WriteLine("blackjack play needs an interactive terminal, and the input is redirected.");
                return Task.FromResult(1);
            }

            var console = AnsiConsole.Console;
            var settings = SettingsFile.Load(out var warning);
            if (warning is not null) {
                console.MarkupLineInterpolated($"[yellow]{warning}[/]");
            }

            settings = options.ApplyTo(settings);
            if (options.Setup) {
                settings = new SpectreSettingsPanel(console).Edit(settings, session: null);
            }
            if (options.HasSettings || options.Setup) {
                ShowWarning(console, SettingsFile.Save(settings));
            }

            // Ctrl+C ends the session and shows the summary
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            ConsoleCancelEventHandler onCancel = (_, e) => {
                e.Cancel = true;
                cts.Cancel();
            };
            Console.CancelKeyPress += onCancel;
            try {
                var game = new ConsoleGame(
                    new LiveTableScreen(console),
                    new ConsoleKeyReader(),
                    new SpectreSettingsPanel(console),
                    settings,
                    SettingsFile.Save);
                var summary = game.Run(cts.Token);

                console.WriteLine();
                console.Write(SummaryView.Render(summary, includeStrategy: game.Settings.Hints || summary.WrongActions > 0));
                if (game.Session.Error is { } error) {
                    console.MarkupLineInterpolated($"[red]The game stopped because of an error: {error.Message}[/]");
                    return Task.FromResult(1);
                }
                return Task.FromResult(0);
            }
            finally {
                Console.CancelKeyPress -= onCancel;
            }
        }

        private static void ShowWarning(IAnsiConsole console, string? warning) {
            if (warning is not null) {
                console.MarkupLineInterpolated($"[yellow]{warning}[/]");
            }
        }

        public class PlayCommandOptions {
            public int? Decks { get; init; }
            public int? Bankroll { get; init; }
            public int? Bet { get; init; }
            public bool? Hints { get; init; }
            public bool? ShowCount { get; init; }
            public bool? Fast { get; init; }
            public bool Setup { get; init; }
            public bool Verbose { get; init; }

            /// <summary>True when any setting was given on the command line.</summary>
            public bool HasSettings => Decks is not null || Bankroll is not null || Bet is not null || Hints is not null || ShowCount is not null || Fast is not null;

            /// <summary>Returns <paramref name="settings"/> with the settings given on the command line.</summary>
            public PlaySettings ApplyTo(PlaySettings settings) => settings with {
                Decks = Decks ?? settings.Decks,
                Bankroll = Bankroll ?? settings.Bankroll,
                Bet = Bet ?? settings.Bet,
                Hints = Hints ?? settings.Hints,
                ShowCount = ShowCount ?? settings.ShowCount,
                Fast = Fast ?? settings.Fast,
            };
        }
    }
}
