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
using SayedHa.Blackjack.Shared;
using SayedHa.Blackjack.Shared.Betting;
using SayedHa.Blackjack.Shared.Play;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace SayedHa.Blackjack.Cli.Play {
    /// <summary>
    /// What the console shows besides the session itself: the bet being chosen, a hint, a
    /// message, and whether the count is shown.
    /// </summary>
    public sealed class TableUiState {
        public bool ShowCount { get; set; }
        /// <summary>The bet for the next hand.</summary>
        public int NextBet { get; set; } = BetAmounts.MinimumBet;
        /// <summary>True while the player chooses a bet with the arrow keys or by typing.</summary>
        public bool EditingBet { get; set; }
        /// <summary>The digits typed for the bet so far.</summary>
        public string TypedBet { get; set; } = string.Empty;
        /// <summary>The hint the player asked for with ?, until the next move.</summary>
        public HandActionAndReason? Hint { get; set; }
        /// <summary>A message for the player, such as why a bet isn't allowed.</summary>
        public string? Message { get; set; }
    }

    /// <summary>
    /// Draws the table for a session. The dealer is on top and the player below, and it fits in
    /// 80 columns. It only reads the session, so a test can render any state to a string.
    /// </summary>
    public static class TableView {
        public static IRenderable Render(BlackjackSession session, TableUiState ui) {
            var parts = new List<IRenderable> {
                RenderHands(session),
                Text.Empty,
                new Markup(StatusLine(session, ui)),
            };

            foreach (var notice in session.Notices) {
                parts.Add(new Markup($"[grey]{Markup.Escape(notice)}[/]"));
            }

            if (session.LastWrongAction is { } wrong && session.Phase == TablePhase.PlayerTurn) {
                parts.Add(new Panel(new Markup(
                    $"Basic strategy says [bold green]'{wrong.CorrectAction.HandAction}'[/], you chose [bold red]'{wrong.NextActionSelected}'[/].\n" +
                    $"[italic]{Markup.Escape(wrong.CorrectAction.Reason)}[/]\n" +
                    "Choose again."))
                    .Header("Not quite")
                    .BorderColor(Color.Red));
            }
            else if (ui.Hint is { } hint && session.Phase == TablePhase.PlayerTurn) {
                parts.Add(new Panel(new Markup(
                    $"Basic strategy says [bold green]{hint.HandAction}[/].\n[italic]{Markup.Escape(hint.Reason)}[/]"))
                    .Header("Hint")
                    .BorderColor(Color.Blue));
            }

            if (!string.IsNullOrEmpty(ui.Message)) {
                parts.Add(new Markup($"[red]{Markup.Escape(ui.Message)}[/]"));
            }

            foreach (var line in PromptLines(session, ui)) {
                parts.Add(new Markup(line));
            }

            return new Padder(new Rows(parts), new Padding(1, 0, 0, 0));
        }

        private static IRenderable RenderHands(BlackjackSession session) {
            var grid = new Grid();
            grid.AddColumn(new GridColumn().NoWrap().PadLeft(0).PadRight(1));   // ▶
            grid.AddColumn(new GridColumn().NoWrap().PadRight(2));              // who
            grid.AddColumn(new GridColumn().PadRight(2));                       // cards
            grid.AddColumn(new GridColumn().NoWrap().PadRight(2));              // score
            grid.AddColumn(new GridColumn().NoWrap().PadRight(2).RightAligned()); // bet
            grid.AddColumn(new GridColumn().NoWrap());                          // result

            var dealerHand = session.Game.Dealer.Hands.FirstOrDefault();
            var hideHoleCard = session.HideDealerHoleCard;
            grid.AddRow(
                " ",
                "[bold]Dealer[/]",
                dealerHand is null ? string.Empty : CardsMarkup(dealerHand, hideHoleCard),
                dealerHand is null ? string.Empty : Markup.Escape(ScoreText(dealerHand, hideHoleCard)),
                string.Empty,
                string.Empty);
            grid.AddEmptyRow();

            var hands = session.Player.Hands;
            if (hands.Count == 0) {
                grid.AddRow(" ", "[bold]You[/]", string.Empty, string.Empty, string.Empty, string.Empty);
            }
            for (int i = 0; i < hands.Count; i++) {
                var hand = hands[i];
                var isActive = session.Phase == TablePhase.PlayerTurn && session.IsWaitingForInput && ReferenceEquals(hand, session.ActiveHand);
                grid.AddRow(
                    isActive ? "[yellow]▶[/]" : " ",
                    hands.Count == 1 ? "[bold]You[/]" : $"[bold]Hand {i + 1}[/]",
                    CardsMarkup(hand, hideFirstCard: false),
                    ScoreMarkup(hand),
                    Money.Format(hand.Bet),
                    ResultMarkup(hand));
            }
            return grid;
        }

        public static string CardsMarkup(Hand hand, bool hideFirstCard) =>
            string.Join(" ", hand.DealtCards.Select((card, i) => hideFirstCard && i == 0 ? "[grey][[ ?? ]][/]" : CardMarkup(card)));

        public static string CardMarkup(Card card) {
            var number = card.Number.GetFriendlyString();
            var suit = card.Suit.GetFriendlyString(useSymbols: true);
            var isRed = card.Suit is CardSuit.Heart or CardSuit.Diamond;
            return isRed ? $"[[ [red]{number}{suit}[/] ]]" : $"[[ {number}{suit} ]]";
        }

        /// <summary>
        /// The score as the table shows it: "?" while the dealer's card is face down, "Soft 17"
        /// when an ace counts as 11, "Blackjack", or "Bust 24".
        /// </summary>
        public static string ScoreText(Hand hand, bool hideFirstCard = false) {
            if (hand.DealtCards.Count == 0) {
                return string.Empty;
            }
            if (hideFirstCard) {
                return "?";
            }
            var score = hand.GetScore();
            if (hand.DealtCards.Count == 2 && hand.DoesHandHaveBlackjack()) {
                return "Blackjack";
            }
            if (score > BlackjackSettings.GetBlackjackSettings().MaxScore) {
                return $"Bust {score}";
            }
            return hand.IsSoft() && score < 21 ? $"Soft {score}" : score.ToString();
        }

        private static string ScoreMarkup(Hand hand) {
            var text = Markup.Escape(ScoreText(hand));
            return hand.GetScore() > BlackjackSettings.GetBlackjackSettings().MaxScore ? $"[red]{text}[/]" : text;
        }

        /// <summary>
        /// The result of a hand after the round: "Won +$25", "Lost -$25", "Push $0" or
        /// "Blackjack +$38". Empty while the hand is in play.
        /// </summary>
        public static string ResultText(Hand hand) => hand.HandResult switch {
            HandResult.OpponentWon when hand.DealtCards.Count == 2 && hand.DoesHandHaveBlackjack() => $"Blackjack {Money.FormatChange(hand.BetResult ?? 0)}",
            HandResult.OpponentWon => $"Won {Money.FormatChange(hand.BetResult ?? 0)}",
            HandResult.DealerWon => $"Lost {Money.FormatChange(hand.BetResult ?? -hand.Bet)}",
            HandResult.Push => $"Push {Money.Format(0)}",
            _ => string.Empty,
        };

        /// <summary>Like <see cref="ResultText"/>, green for a win, red for a loss and no colour for a push.</summary>
        public static string ResultMarkup(Hand hand) {
            var text = Markup.Escape(ResultText(hand));
            return hand.HandResult switch {
                HandResult.OpponentWon => $"[green]{text}[/]",
                HandResult.DealerWon => $"[red]{text}[/]",
                _ => text,
            };
        }

        private static string StatusLine(BlackjackSession session, TableUiState ui) {
            var bankroll = session.Bankroll;
            var change = bankroll.DollarsRemaining - bankroll.InitialBankroll;
            var changeColor = Math.Round(change) switch { > 0 => "green", < 0 => "red", _ => "grey" };
            var cards = session.Game.Cards;
            var deckPercent = cards.GetTotalNumCards() > 0 ? (int)Math.Round(100.0 * cards.GetNumRemainingCards() / cards.GetTotalNumCards()) : 0;

            var parts = new List<string> {
                $"Bankroll [bold]{Money.Format(bankroll.DollarsRemaining)}[/] [{changeColor}]({Money.FormatChange(change)})[/]",
                $"Deck {deckPercent}%",
                session.Settings.EnableHints ? "Hints on" : "Hints off",
            };
            if (ui.ShowCount) {
                var count = session.Count;
                parts.Add($"Count {SignedNumber(count.RunningCount)} (true {SignedNumber(count.TrueCount)})");
            }
            return string.Join("  [grey]·[/]  ", parts);
        }

        private static string SignedNumber(double value) {
            var text = value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            return value > 0 ? "+" + text : text;
        }

        private static string Key(string key) => $"[bold yellow][[{Markup.Escape(key)}]][/]";

        public static IEnumerable<string> PromptLines(BlackjackSession session, TableUiState ui) {
            if (!session.IsWaitingForInput) {
                if (session.Game.Status == GameStatus.DealerPlaying) {
                    yield return "[grey]Dealer's turn…[/]";
                }
                yield break;
            }

            switch (session.Phase) {
                case TablePhase.Betting:
                    var amount = ui.TypedBet.Length > 0 ? $"${ui.TypedBet}[blink]▏[/]" : $"◀ {Money.Format(ui.NextBet)} ▶";
                    yield return $"[bold]Bet[/]  {amount}   [grey]Bankroll {Money.Format(session.Bankroll.DollarsRemaining)}[/]";
                    yield return ui.TypedBet.Length > 0
                        ? $"[grey]{Key("Enter")} deal · {Key("Esc")} clear · {Key("Q")} quit[/]"
                        : $"[grey]{Key("←")}/{Key("→")} change · type an amount · {Key("Enter")} deal · {Key("Q")} quit[/]";
                    break;

                case TablePhase.PlayerTurn:
                    var moves = new List<string>();
                    foreach (var action in new[] { HandAction.Hit, HandAction.Stand, HandAction.Double, HandAction.Split }) {
                        if (session.AvailableActions.Contains(action)) {
                            moves.Add(action switch {
                                HandAction.Hit => $"{Key("H")}it",
                                HandAction.Stand => $"{Key("S")}tand",
                                HandAction.Double => $"{Key("D")}ouble",
                                _ => $"s{Key("P")}lit",
                            });
                        }
                    }
                    moves.Add($"{Key("?")} hint");
                    moves.Add($"{Key("Q")}uit");
                    yield return string.Join("  ", moves);
                    break;

                case TablePhase.RoundOver:
                    if (session.IsOutOfMoney) {
                        yield return $"[red]You're out of money.[/]  {Key("R")} reset to {Money.Format(session.Bankroll.InitialBankroll)} · {Key("Q")} end the session";
                    }
                    else {
                        var next = session.Bankroll.DollarsRemaining >= ui.NextBet ? $"next hand ({Money.Format(ui.NextBet)})" : "next hand";
                        yield return $"{Key("Enter")} {next} · {Key("B")} change bet · {Key("O")} settings · {Key("C")} count · {Key("Q")} quit";
                    }
                    break;
            }
        }
    }
}
