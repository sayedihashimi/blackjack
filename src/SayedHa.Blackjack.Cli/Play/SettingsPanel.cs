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

namespace SayedHa.Blackjack.Cli.Play {
    /// <summary>Lets the player change the settings, before the first hand (--setup) or between hands (O).</summary>
    public interface ISettingsPanel {
        /// <summary>
        /// Shows the settings and returns them with the player's changes. With a session, the
        /// changes to the decks, bankroll and hints also apply to it.
        /// </summary>
        PlaySettings Edit(PlaySettings settings, BlackjackSession? session);
    }

    /// <summary>The settings panel, drawn with Spectre prompts.</summary>
    public sealed class SpectreSettingsPanel : ISettingsPanel {
        private const string Done = "Done";
        private readonly IAnsiConsole _console;

        public SpectreSettingsPanel(IAnsiConsole console) => _console = console;

        public PlaySettings Edit(PlaySettings settings, BlackjackSession? session) {
            while (true) {
                var choices = new[] {
                    $"Number of decks     {settings.Decks}",
                    $"Starting bankroll   {Money.Format(settings.Bankroll)}",
                    $"Hints               {OnOff(settings.Hints)}",
                    $"Show the count      {OnOff(settings.ShowCount)}",
                    $"Starting bet        {Money.Format(settings.StartingBet)}",
                    $"Dealer pause        {OnOff(!settings.Fast)}",
                    Done,
                };
                var choice = _console.Prompt(new SelectionPrompt<string>()
                    .Title("[bold]Settings[/] [grey](changes are remembered for next time)[/]")
                    .AddChoices(choices));
                var index = Array.IndexOf(choices, choice);
                switch (index) {
                    case 0:
                        var decks = _console.Prompt(new SelectionPrompt<int>()
                            .Title($"Number of decks? [grey](now {settings.Decks}; a change starts a new shoe)[/]")
                            .AddChoices(TableSettings.DeckChoices));
                        if (decks != settings.Decks) {
                            settings = settings with { Decks = decks };
                            session?.ChangeNumberOfDecks(decks);
                        }
                        break;
                    case 1:
                        var bankroll = _console.Prompt(new TextPrompt<int>("Starting bankroll?")
                            .DefaultValue(settings.Bankroll)
                            .Validate(amount => PlaySettings.IsValidBankroll(amount)
                                ? ValidationResult.Success()
                                : ValidationResult.Error($"[red]The bankroll must be at least {Money.Format(Shared.Betting.BetAmounts.MinimumBet)}.[/]")));
                        if (bankroll != settings.Bankroll) {
                            if (session is null) {
                                settings = settings with { Bankroll = bankroll };
                            }
                            else if (_console.Confirm($"This resets your bankroll to {Money.Format(bankroll)} now. Continue?", defaultValue: false)) {
                                settings = settings with { Bankroll = bankroll };
                                session.ChangeInitialBankroll(bankroll);
                            }
                        }
                        break;
                    case 2:
                        settings = settings with { Hints = !settings.Hints };
                        session?.SetHints(settings.Hints);
                        break;
                    case 3:
                        settings = settings with { ShowCount = !settings.ShowCount };
                        break;
                    case 4:
                        var bet = _console.Prompt(new TextPrompt<int>("Starting bet?")
                            .DefaultValue(settings.StartingBet)
                            .Validate(amount => PlaySettings.IsValidBet(amount)
                                ? ValidationResult.Success()
                                : ValidationResult.Error($"[red]The bet must be a multiple of {Money.Format(Shared.Betting.BetAmounts.MinimumBet)}.[/]")));
                        settings = settings with { Bet = bet };
                        break;
                    case 5:
                        settings = settings with { Fast = !settings.Fast };
                        break;
                    default:
                        return settings;
                }
            }
        }

        private static string OnOff(bool value) => value ? "on" : "off";
    }
}
