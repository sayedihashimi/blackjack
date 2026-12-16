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
using SayedHa.Blackjack.Shared.Betting;
using SayedHa.Blackjack.Shared.Blackjack;
using SayedHa.Blackjack.Shared.Players;

namespace SayedHa.Blackjack.Shared.Play;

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
/// The table settings that the game engine uses: the number of decks, the starting bankroll and hints.
/// </summary>
public sealed record TableSettings(int NumberOfDecks, int InitialBankroll, bool EnableHints) {
    public static readonly int[] DeckChoices = { 2, 4, 6, 8, 10 };
    public static readonly int[] BankrollChoices = { 1000, 10000, 100000 };
}

/// <summary>
/// One person's blackjack session, for the web page and for blackjack play. It runs the game
/// engine and pauses it whenever the engine needs a decision, until the caller calls
/// <see cref="PlaceBet"/>, <see cref="ChooseAction"/>, <see cref="NextRound"/> or <see cref="EndSession"/>.
/// Nothing is stored; the session lives only as long as the page or the command.
/// </summary>
public sealed class BlackjackSession {
    private readonly GameRunner _runner;
    private TaskCompletionSource<int>? _pendingBet;
    private TaskCompletionSource<HandAction>? _pendingAction;
    private TaskCompletionSource<bool>? _pendingNextRound;
    private Hand? _strategyHand;
    private int _strategyCards;
    private readonly List<string> _notices = new();
    private readonly BasicStrategyPlayer _strategyPlayer = new(NullLogger.Instance);
    private HandActionAndReason? _strategyAction;
    private bool _hintCounted;

    public BlackjackSession(TableSettings settings) : this(settings, null) { }

    /// <param name="settings">The decks, the starting bankroll and hints.</param>
    /// <param name="createGame">Creates the game for the given participants; tests pass a fixed deck.</param>
    internal BlackjackSession(TableSettings settings, Func<ParticipantFactory, Game>? createGame) {
        Settings = settings;
        StartingBankroll = settings.InitialBankroll;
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
        _runner.ShufflingCards += (_, _) => AddNotice("Shuffling…");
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

    public TableSettings Settings { get; private set; }

    /// <summary>The initial bankroll when the session started, before any reset.</summary>
    public int StartingBankroll { get; }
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

    /// <summary>
    /// True while the session waits for <see cref="PlaceBet"/>, <see cref="ChooseAction"/>,
    /// or <see cref="NextRound"/> / <see cref="EndSession"/>, and false once the choice is made.
    /// </summary>
    public bool IsWaitingForInput => Phase switch {
        TablePhase.Betting => _pendingBet is { Task.IsCompleted: false } && AvailableBets.Count > 0,
        TablePhase.PlayerTurn => _pendingAction is { Task.IsCompleted: false } && AvailableActions.Count > 0,
        TablePhase.RoundOver => _pendingNextRound is { Task.IsCompleted: false },
        _ => false,
    };

    /// <summary>The number of moves the player chose.</summary>
    public int Decisions { get; private set; }

    /// <summary>The number of moves the player chose that matched basic strategy.</summary>
    public int DecisionsMatchingStrategy { get; private set; }

    /// <summary>The number of moves the player asked a hint for.</summary>
    public int HintsRequested { get; private set; }

    /// <summary>The number of times the bankroll was reset or changed during the session.</summary>
    public int BankrollResets { get; private set; }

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

    /// <summary>
    /// True when <paramref name="amount"/> can be bet now: one of <see cref="AvailableBets"/>, or a
    /// multiple of the minimum bet that the bankroll covers.
    /// </summary>
    public bool IsValidBet(int amount) =>
        AvailableBets.Contains(amount) ||
        (AvailableBets.Count > 0 && amount >= BetAmounts.MinimumBet && amount % BetAmounts.MinimumBet == 0 && amount <= Bankroll.DollarsRemaining);

    public void PlaceBet(int amount) {
        if (Phase != TablePhase.Betting || _pendingBet is null || !IsValidBet(amount)) {
            throw new InvalidOperationException($"A bet of {amount} cannot be placed now.");
        }
        AvailableBets = Array.Empty<int>();
        _pendingBet.TrySetResult(amount);
    }

    public void ChooseAction(HandAction action) {
        if (Phase != TablePhase.PlayerTurn || _pendingAction is null || !AvailableActions.Contains(action)) {
            throw new InvalidOperationException($"'{action}' cannot be chosen now.");
        }
        Decisions++;
        if (_strategyAction?.HandAction == action) {
            DecisionsMatchingStrategy++;
        }
        AvailableActions = Array.Empty<HandAction>();
        _pendingAction.TrySetResult(action);
    }

    /// <summary>
    /// The basic strategy move for <see cref="ActiveHand"/>, and why. Each move that the player
    /// asks a hint for counts once in <see cref="HintsRequested"/>.
    /// </summary>
    public HandActionAndReason GetHint() {
        if (Phase != TablePhase.PlayerTurn || _strategyAction is null || !IsWaitingForInput) {
            throw new InvalidOperationException("A hint is only available when it's your move.");
        }
        if (!_hintCounted) {
            _hintCounted = true;
            HintsRequested++;
        }
        return _strategyAction;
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
        BankrollResets++;
        AddNotice($"Your bankroll has been restored to {Money.Format(Bankroll.DollarsRemaining)}.");
    }

    /// <summary>Starts a new shoe with <paramref name="numberOfDecks"/> decks, between rounds.</summary>
    public void ChangeNumberOfDecks(int numberOfDecks) {
        if (Phase != TablePhase.RoundOver) {
            throw new InvalidOperationException("The number of decks can only change between rounds.");
        }
        if (numberOfDecks < 1) {
            throw new ArgumentOutOfRangeException(nameof(numberOfDecks));
        }
        Settings = Settings with { NumberOfDecks = numberOfDecks };
        Game.Cards = new CardDeckFactory().CreateCardDeck(numberOfDecks, shuffle: true);
        // like a new game: the first card of a new shoe is burned
        Game.Cards.DiscardACard();
        AddNotice($"New shoe with {numberOfDecks} decks.");
    }

    /// <summary>Resets the bankroll to a new initial amount, between rounds.</summary>
    public void ChangeInitialBankroll(int initialBankroll) {
        if (Phase != TablePhase.RoundOver) {
            throw new InvalidOperationException("The bankroll can only change between rounds.");
        }
        if (initialBankroll < BetAmounts.MinimumBet) {
            throw new ArgumentOutOfRangeException(nameof(initialBankroll));
        }
        Settings = Settings with { InitialBankroll = initialBankroll };
        Bankroll.ResetTo(initialBankroll);
        BankrollResets++;
        AddNotice($"Your bankroll has been reset to {Money.Format(initialBankroll)}.");
    }

    /// <summary>Turns hints on or off. The change applies from the next move.</summary>
    public void SetHints(bool enableHints) {
        Settings = Settings with { EnableHints = enableHints };
        Player.ValidateNextAction = enableHints;
        OnChanged();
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
        if (!ReferenceEquals(_strategyHand, hand) || _strategyCards != hand.DealtCards.Count) {
            // a new move, not the same one asked again after a hint
            _hintCounted = false;
        }
        _strategyHand = hand;
        _strategyCards = hand.DealtCards.Count;
        _strategyAction = Game.Dealer.Hands.Count > 0 && Game.Dealer.Hands[0] is DealerHand dealerHand
            ? _strategyPlayer.GetNextAction(hand, dealerHand, (int)Math.Floor(Bankroll.DollarsRemaining))
            : null;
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
