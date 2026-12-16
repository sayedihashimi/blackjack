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
using SayedHa.Blackjack.Cli.Play;
using SayedHa.Blackjack.Shared;
using SayedHa.Blackjack.Shared.Play;
using SayedHa.Blackjack.Tests.TestSupport;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using static SayedHa.Blackjack.Tests.TestSupport.PlayTestSupport;

namespace SayedHa.Blackjack.Tests {
    /// <summary>
    /// Plays whole sessions of blackjack play with scripted keys and a fixed deck, and checks
    /// the table that was drawn and the summary.
    /// </summary>
    public class ConsoleGameTests {
        private sealed class Harness {
            public RecordingScreen Screen { get; } = new();
            public PlaySettings? Saved { get; private set; }
            public int Saves { get; private set; }
            public ConsoleGame Game { get; }

            public Harness(ScriptedKeys keys, PlaySettings? settings = null, ISettingsPanel? panel = null, System.Collections.Generic.List<Card>? deck = null) {
                Game = new ConsoleGame(
                    Screen,
                    keys,
                    panel ?? FakeSettingsPanel.Unused,
                    settings ?? new PlaySettings { Decks = 2, Bet = 25 },
                    s => { Saved = s; Saves++; return null; },
                    tableSettings => CreateSession(deck ?? SixteenAgainstSeventeen(), tableSettings),
                    dealerPause: TimeSpan.Zero);
            }

            public Task<SessionSummary> RunAsync(CancellationToken cancellationToken = default) =>
                Task.Run(() => Game.Run(cancellationToken)).WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        }

        [Fact]
        public async Task Test_FirstHandIsDealtWithoutPrompts_EnterRepeatsTheBet() {
            var keys = new ScriptedKeys(
                Key('h'),                 // 16 + 5 = 21, so the hand stands and the dealer's 17 loses
                Key(ConsoleKey.Enter),    // next hand at the same $25
                Key('s'),                 // 18 against 18: a push
                Key('q'));
            var harness = new Harness(keys);

            var summary = await harness.RunAsync();

            Assert.Equal(2, summary.HandsPlayed);
            Assert.Equal(1, summary.HandsWon);
            Assert.Equal(0, summary.HandsLost);
            Assert.Equal(1, summary.HandsPushed);
            Assert.Equal(25, summary.AverageBet);
            Assert.Equal(1025, summary.FinalBankroll);
            Assert.Equal(25, summary.NetWinnings);
            Assert.All(harness.Game.Session.Player.GetAllHands(), hand => Assert.Equal(25, hand.Bet));
            Assert.Equal(TablePhase.Summary, harness.Game.Session.Phase);
            Assert.Equal(0, harness.Saves);

            Assert.Contains(harness.Screen.Frames, frame => frame.Contains("Won +$25") && frame.Contains("[Enter] next hand ($25) · [B] change bet · [O] settings · [C] count · [Q] quit"));
            Assert.Contains(harness.Screen.Frames, frame => frame.Contains("Push $0"));
        }

        [Fact]
        public async Task Test_Table_ShowsScoresAndOnlyTheAllowedMoves() {
            var keys = new ScriptedKeys(Key('p'), Key('h'), Key('s'), Key('q'));
            var harness = new Harness(keys);

            await harness.RunAsync();

            // the first frame that asks for a move: split isn't allowed with 10 and 6, so P was ignored
            var firstMove = harness.Screen.Frames.First(frame => frame.Contains("[H]it"));
            Assert.Contains("[ ?? ] [ 7♦ ]", firstMove);
            Assert.Contains("[ 10♠ ] [ 6♣ ]", firstMove);
            Assert.Contains("[H]it  [S]tand  [D]ouble  [?] hint  [Q]uit", firstMove);
            Assert.DoesNotContain("s[P]lit", firstMove);
            Assert.Matches(@"Dealer\s+\[ \?\? \] \[ 7♦ \]\s+\?", firstMove);
            Assert.Matches(@"▶ You\s+\[ 10♠ \] \[ 6♣ \]\s+16\s+\$25", firstMove);
            Assert.Contains("Bankroll $1,000 ($0)", firstMove);
            Assert.Contains("Hints off", firstMove);
            Assert.DoesNotContain("Count", firstMove);

            // after the round the dealer's card is face up, with the score
            Assert.Contains(harness.Screen.Frames, frame => frame.Contains("[ 10♥ ] [ 7♦ ]") && frame.Contains("Won +$25"));
        }

