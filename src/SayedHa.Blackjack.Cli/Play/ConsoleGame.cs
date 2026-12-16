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

namespace SayedHa.Blackjack.Cli.Play {
    /// <summary>
    /// Runs one session of blackjack play: it draws the table from a <see cref="BlackjackSession"/>
    /// and turns key presses into bets and moves. Drawing, input and settings come in through
    /// interfaces, so tests can play a whole session without a terminal.
    /// </summary>
    public sealed class ConsoleGame {
        private enum Exit { Ended, Quit, Settings }

        private readonly ITableScreen _screen;
        private readonly IKeyReader _keys;
        private readonly ISettingsPanel _panel;
        private readonly Func<PlaySettings, string?> _saveSettings;
        private readonly Func<TableSettings, BlackjackSession> _createSession;
        private readonly TimeSpan _dealerPause;
        private readonly object _renderLock = new();
        private readonly SemaphoreSlim _signal = new(0);
        private readonly TableUiState _ui = new();

        private ITableDisplay? _display;
        private BlackjackSession? _session;
        private Task _run = Task.CompletedTask;
        private CancellationToken _token;
        private bool _autoBet = true;
        private int _lastDealerCards = -1;

        /// <param name="screen">Where the table is drawn.</param>
        /// <param name="keys">Where the key presses come from.</param>
        /// <param name="panel">The settings panel that O opens between hands.</param>
        /// <param name="settings">The settings for this session.</param>
        /// <param name="saveSettings">Saves the settings changed in the settings panel; returns a warning or null.</param>
        /// <param name="createSession">Creates the session; tests pass one with a fixed deck.</param>
        /// <param name="dealerPause">The pause before each of the dealer's cards, unless <see cref="PlaySettings.Fast"/> is on.</param>
        public ConsoleGame(
            ITableScreen screen,
            IKeyReader keys,
            ISettingsPanel panel,
            PlaySettings settings,
            Func<PlaySettings, string?> saveSettings,
            Func<TableSettings, BlackjackSession>? createSession = null,
            TimeSpan? dealerPause = null) {
            _screen = screen;
            _keys = keys;
            _panel = panel;
            Settings = settings;
            _saveSettings = saveSettings;
            _createSession = createSession ?? (tableSettings => new BlackjackSession(tableSettings));
            _dealerPause = dealerPause ?? TimeSpan.FromMilliseconds(400);
        }

        /// <summary>The current settings, including the changes made in the settings panel.</summary>
        public PlaySettings Settings { get; private set; }

        public BlackjackSession Session => _session ?? throw new InvalidOperationException("The session hasn't started.");

