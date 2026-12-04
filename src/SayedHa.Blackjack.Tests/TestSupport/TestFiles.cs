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

namespace SayedHa.Blackjack.Tests.TestSupport {
    /// <summary>
    /// A new, empty folder under the temp folder, deleted on dispose.
    /// </summary>
    public sealed class TempFolder : IDisposable {
        public TempFolder() {
            FullPath = Path.Combine(Path.GetTempPath(), "sayedha.blackjack.tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(FullPath);
        }

        public string FullPath { get; }

        public string Combine(string name) => Path.Combine(FullPath, name);

        public void Dispose() {
            try {
                Directory.Delete(FullPath, true);
            }
            catch (IOException) {
                // some recorders leave their files open; the folder is under temp, so leave it
            }
            catch (UnauthorizedAccessException) {
            }
        }
    }

    public static class TestFiles {
        /// <summary>
        /// Reads a file that another writer may still hold open.
        /// </summary>
        public static string ReadShared(string path) {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        public static string[] ReadSharedLines(string path) =>
            ReadShared(path).Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
    }
}