        [Fact]
        public async Task Test_Split_MarksTheHandBeingPlayed_AndFitsIn80Columns() {
            var keys = new ScriptedKeys(
                Key('p'),
                Key('h'), Key('h'), Key('h'), Key('h'), Key('s'),
                Key('s'),
                Key('q'));
            var harness = new Harness(keys, deck: EightsSplit());

            var summary = await harness.RunAsync();

            Assert.Equal(2, summary.HandsPlayed);
            Assert.Equal(2, summary.HandsWon);
            Assert.Equal(1050, summary.FinalBankroll);

            var hand2Turn = harness.Screen.Frames.Last(frame => frame.Contains("▶ Hand 2"));
            Assert.Matches(@"  Hand 1\s+\[ 8♣ \] \[ 3♠ \] \[ 2♠ \] \[ 2♥ \] \[ 2♣ \] \[ 2♦ \]\s+19", hand2Turn);
            Assert.Matches(@"▶ Hand 2\s+\[ 8♦ \] \[ 10♣ \]\s+18", hand2Turn);

            var last = harness.Screen.LastFrame;
            Assert.Matches(@"Hand 1 .* Won \+\$25", last);
            Assert.Matches(@"Hand 2 .* Won \+\$25", last);
            Assert.Contains("Bust 26", last);

            foreach (var frame in harness.Screen.Frames) {
                Assert.All(frame.Split('\n'), line => Assert.True(line.TrimEnd('\r').Length <= 80, $"Line is wider than 80 columns: '{line}'"));
            }
        }

        [Fact]
        public async Task Test_ChangeBet_WithArrowsAndTyping() {
            var keys = new ScriptedKeys(
                Key('s'),                  // 16 against 17: lost
                Key('b'),                  // change the bet
                Key(ConsoleKey.RightArrow),// $25 -> $50
                Key(ConsoleKey.LeftArrow), // $50 -> $25
                Key(ConsoleKey.LeftArrow), // $25 -> $10
                Key('7'),                  // typed $7: not a multiple of $5
                Key(ConsoleKey.Enter),
                Key(ConsoleKey.Backspace),
                Key('3'), Key('5'),        // typed $35
                Key(ConsoleKey.Enter),
                Key('s'),
                Key('q'));
            var harness = new Harness(keys);

            var summary = await harness.RunAsync();

            Assert.Equal(new float[] { 25, 35 }, harness.Game.Session.Player.GetAllHands().Select(h => h.Bet).ToArray());
            Assert.Equal(30, summary.AverageBet);
            Assert.Contains(harness.Screen.Frames, frame => frame.Contains("Bet  ◀ $50 ▶"));
            Assert.Contains(harness.Screen.Frames, frame => frame.Contains("Bet  ◀ $10 ▶"));
            Assert.Contains(harness.Screen.Frames, frame => frame.Contains("Bets go from $5 to $975, in steps of $5."));
            Assert.Contains(harness.Screen.Frames, frame => frame.Contains("Bet  $35"));
        }

        [Fact]
        public async Task Test_Hints_WrongMoveIsExplained_AndHintOnRequest() {
            var keys = new ScriptedKeys(
                Key('s'),   // basic strategy hits 16 against a 7
                Key('?'),
                Key('h'),
                Key('q'));
            var harness = new Harness(keys, new PlaySettings { Hints = true, Bet = 25 });

            var summary = await harness.RunAsync();

            var wrong = harness.Screen.Frames.First(frame => frame.Contains("Choose again."));
            Assert.Contains("Basic strategy says 'Hit', you chose 'Stand'.", wrong);
            Assert.Contains("Hit on 16 when dealer shows 7 or above.", wrong);
            Assert.Contains("Hints on", wrong);

            Assert.Equal(1, summary.WrongActions);
            Assert.Equal(2, summary.Decisions);
            Assert.Equal(1, summary.DecisionsMatchingStrategy);
            Assert.Equal(1, summary.HintsRequested);
            Assert.Equal(0.5, summary.StrategyAccuracy);
        }

        [Fact]
        public async Task Test_HintKey_ShowsTheBasicStrategyMove() {
            var keys = new ScriptedKeys(Key('?'), Key('?'), Key('h'), Key('q'));
            var harness = new Harness(keys);

            var summary = await harness.RunAsync();

            Assert.Contains(harness.Screen.Frames, frame => frame.Contains("Basic strategy says Hit.") && frame.Contains("Hit on 16 when dealer shows 7 or above."));
            Assert.Equal(1, summary.HintsRequested);
            Assert.Equal(1, summary.DecisionsMatchingStrategy);
        }