        /// <summary>
        /// Plays until the player quits, ends the session, or <paramref name="cancellationToken"/>
        /// is canceled (Ctrl+C), and returns the summary. A hand that isn't finished doesn't count.
        /// </summary>
        public SessionSummary Run(CancellationToken cancellationToken) {
            _token = cancellationToken;
            var session = _session = _createSession(new TableSettings(Settings.Decks, Settings.Bankroll, Settings.Hints));
            _ui.ShowCount = Settings.ShowCount;
            _ui.NextBet = Settings.StartingBet;
            session.Changed += OnSessionChanged;

            using var sessionCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _run = session.RunAsync(sessionCts.Token);
            _run.ContinueWith(_ => _signal.Release(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            try {
                while (true) {
                    var exit = _screen.Run(display => {
                        lock (_renderLock) {
                            _display = display;
                        }
                        try {
                            return Play();
                        }
                        finally {
                            lock (_renderLock) {
                                _display = null;
                            }
                        }
                    });

                    if (exit == Exit.Settings) {
                        ApplySettings(_panel.Edit(Settings, session));
                        continue;
                    }
                    break;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
                // Ctrl+C: end the session and show the summary
            }
            finally {
                sessionCts.Cancel();
                session.Changed -= OnSessionChanged;
            }

            try {
                _run.Wait(TimeSpan.FromSeconds(5), CancellationToken.None);
            }
            catch (AggregateException ex) when (ex.InnerExceptions.All(e => e is OperationCanceledException)) {
            }
            return SessionSummary.From(session);
        }

        private Exit Play() {
            Render();
            while (true) {
                WaitForInput();
                if (_run.IsCompleted) {
                    return Exit.Ended;
                }
                var exit = Session.Phase switch {
                    TablePhase.Betting => ChooseBet(),
                    TablePhase.PlayerTurn => ChooseMove(),
                    TablePhase.RoundOver => BetweenHands(),
                    _ => null,
                };
                if (exit is not null) {
                    return exit.Value;
                }
            }
        }

        private void WaitForInput() {
            while (!Session.IsWaitingForInput && !_run.IsCompleted) {
                _signal.Wait(_token);
            }
        }

        private Exit? ChooseBet() {
            var session = Session;
            if (_autoBet && session.IsValidBet(_ui.NextBet)) {
                session.PlaceBet(_ui.NextBet);
                return null;
            }

            if (!session.IsValidBet(_ui.NextBet)) {
                // the bankroll doesn't cover the last bet: start from the largest bet it covers
                _ui.NextBet = session.AvailableBets.Where(bet => bet <= _ui.NextBet).DefaultIfEmpty(session.AvailableBets[0]).Max();
            }
            _ui.EditingBet = true;
            _ui.TypedBet = string.Empty;
            Render();
            while (true) {
                var key = _keys.ReadKey(_token);
                _ui.Message = null;
                switch (key.Key) {
                    case ConsoleKey.Enter:
                        var amount = _ui.TypedBet.Length > 0 ? int.Parse(_ui.TypedBet) : _ui.NextBet;
                        if (session.IsValidBet(amount)) {
                            _ui.NextBet = amount;
                            _ui.TypedBet = string.Empty;
                            _ui.EditingBet = false;
                            _autoBet = true;
                            session.PlaceBet(amount);
                            return null;
                        }
                        _ui.Message = BetRangeMessage(session);
                        break;
                    case ConsoleKey.LeftArrow:
                        _ui.TypedBet = string.Empty;
                        _ui.NextBet = session.AvailableBets.Where(bet => bet < _ui.NextBet).DefaultIfEmpty(session.AvailableBets[0]).Max();
                        break;
                    case ConsoleKey.RightArrow:
                        _ui.TypedBet = string.Empty;
                        _ui.NextBet = session.AvailableBets.Where(bet => bet > _ui.NextBet).DefaultIfEmpty(session.AvailableBets[^1]).Min();
                        break;
                    case ConsoleKey.Backspace:
                        if (_ui.TypedBet.Length > 0) {
                            _ui.TypedBet = _ui.TypedBet[..^1];
                        }
                        break;
                    case ConsoleKey.Escape:
                        _ui.TypedBet = string.Empty;
                        break;
                    default:
                        if (char.IsAsciiDigit(key.KeyChar)) {
                            if (_ui.TypedBet.Length < 7 && !(_ui.TypedBet.Length == 0 && key.KeyChar == '0')) {
                                _ui.TypedBet += key.KeyChar;
                            }
                        }
                        else if (IsKey(key, 'Q')) {
                            return Exit.Quit;
                        }
                        else if (IsKey(key, 'C')) {
                            _ui.ShowCount = !_ui.ShowCount;
                        }
                        break;
                }
                Render();
            }
        }

        private static string BetRangeMessage(BlackjackSession session) {
            var bets = session.AvailableBets;
            if (bets.Count == 1) {
                return $"The only bet you can make now is {Money.Format(bets[0])}.";
            }
            var max = (int)Math.Floor(session.Bankroll.DollarsRemaining) / BetAmounts.MinimumBet * BetAmounts.MinimumBet;
            return $"Bets go from {Money.Format(BetAmounts.MinimumBet)} to {Money.Format(max)}, in steps of {Money.Format(BetAmounts.MinimumBet)}.";
        }

        private Exit? ChooseMove() {
            var session = Session;
            Render();
            var key = _keys.ReadKey(_token);
            _ui.Message = null;
            HandAction? action = char.ToUpperInvariant(key.KeyChar) switch {
                'H' => HandAction.Hit,
                'S' => HandAction.Stand,
                'D' => HandAction.Double,
                'P' => HandAction.Split,
                _ => null,
            };
            if (action is HandAction move) {
                // any other key, or a move that isn't allowed now, is ignored
                if (session.AvailableActions.Contains(move)) {
                    _ui.Hint = null;
                    session.ChooseAction(move);
                }
            }
            else if (key.KeyChar == '?') {
                _ui.Hint = session.GetHint();
            }
            else if (IsKey(key, 'C')) {
                _ui.ShowCount = !_ui.ShowCount;
            }
            else if (IsKey(key, 'Q')) {
                return Exit.Quit;
            }
            return null;
        }

        private Exit? BetweenHands() {
            var session = Session;
            _ui.Hint = null;
            Render();
            var key = _keys.ReadKey(_token);
            _ui.Message = null;
            if (session.IsOutOfMoney) {
                if (IsKey(key, 'R')) {
                    session.ResetBankroll();
                }
                else if (IsKey(key, 'Q')) {
                    session.EndSession();
                }
                return null;
            }

            if (key.Key == ConsoleKey.Enter) {
                _autoBet = true;
                session.NextRound();
            }
            else if (IsKey(key, 'B')) {
                _autoBet = false;
                session.NextRound();
            }
            else if (IsKey(key, 'O')) {
                return Exit.Settings;
            }
            else if (IsKey(key, 'C')) {
                _ui.ShowCount = !_ui.ShowCount;
            }
            else if (IsKey(key, 'Q')) {
                session.EndSession();
            }
            return null;
        }

        private void ApplySettings(PlaySettings settings) {
            if (settings.StartingBet != Settings.StartingBet) {
                _ui.NextBet = settings.StartingBet;
            }
            if (settings.ShowCount != Settings.ShowCount) {
                _ui.ShowCount = settings.ShowCount;
            }
            Settings = settings;
            _ui.Message = _saveSettings(settings);
        }

        private static bool IsKey(ConsoleKeyInfo key, char letter) => char.ToUpperInvariant(key.KeyChar) == letter;

        private void Render() {
            lock (_renderLock) {
                _display?.Show(TableView.Render(Session, _ui));
            }
        }

        /// <summary>
        /// Runs on the engine's thread whenever the table changes. While the dealer plays, it
        /// pauses after the hole card is turned over and after each card, so you can follow along.
        /// </summary>
        private void OnSessionChanged() {
            bool shown;
            lock (_renderLock) {
                shown = _display is not null;
                Render();
            }

            var game = Session.Game;
            if (game.Status == GameStatus.DealerPlaying) {
                var dealerCards = game.Dealer.Hands.Count > 0 ? game.Dealer.Hands[0].DealtCards.Count : 0;
                if (dealerCards != _lastDealerCards) {
                    _lastDealerCards = dealerCards;
                    if (shown && !Settings.Fast && _dealerPause > TimeSpan.Zero) {
                        _token.WaitHandle.WaitOne(_dealerPause);
                    }
                }
            }
            else {
                _lastDealerCards = -1;
            }
            _signal.Release();
        }
    }
}
