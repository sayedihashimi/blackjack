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
using Spectre.Console;
using Spectre.Console.Rendering;

namespace SayedHa.Blackjack.Cli.Play {
    /// <summary>Shows the latest frame of the table.</summary>
    public interface ITableDisplay {
        void Show(IRenderable frame);
    }

    /// <summary>Where the table is drawn.</summary>
    public interface ITableScreen {
        /// <summary>
        /// Draws in place until <paramref name="body"/> returns. Then the last frame stays on the
        /// screen and other output, such as a prompt, can follow.
        /// </summary>
        T Run<T>(Func<ITableDisplay, T> body);
    }

    /// <summary>Draws the table in place with Spectre's live display, so it doesn't flicker.</summary>
    public sealed class LiveTableScreen : ITableScreen {
        private readonly IAnsiConsole _console;
        public LiveTableScreen(IAnsiConsole console) => _console = console;

        public T Run<T>(Func<ITableDisplay, T> body) {
            T result = default!;
            _console.Live(Text.Empty)
                .AutoClear(false)
                .Overflow(VerticalOverflow.Ellipsis)
                .Cropping(VerticalOverflowCropping.Top)
                .Start(ctx => { result = body(new LiveDisplay(ctx)); });
            return result;
        }

        private sealed class LiveDisplay : ITableDisplay {
            private readonly LiveDisplayContext _context;
            public LiveDisplay(LiveDisplayContext context) => _context = context;

            public void Show(IRenderable frame) {
                _context.UpdateTarget(frame);
                _context.Refresh();
            }
        }
    }
}
