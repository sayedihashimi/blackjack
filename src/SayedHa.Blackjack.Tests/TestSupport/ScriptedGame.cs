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
using SayedHa.Blackjack.Shared.Players;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SayedHa.Blackjack.Tests.TestSupport {
    /// <summary>
    /// Builds a one-player game with a fixed deck and a scripted player, for tests.
    /// </summary>
    internal static class ScriptedGame {
        /// <summary>
        /// GameFactory burns the first card of the deck, so start the list with an extra card.
        /// The cards are then dealt in order: two to the player, two to the dealer, then hits.
        /// </summary>
        public static (Game game, Bankroll bankroll) Create(List<Card> deck, Player player, int betAmount, bool validateNextAction = false, int initialBankroll = 1000) {
            var logger = NullLogger.Instance;
            var bankroll = new Bankroll(initialBankroll, logger);
            var pf = new ScriptedParticipantFactory(player, new AsyncBettingStrategy(bankroll, betAmount), logger);
            var game = new GameFactory().CreateNewGame(
                new CardDeckFactory().CreateCardDeck(deck, 1, logger),
                1,
                pf,
                pf.OpponentPlayStrategy,
                BlackjackSettings.GetBlackjackSettings().ShuffleThresholdPercent);
            game.Opponents[0].ValidateNextAction = validateNextAction;
            return (game, bankroll);
        }

        public static Card C(CardNumber number, CardSuit suit = CardSuit.Spade) => new Card { Number = number, Suit = suit };
    }

    /// <summary>
    /// Answers asynchronously with the given actions, in order. Like the console player, it
    /// stands without using an action once the hand has 21 or more.
    /// </summary>
    internal sealed class ScriptedPlayer : Player {
        private readonly Queue<HandAction> _actions;
        private readonly bool _waitForever;

        public ScriptedPlayer(params HandAction[] actions) => _actions = new Queue<HandAction>(actions);
        public ScriptedPlayer(bool waitForever) : this() => _waitForever = waitForever;

        public int NumCalls { get; private set; }
        public TaskCompletionSource Asked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override HandActionAndReason GetNextAction(Hand hand, DealerHand dealerHand, int dollarsRemaining) =>
            throw new NotSupportedException("this player only decides asynchronously");

        public override async ValueTask<HandActionAndReason> GetNextActionAsync(Hand hand, DealerHand dealerHand, int dollarsRemaining, CancellationToken cancellationToken = default) {
            NumCalls++;
            Asked.TrySetResult();
            if (_waitForever) {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            await Task.Yield();
            if (hand.GetScore() >= 21) {
                return new HandActionAndReason(HandAction.Stand, "21 or more");
            }
            return new HandActionAndReason(_actions.Dequeue(), "scripted");
        }
    }

    internal sealed class AsyncBettingStrategy : BettingStrategy {
        private readonly int _betAmount;
        public AsyncBettingStrategy(Bankroll bankroll, int betAmount) : base(bankroll) => _betAmount = betAmount;

        public override int GetNextBetAmount(Game game) =>
            throw new NotSupportedException("this strategy only decides asynchronously");

        public override async ValueTask<int> GetNextBetAmountAsync(Game game, CancellationToken cancellationToken = default) {
            await Task.Yield();
            return _betAmount;
        }
    }

    internal sealed class ScriptedParticipantFactory : ParticipantFactory {
        private readonly Player _player;
        public ScriptedParticipantFactory(Player player, BettingStrategy bettingStrategy, ILogger logger)
            : base(bettingStrategy, OpponentPlayStrategy.UserInput, logger) => _player = player;

        public override Participant CreateNewOpponent(OpponentPlayStrategy strategy, ILogger logger) =>
            new Participant(ParticipantRole.Player, _player, BettingStrategy);
    }
}
