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
using System.Globalization;

namespace SayedHa.Blackjack.Shared.Roulette {
    /// <summary>
    /// Builds one CSV line in a reused buffer, so writing a line per spin doesn't allocate.
    /// </summary>
    internal sealed class CsvLineBuilder {
        private char[] _buffer = new char[256];
        private int _length;

        public CsvLineBuilder Append(ReadOnlySpan<char> value) {
            EnsureCapacity(value.Length);
            value.CopyTo(_buffer.AsSpan(_length));
            _length += value.Length;
            return this;
        }

        public CsvLineBuilder Append(char value) {
            EnsureCapacity(1);
            _buffer[_length++] = value;
            return this;
        }

        public CsvLineBuilder Append(long value) {
            int written;
            while (!value.TryFormat(_buffer.AsSpan(_length), out written, default, CultureInfo.InvariantCulture)) {
                EnsureCapacity(_buffer.Length);
            }
            _length += written;
            return this;
        }

        /// <summary>
        /// Writes the line followed by the writer's NewLine, and clears the builder.
        /// </summary>
        public void WriteLineTo(TextWriter writer) {
            writer.Write(_buffer, 0, _length);
            writer.WriteLine();
            _length = 0;
        }

        private void EnsureCapacity(int additional) {
            if (_length + additional > _buffer.Length) {
                Array.Resize(ref _buffer, Math.Max(_buffer.Length * 2, _length + additional));
            }
        }
    }
}