        [Fact]
        public async Task Test_QuitDuringAHand_ShowsTheSummaryWithoutThatHand() {
            var harness = new Harness(new ScriptedKeys(Key('q')));

            var summary = await harness.RunAsync();

            Assert.Equal(0, summary.HandsPlayed);
            Assert.Equal(1000, summary.FinalBankroll);
        }

        [Fact]
        public async Task Test_CtrlC_EndsTheSessionWithASummary() {
            using var cts = new CancellationTokenSource();
            var keys = new ScriptedKeys(Key('h'), Key(ConsoleKey.Enter)) { OnEmpty = cts.Cancel };
            var harness = new Harness(keys);

            var summary = await harness.RunAsync(cts.Token);

            Assert.Equal(1, summary.HandsPlayed);
            Assert.Equal(1025, summary.FinalBankroll);
        }

        [Fact]
        public async Task Test_OutOfMoney_ResetOrEnd() {
            var keys = new ScriptedKeys(
                Key('s'),                // lose the whole $25
                Key(ConsoleKey.Enter),   // ignored: there's no money for a bet
                Key('r'),                // reset to $25
                Key('q'));
            var harness = new Harness(keys, new PlaySettings { Bankroll = 25, Bet = 25 });

            var summary = await harness.RunAsync();

            Assert.Contains(harness.Screen.Frames, frame => frame.Contains("You're out of money.  [R] reset to $25 · [Q] end the session"));
            Assert.Equal(1, summary.HandsPlayed);
            Assert.Equal(1, summary.BankrollResets);
            Assert.Equal(25, summary.FinalBankroll);
            Assert.Equal(-25, summary.NetWinnings);
        }

        [Fact]
        public async Task Test_ShowCount_FromSettingsAndWithC() {
            var keys = new ScriptedKeys(Key('h'), Key('c'), Key('q'));
            var harness = new Harness(keys, new PlaySettings { ShowCount = true, Bet = 25 });

            await harness.RunAsync();

            Assert.Contains("Count", harness.Screen.Frames.First(frame => frame.Contains("[H]it")));
            Assert.DoesNotContain("Count", harness.Screen.LastFrame);
        }

        [Fact]
        public async Task Test_LiveScreen_DrawsInPlaceWithoutClearingTheScreen() {
            var writer = new System.IO.StringWriter();
            var console = Spectre.Console.AnsiConsole.Create(new Spectre.Console.AnsiConsoleSettings {
                Ansi = Spectre.Console.AnsiSupport.Yes,
                ColorSystem = Spectre.Console.ColorSystemSupport.TrueColor,
                Interactive = Spectre.Console.InteractionSupport.Yes,
                Out = new Spectre.Console.AnsiConsoleOutput(writer),
            });
            console.Profile.Width = 80;
            var game = new ConsoleGame(
                new LiveTableScreen(console),
                new ScriptedKeys(Key('h'), Key(ConsoleKey.Enter), Key('s'), Key('q')),
                FakeSettingsPanel.Unused,
                new PlaySettings { Bet = 25 },
                _ => null,
                tableSettings => CreateSession(SixteenAgainstSeventeen(), tableSettings),
                dealerPause: TimeSpan.FromMilliseconds(1));

            var summary = await Task.Run(() => game.Run(CancellationToken.None)).WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

            Assert.Equal(2, summary.HandsPlayed);
            var output = writer.ToString();
            Assert.Contains("Won +$25", output);
            // the live display moves the cursor up to redraw; it never clears the screen
            Assert.Contains("\u001b[", output);
            Assert.DoesNotContain("\u001b[2J", output);
        }

        [Fact]
        public async Task Test_SettingsPanel_BetweenHands_ChangesAndSavesTheSettings() {
            var panel = new FakeSettingsPanel((settings, session) => {
                Assert.NotNull(session);
                session!.ChangeNumberOfDecks(4);
                return settings with { Decks = 4, ShowCount = true, Bet = 50 };
            });
            var keys = new ScriptedKeys(Key('h'), Key('o'), Key(ConsoleKey.Enter), Key('s'), Key('q'));
            var harness = new Harness(keys, panel: panel);

            await harness.RunAsync();

            Assert.Equal(1, panel.Calls);
            Assert.Equal(1, harness.Saves);
            Assert.Equal(new PlaySettings { Decks = 4, ShowCount = true, Bet = 50 }, harness.Saved);
            Assert.Equal(2, harness.Screen.Runs);
            Assert.Equal(4 * 52, harness.Game.Session.Game.Cards.GetTotalNumCards());
            Assert.Equal(50, harness.Game.Session.Player.GetAllHands().Last().Bet);
            Assert.Contains("Count", harness.Screen.LastFrame);
        }
    }
}
