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
using SayedHa.Blackjack.Shared.Betting;
using SayedHa.Blackjack.Shared.Blackjack;
using SayedHa.Blackjack.Shared.Players;
using ILogger = SayedHa.Blackjack.Shared.ILogger;

namespace SayedHa.Blackjack.Web.Play;

/// <summary>
/// What the table is waiting for.
/// </summary>
public enum TablePhase {
    /// <summary>Waiting for the player to choose a bet.</summary>
    Betting,
    /// <summary>Waiting for the player to choose an action for <see cref="BlackjackSession.ActiveHand"/>.</summary>
    PlayerTurn,
    /// <summary>The round is over; waiting for the next round or the end of the session.</summary>
    RoundOver,
    /// <summary>The session has ended; the summary is shown.</summary>
    Summary,
}

/// <summary>
/// The choices on the setup screen, the same as the ones blackjack play asks for.
/// </summary>
public sealed record TableSettings(int NumberOfDecks, int InitialBankroll, bool EnableHints) {
    public static readonly int[] DeckChoices = { 2, 4, 6, 8, 10 };
    public static readonly int[] BankrollChoices = { 1000, 10000, 100000 };
}

/// <summary>
/// One person's blackjack session in the browser. It runs the game engine and pauses it
/// whenever the engine needs a decision, until the page calls <see cref="PlaceBet"/>,
/// <see cref="ChooseAction"/>, <see cref="NextRound"/> or <see cref="EndSession"/>.
/// Nothing is stored; the session lives only as long as the page.
/// </summary>
public sealed class BlackjackSession {
    private readonly GameRunner _runner;
    private TaskCompletionSource<int>? _pendingBet;
    private TaskCompletionSource<HandAction>? _pendingAction;
    private TaskCompletionSource<bool>? _pendingNextRound;
    private readonly List<string> _notices = new();

    public BlackjackSession(TableSettings settings) : this(settings, null) { }

    /// <param name="createGame">Creates the game for the given participants; tests pass a fixed deck.</param>
    internal BlackjackSession(TableSettings settings, Func<ParticipantFactory, Game>? createGame) {
        Settings = settings;
        var logger = NullLogger.Instance;
        _runner = new GameRunner(logger);
        Bankroll = new Bankroll(settings.InitialBankroll, logger);
        var participantFactory = new WebParticipantFactory(this, new WebBettingStrategy(this, Bankroll), logger);
        Game = createGame is null
            // like blackjack play: one player, and the first card is burned
            ? _runner.CreateNewGame(settings.NumberOfDecks, 1, participantFactory, discardFirstCard: true)
            : createGame(participantFactory);
        Player = Game.Opponents[0];
        Player.ValidateNextAction = settings.EnableHints;
        Report = new SessionReportData(Player);

        _runner.CardReceived += (_, _) => OnChanged();
        _runner.BetAmountConfigured += (_, _) => OnChanged();
        _runner.NextActionSelected += (_, _) => OnChanged();
        _runner.ShufflingCards += (_, _) => AddNotice("Shuffling the cards.");
        _runner.PlayerHasBlackjack += (_, _) => AddNotice("Blackjack!");
        _runner.DealerHasBlackjack += (_, _) => AddNotice("The dealer has blackjack.");
        _runner.WrongNextActionSelected += (_, e) => {
            if (e is WrongNextActionSelected wrong) {
                Report.AddWrongNextActionSelected(wrong.NextActionSelected, wrong.CorrectAction);
                LastWrongAction = wrong;
                OnChanged();
            }
        };
    }

    /// <summary>Raised whenever something on the table changes.</summary>
    public event Action? Changed;

    public TableSettings Settings { get; }
    public Game Game { get; }
    public Participant Player { get; }
    public Bankroll Bankroll { get; }
    public SessionReportData Report { get; }
    public TablePhase Phase { get; private set; } = TablePhase.Betting;

    /// <summary>The hand that the player is choosing an action for.</summary>
    public Hand? ActiveHand { get; private set; }

    /// <summary>The bets the player can choose from now.</summary>
    public IReadOnlyList<int> AvailableBets { get; private set; } = Array.Empty<int>();

    /// <summary>The actions the player can choose from now, for <see cref="ActiveHand"/>.</summary>
    public IReadOnlyList<HandAction> AvailableActions { get; private set; } = Array.Empty<HandAction>();

    /// <summary>With hints on, the last action that did not follow basic strategy, until the next valid choice.</summary>
    public WrongNextActionSelected? LastWrongAction { get; private set; }

    /// <summary>Messages for the current round, such as a shuffle or a blackjack.</summary>
    public IReadOnlyList<string> Notices => _notices;

    /// <summary>The dealer's first card stays face down until the dealer plays.</summary>
    public bool HideDealerHoleCard => Game.Status == GameStatus.InPlay;

    /// <summary>With less than the minimum bet left, the player can only reset the bankroll or stop.</summary>
    public bool IsOutOfMoney => Bankroll.DollarsRemaining < BetAmounts.MinimumBet;

    public HiLoCount Count => new BasicHiLoStrategy(Bankroll, 5, 20).GetCount(Game.Cards);

    /// <summary>An error that stopped the session, if any.</summary>
    public Exception? Error { get; private set; }

