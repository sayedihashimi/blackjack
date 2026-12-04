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
using Xunit;

namespace SayedHa.Blackjack.Tests {
    /// <summary>
    /// Plays games with a player and a betting strategy that answer asynchronously, the way a
    /// player that waits for a click does.
    /// </summary>
    public class GameRunnerAsyncTests {
        private readonly ILogger _logger = NullLogger.Instance;

        // GameFactory burns the first card; then player: 10 + 6 = 16, dealer: 10 + 7 = 17,
        // then a 5 for the player's hit
        private static List<Card> GetDeck() => new() {
            new Card { Number = CardNumber.Nine, Suit = CardSuit.Heart },
            new Card { Number = CardNumber.Ten, Suit = CardSuit.Spade },
            new Card { Number = CardNumber.Six, Suit = CardSuit.Club },
            new Card { Number = CardNumber.Ten, Suit = CardSuit.Heart },
            new Card { Number = CardNumber.Seven, Suit = CardSuit.Diamond },
            new Card { Number = CardNumber.Five, Suit = CardSuit.Club },
            new Card { Number = CardNumber.Two, Suit = CardSuit.Spade },
            new Card { Number = CardNumber.Three, Suit = CardSuit.Spade },
            new Card { Number = CardNumber.Four, Suit = CardSuit.Spade },
        };

        private (Game game, Bankroll bankroll) CreateGame(ScriptedPlayer player, int betAmount, bool validateNextAction = false) {
            var bankroll = new Bankroll(1000, _logger);
            var pf = new ScriptedParticipantFactory(player, new AsyncBettingStrategy(bankroll, betAmount), _logger);
            var game = new GameFactory().CreateNewGame(
                new CardDeckFactory().CreateCardDeck(GetDeck(), 1, _logger),
                1,
                pf,
                pf.OpponentPlayStrategy,
                BlackjackSettings.GetBlackjackSettings().ShuffleThresholdPercent);
            game.Opponents[0].ValidateNextAction = validateNextAction;
            return (game, bankroll);
        }

        [Fact]
        public async Task Test_PlayGameAsync_WaitsForPlayerAndBet() {
            var player = new ScriptedPlayer(HandAction.Hit, HandAction.Stand);
            var (game, bankroll) = CreateGame(player, betAmount: 25);

            var result = await new GameRunner(_logger).PlayGameAsync(game, TestContext.Current.CancellationToken);

            Assert.NotNull(result);
            var hand = game.Opponents[0].Hands[0];
            Assert.Equal(25, hand.Bet);
            Assert.Equal(21, hand.GetScore());
            Assert.Equal(17, game.Dealer.Hands[0].GetScore());
            Assert.Equal(HandResult.OpponentWon, hand.HandResult);
            Assert.Equal(1025, bankroll.DollarsRemaining);
            Assert.Equal(2, player.NumCalls);
        }

        [Fact]
        public async Task Test_PlayGameAsync_HintsAskAgainAfterWrongAction() {
            // basic strategy hits 16 against a dealer 10, so the first Stand is wrong
            var player = new ScriptedPlayer(HandAction.Stand, HandAction.Hit, HandAction.Stand);
            var (game, _) = CreateGame(player, betAmount: 10, validateNextAction: true);
            var runner = new GameRunner(_logger);
            var wrongActions = new List<(HandAction selected, HandAction correct)>();
            runner.WrongNextActionSelected += (_, e) => {
                var args = (WrongNextActionSelected)e;
                wrongActions.Add((args.NextActionSelected, args.CorrectAction.HandAction));
            };

            await runner.PlayGameAsync(game, TestContext.Current.CancellationToken);

            Assert.Equal(new[] { (HandAction.Stand, HandAction.Hit) }, wrongActions);
            Assert.Equal(21, game.Opponents[0].Hands[0].GetScore());
            Assert.Equal(3, player.NumCalls);
        }

        [Fact]
        public void Test_PlayGame_RejectsPlayerThatDoesNotDecideSynchronously() {
            var player = new ScriptedPlayer(HandAction.Stand);
            var (game, _) = CreateGame(player, betAmount: 10);

            Assert.Throws<InvalidOperationException>(() => new GameRunner(_logger).PlayGame(game));
        }

        [Fact]
        public async Task Test_PlayGameAsync_CanBeCancelled() {
            var player = new ScriptedPlayer(waitForever: true);
            var (game, _) = CreateGame(player, betAmount: 10);
            using var cts = new CancellationTokenSource();

            var play = new GameRunner(_logger).PlayGameAsync(game, cts.Token).AsTask();
            await player.Asked.Task.WaitAsync(TestContext.Current.CancellationToken);
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => play);
        }

        private sealed class ScriptedPlayer : Player {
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
                return new HandActionAndReason(_actions.Dequeue(), "scripted");
            }
        }

        private sealed class AsyncBettingStrategy : BettingStrategy {
            private readonly int _betAmount;
            public AsyncBettingStrategy(Bankroll bankroll, int betAmount) : base(bankroll) => _betAmount = betAmount;

            public override int GetNextBetAmount(Game game) =>
                throw new NotSupportedException("this strategy only decides asynchronously");

            public override async ValueTask<int> GetNextBetAmountAsync(Game game, CancellationToken cancellationToken = default) {
                await Task.Yield();
                return _betAmount;
            }
        }

        private sealed class ScriptedParticipantFactory : ParticipantFactory {
            private readonly Player _player;
            public ScriptedParticipantFactory(Player player, BettingStrategy bettingStrategy, ILogger logger)
                : base(bettingStrategy, OpponentPlayStrategy.UserInput, logger) => _player = player;

            public override Participant CreateNewOpponent(OpponentPlayStrategy strategy, ILogger logger) =>
                new Participant(ParticipantRole.Player, _player, BettingStrategy);
        }
    }
}
