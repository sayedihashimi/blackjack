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
using System;
using System.IO;
using Xunit;

namespace SayedHa.Blackjack.Tests.TestSupport {
    /// <summary>
    /// Tests that run a CLI end to end write to, and sometimes read, the process console.
    /// They share this collection so they never run in parallel with each other.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public class ConsoleCollection {
        public const string Name = "Console";
    }

    /// <summary>
    /// Redirects Console.Out and Console.Error until disposed.
    /// </summary>
    public sealed class ConsoleCapture : IDisposable {
        private readonly TextWriter _originalOut;
        private readonly TextWriter _originalError;
        private readonly StringWriter _out = new StringWriter();
        private readonly StringWriter _error = new StringWriter();

        public ConsoleCapture() {
            _originalOut = Console.Out;
            _originalError = Console.Error;
            Console.SetOut(_out);
            Console.SetError(_error);
        }

        public string Out => _out.ToString();
        public string Error => _error.ToString();

        public void Dispose() {
            Console.SetOut(_originalOut);
            Console.SetError(_originalError);
        }
    }
}
