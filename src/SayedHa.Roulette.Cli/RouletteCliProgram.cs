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
using Microsoft.Extensions.DependencyInjection;
using SayedHa.Blackjack.Shared.Roulette;
using System.CommandLine;

namespace SayedHa.Roulette.Cli {
    public class RouletteCliProgram {
        private ServiceCollection _services;
        private ServiceProvider _serviceProvider;

        public RouletteCliProgram() {
            RegisterServices();
        }
        /// <summary>
        /// Creates the program with the given reporter and settings file, used by the tests.
        /// </summary>
        public RouletteCliProgram(IReporter reporter, IDefaultGameSettingsFile defaultGameSettingsFile) {
            _services = new ServiceCollection();
            _serviceProvider = _services
                                .AddSingleton(reporter)
                                .AddSingleton(defaultGameSettingsFile)
                                .AddScoped<IGameSettingsFactory, GameSettingsFactory>()
                                .BuildServiceProvider();
        }
        public async Task<int> Execute(string[] args) {
            var rootCommand = new RootCommand {
                new SimulateCommand(
                    GetFromServices<IReporter>(),
                    GetFromServices<IDefaultGameSettingsFile>()).CreateCommand(),
                new ConfigCommand(
                    GetFromServices<IReporter>(),
                    GetFromServices<IDefaultGameSettingsFile>()).CreateCommand()
            };

            // simulate handles Ctrl+C itself. Without this, System.CommandLine also handles it, and
            // ends the process if the reports take longer than its timeout.
            return await rootCommand.Parse(args).InvokeAsync(new InvocationConfiguration { ProcessTerminationTimeout = null });
        }
        private void RegisterServices() {
            _services = new ServiceCollection();
            _serviceProvider = _services
                                .AddSingleton<IReporter, Reporter>()
                                .AddSingleton<IDefaultGameSettingsFile,DefaultGameSettingsFile>()
                                .AddScoped<IGameSettingsFactory, GameSettingsFactory>()
                                .BuildServiceProvider();
        }
        private TType GetFromServices<TType>() {
            return _serviceProvider.GetRequiredService<TType>();
        }
    }
}
