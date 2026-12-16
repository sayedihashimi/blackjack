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
namespace SayedHa.Blackjack.Cli.Play {
    /// <summary>Reads one key press at a time.</summary>
    public interface IKeyReader {
        /// <summary>Waits for a key. Throws <see cref="OperationCanceledException"/> when canceled.</summary>
        ConsoleKeyInfo ReadKey(CancellationToken cancellationToken);
    }

    /// <summary>
    /// Reads keys from the console without showing them. It polls, so that Ctrl+C, which cancels
    /// the token, ends the wait.
    /// </summary>
    public sealed class ConsoleKeyReader : IKeyReader {
        public ConsoleKeyInfo ReadKey(CancellationToken cancellationToken) {
            while (true) {
                cancellationToken.ThrowIfCancellationRequested();
                if (Console.KeyAvailable) {
                    return Console.ReadKey(intercept: true);
                }
                cancellationToken.WaitHandle.WaitOne(25);
            }
        }
    }
}