    /// <summary>
    /// Plays rounds until the session ends. The returned task completes when the player ends
    /// the session or <paramref name="cancellationToken"/> is canceled.
    /// </summary>
    public async Task RunAsync(CancellationToken cancellationToken = default) {
        try {
            while (true) {
                _notices.Clear();
                await _runner.PlayGameAsync(Game, cancellationToken);
                ActiveHand = null;
                AvailableActions = Array.Empty<HandAction>();
                Phase = TablePhase.RoundOver;
                _pendingNextRound = new(TaskCreationOptions.RunContinuationsAsynchronously);
                OnChanged();

                using (cancellationToken.Register(() => _pendingNextRound.TrySetCanceled(cancellationToken))) {
                    if (!await _pendingNextRound.Task) {
                        break;
                    }
                }
            }
            Phase = TablePhase.Summary;
            OnChanged();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            throw;
        }
        catch (Exception ex) {
            Error = ex;
            OnChanged();
        }
    }

    public void PlaceBet(int amount) {
        if (Phase != TablePhase.Betting || _pendingBet is null || !AvailableBets.Contains(amount)) {
            throw new InvalidOperationException($"A bet of {amount} cannot be placed now.");
        }
        AvailableBets = Array.Empty<int>();
        _pendingBet.TrySetResult(amount);
    }

    public void ChooseAction(HandAction action) {
        if (Phase != TablePhase.PlayerTurn || _pendingAction is null || !AvailableActions.Contains(action)) {
            throw new InvalidOperationException($"'{action}' cannot be chosen now.");
        }
        _pendingAction.TrySetResult(action);
    }

    public void NextRound() {
        if (Phase != TablePhase.RoundOver || _pendingNextRound is null || IsOutOfMoney) {
            throw new InvalidOperationException("The next round cannot start now.");
        }
        _pendingNextRound.TrySetResult(true);
    }

    /// <summary>Restores the initial bankroll, as blackjack play offers when the money runs out.</summary>
    public void ResetBankroll() {
        if (Phase != TablePhase.RoundOver || !IsOutOfMoney) {
            throw new InvalidOperationException("The bankroll can only be reset after a round, when the money has run out.");
        }
        Bankroll.DollarsRemaining = Bankroll.InitialBankroll;
        AddNotice($"Your bankroll has been restored to {Money.Format(Bankroll.DollarsRemaining)}.");
    }

    public void EndSession() {
        if (Phase != TablePhase.RoundOver || _pendingNextRound is null) {
            throw new InvalidOperationException("The session can only end between rounds.");
        }
        _pendingNextRound.TrySetResult(false);
    }

    internal async ValueTask<int> WaitForBetAsync(CancellationToken cancellationToken) {
        Phase = TablePhase.Betting;
        AvailableBets = BetAmounts.GetAvailableBetAmounts(Bankroll.DollarsRemaining);
        _pendingBet = new(TaskCreationOptions.RunContinuationsAsynchronously);
        OnChanged();
        using (cancellationToken.Register(() => _pendingBet.TrySetCanceled(cancellationToken))) {
            return await _pendingBet.Task;
        }
    }

    internal async ValueTask<HandAction> WaitForActionAsync(Hand hand, CancellationToken cancellationToken) {
        Phase = TablePhase.PlayerTurn;
        ActiveHand = hand;
        AvailableActions = hand.GetValidActions((int)Math.Floor(Bankroll.DollarsRemaining)).ToArray();
        _pendingAction = new(TaskCreationOptions.RunContinuationsAsynchronously);
        OnChanged();
        HandAction action;
        using (cancellationToken.Register(() => _pendingAction.TrySetCanceled(cancellationToken))) {
            action = await _pendingAction.Task;
        }
        LastWrongAction = null;
        return action;
    }

    private void AddNotice(string notice) {
        _notices.Add(notice);
        OnChanged();
    }

    private void OnChanged() => Changed?.Invoke();

    private sealed class WebPlayer : Player {
        private readonly BlackjackSession _session;
        public WebPlayer(BlackjackSession session) => _session = session;

        public override HandActionAndReason GetNextAction(Hand hand, DealerHand dealerHand, int dollarsRemaining) =>
            throw new NotSupportedException("The web player decides asynchronously; use GameRunner.PlayGameAsync.");

        public override async ValueTask<HandActionAndReason> GetNextActionAsync(Hand hand, DealerHand dealerHand, int dollarsRemaining, CancellationToken cancellationToken = default) {
            // like blackjack play: nothing to decide at 21 or more
            if (hand.GetScore() >= 21) {
                return new(HandAction.Stand, "player choice");
            }
            return new(await _session.WaitForActionAsync(hand, cancellationToken), "player choice");
        }
    }

    private sealed class WebBettingStrategy : BettingStrategy {
        private readonly BlackjackSession _session;
        public WebBettingStrategy(BlackjackSession session, Bankroll bankroll) : base(bankroll) => _session = session;

        public override int GetNextBetAmount(Game game) =>
            throw new NotSupportedException("The web betting strategy decides asynchronously; use GameRunner.PlayGameAsync.");

        public override ValueTask<int> GetNextBetAmountAsync(Game game, CancellationToken cancellationToken = default) =>
            _session.WaitForBetAsync(cancellationToken);
    }

    private sealed class WebParticipantFactory : ParticipantFactory {
        private readonly BlackjackSession _session;
        public WebParticipantFactory(BlackjackSession session, BettingStrategy bettingStrategy, ILogger logger)
            : base(bettingStrategy, OpponentPlayStrategy.UserInput, logger) => _session = session;

        public override Participant CreateNewOpponent(OpponentPlayStrategy strategy, ILogger logger) =>
            new Participant(ParticipantRole.Player, new WebPlayer(_session), BettingStrategy);
    }
}
