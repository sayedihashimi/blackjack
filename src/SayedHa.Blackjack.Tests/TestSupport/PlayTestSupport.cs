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
using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace SayedHa.Blackjack.Tests.TestSupport {
    /// <summary>Fixed decks, sessions and fakes for the tests of blackjack play.</summary>
    internal static class PlayTestSupport {
        public static Card C(CardNumber number, CardSuit suit = CardSuit.Spade) => new Card { Number = number, Suit = suit };

        /// <summary>
        /// The first card is burned. Round 1: player 10 + 6 = 16, dealer 10 + 7 = 17, then a 5
        /// for the player's first hit, which makes 21. Round 2: player 9 + 9, dealer 10 + 8.
        /// Then a few spare cards.
        /// </summary>
        public static List<Card> SixteenAgainstSeventeen() => new() {
            C(CardNumber.Two),
            C(CardNumber.Ten), C(CardNumber.Six, CardSuit.Club),
            C(CardNumber.Ten, CardSuit.Heart), C(CardNumber.Seven, CardSuit.Diamond),
            C(CardNumber.Five, CardSuit.Club),
            C(CardNumber.Nine), C(CardNumber.Nine, CardSuit.Club), C(CardNumber.Ten, CardSuit.Club), C(CardNumber.Eight),
            C(CardNumber.Four), C(CardNumber.Three), C(CardNumber.Two, CardSuit.Heart),
            C(CardNumber.Four), C(CardNumber.Three), C(CardNumber.Two, CardSuit.Heart),
            C(CardNumber.Four), C(CardNumber.Three), C(CardNumber.Two, CardSuit.Heart),
        };

        /// <summary>
        /// The first card is burned. Player 8 + 8, dealer 10 + 6 = 16. After a split, hand 1 gets a 3
        /// and then hits a 2, 2, 2 and 2 (19); hand 2 gets a 10 (18). The dealer then draws a 10 and busts.
        /// </summary>
        public static List<Card> EightsSplit() => new() {
            C(CardNumber.Two),
            C(CardNumber.Eight, CardSuit.Club), C(CardNumber.Eight, CardSuit.Diamond),
            C(CardNumber.Ten), C(CardNumber.Six, CardSuit.Heart),
            C(CardNumber.Three), C(CardNumber.Ten, CardSuit.Club),
            C(CardNumber.Two), C(CardNumber.Two, CardSuit.Heart), C(CardNumber.Two, CardSuit.Club), C(CardNumber.Two, CardSuit.Diamond),
            C(CardNumber.Ten, CardSuit.Diamond),
            C(CardNumber.Four), C(CardNumber.Three), C(CardNumber.Five), C(CardNumber.Five), C(CardNumber.Five),
        };

        public static BlackjackSession CreateSession(List<Card> deck, TableSettings settings) =>
            new BlackjackSession(settings, participantFactory => new GameFactory().CreateNewGame(
                new CardDeckFactory().CreateCardDeck(deck, 1),
                1,
                participantFactory,
                participantFactory.OpponentPlayStrategy,
                BlackjackSettings.GetBlackjackSettings().ShuffleThresholdPercent));

        public static BlackjackSession CreateSession(List<Card> deck, int initialBankroll = 1000, bool enableHints = false) =>
            CreateSession(deck, new TableSettings(1, initialBankroll, enableHints));

        /// <summary>Renders to plain text, without colours, at the given width.</summary>
        public static string RenderToString(IRenderable renderable, int width = 80) {
            var writer = new StringWriter();
            var console = AnsiConsole.Create(new AnsiConsoleSettings {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Interactive = InteractionSupport.No,
                Out = new AnsiConsoleOutput(writer),
            });
            console.Profile.Width = width;
            console.Write(renderable);
            return writer.ToString();
        }

        /// <summary>Waits until the session waits for a bet, a move or the next round.</summary>
        public static async Task WaitForInputAsync(this BlackjackSession session, TablePhase phase) {
            var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Check() {
                if (session.Error is not null) {
                    reached.TrySetException(session.Error);
                }
                else if (session.IsWaitingForInput && session.Phase == phase) {
                    reached.TrySetResult();
                }
            }
            session.Changed += Check;
            try {
                Check();
                await reached.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            }
            finally {
                session.Changed -= Check;
            }
        }

        public static ConsoleKeyInfo Key(char c) => new ConsoleKeyInfo(c, ConsoleKey.NoName, false, false, false);
        public static ConsoleKeyInfo Key(ConsoleKey key) => new ConsoleKeyInfo(key == ConsoleKey.Enter ? '\r' : '\0', key, false, false, false);
    }

    /// <summary>Presses the given keys in order. When they run out, calls <see cref="OnEmpty"/> and waits until canceled.</summary>
    internal sealed class ScriptedKeys : IKeyReader {
        private readonly Queue<ConsoleKeyInfo> _keys;
        public ScriptedKeys(params ConsoleKeyInfo[] keys) => _keys = new Queue<ConsoleKeyInfo>(keys);

        public Action? OnEmpty { get; set; }

        public ConsoleKeyInfo ReadKey(CancellationToken cancellationToken) {
            if (_keys.Count > 0) {
                return _keys.Dequeue();
            }
            if (OnEmpty is null) {
                throw new InvalidOperationException("The game asked for a key after the scripted keys ran out.");
            }
            OnEmpty();
            cancellationToken.WaitHandle.WaitOne();
            cancellationToken.ThrowIfCancellationRequested();
            throw new InvalidOperationException("unreachable");
        }
    }

    /// <summary>Keeps every frame of the table, as text 80 columns wide.</summary>
    internal sealed class RecordingScreen : ITableScreen, ITableDisplay {
        private readonly object _lock = new();
        public List<string> Frames { get; } = new();
        public int Runs { get; private set; }

        public string LastFrame {
            get {
                lock (_lock) {
                    return Frames.Count > 0 ? Frames[^1] : string.Empty;
                }
            }
        }

        public T Run<T>(Func<ITableDisplay, T> body) {
            Runs++;
            return body(this);
        }

        public void Show(IRenderable frame) {
            var text = PlayTestSupport.RenderToString(frame);
            lock (_lock) {
                Frames.Add(text);
            }
        }
    }

    internal sealed class FakeSettingsPanel : ISettingsPanel {
        private readonly Func<PlaySettings, BlackjackSession?, PlaySettings> _edit;
        public FakeSettingsPanel(Func<PlaySettings, BlackjackSession?, PlaySettings> edit) => _edit = edit;
        public int Calls { get; private set; }

        public PlaySettings Edit(PlaySettings settings, BlackjackSession? session) {
            Calls++;
            return _edit(settings, session);
        }

        public static FakeSettingsPanel Unused => new((_, _) => throw new InvalidOperationException("The settings panel wasn't expected."));
    }
}
