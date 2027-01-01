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
using System.Diagnostics;

namespace SayedHa.Blackjack.Shared.Roulette {
    public class RoulettePlayer {
        /// <summary>
        /// Creates a player. When seed is set, the same seed gives the same sequence of spins.
        /// </summary>
        public RoulettePlayer(int? seed = null) {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public Task PlayAsync(GameSettings settings, List<IGameRecorder> recorders) {
            Debug.Assert(settings != null);
            Debug.Assert(recorders != null);

            var board = Board.BuildBoard(settings);
            return PlayAsync(board, settings, recorders);
        }
        public Task PlayAsync(Board board, GameSettings settings, List<IGameRecorder> recorders) {
            Debug.Assert(board != null);
            Debug.Assert(settings != null);
            Debug.Assert(recorders != null);

            Play(board, settings.NumberOfSpins, recorders);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Plays numberOfSpins spins and returns the number of spins played. Play stops early when
        /// every recorder is a betting recorder that has gone bankrupt and stops when bankrupt, or when
        /// cancellationToken is canceled. Cancellation doesn't throw, so the spins played so far can be reported.
        /// </summary>
        public long Play(Board board, long numberOfSpins, List<IGameRecorder> recorders, CancellationToken cancellationToken = default) {
            var cells = board.Cells!;
            var recorderArray = recorders.ToArray();
            bool canStopEarly = recorderArray.Length > 0 && recorderArray.All(r => !r.IsObserver);

            long spin = 0;
            for (; spin < numberOfSpins && !cancellationToken.IsCancellationRequested; spin++) {
                if (canStopEarly && AllBankrupt(recorderArray)) {
                    break;
                }
                var spinValue = cells[_random.Next(cells.Count)];
                foreach (var recorder in recorderArray) {
                    recorder.RecordSpin(spinValue);
                }
            }
            return spin;
        }

        private static bool AllBankrupt(IGameRecorder[] recorders) {
            foreach (var recorder in recorders) {
                if (!(recorder.StopWhenBankrupt && recorder.IsBankrupt)) {
                    return false;
                }
            }
            return true;
        }

        private readonly Random _random;
        // max is exclusive
        public int GetRandomNum(int max) =>
            _random.Next(max);
    }
}
