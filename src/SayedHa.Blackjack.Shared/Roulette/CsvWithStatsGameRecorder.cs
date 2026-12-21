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
namespace SayedHa.Blackjack.Shared.Roulette {

    // some stats that we want to gather
    //  spins since last red/black/green
    //
    // The per-group values are kept in arrays indexed by (int)GameCellGroup, and the groups
    // of a cell come from GameCell.GroupMask, so recording a spin doesn't allocate or hash.
    public sealed class CsvWithStatsGameRecorder : CsvGameRecorder,IGameRollupRecorder,IConsoleSummaryGameRecorder {
        private static readonly GameCellGroup[] AllGroups = EnumHelper.GetHelper().GetAllGameCellGroup();
        private static readonly int NumGroups = AllGroups.Max(g => (int)g) + 1;

        public CsvWithStatsGameRecorder(string outputPath) : base(outputPath) {
            groupSpinsSince = new int[NumGroups];
            groupConsecutive = new int[NumGroups];
            groupSpinsSinceSum = new long[NumGroups];
            groupConsecutiveSum = new long[NumGroups];
            maxSpinsSince = new int[NumGroups];
            maxConsecutive = new int[NumGroups];
            groupSpinsSinceSumOfSquares = new long[NumGroups];

            groupOuputOrder = new List<GameCellGroup> {
                GameCellGroup.Black,
                GameCellGroup.Red,
                GameCellGroup.Green,
                GameCellGroup.First12,
                GameCellGroup.Second12,
                GameCellGroup.Third12,
                GameCellGroup.FirstColumn,
                GameCellGroup.SecondColumn,
                GameCellGroup.ThirdColumn,
                GameCellGroup.First18,
                GameCellGroup.Second18
            };
        }
        public CsvWithStatsGameRecorder(string outputPath, string? filenamePrefix) : this(outputPath) {
            FilenamePrefix = filenamePrefix;
        }

        public int SpinsSinceLastBlack { get; private set; }
        public int SpinsSinceLastRed { get; private set; }
        public int SpinsSinceLastGreen { get; private set; }

        public int ConsecutiveBlack { get; private set; }
        public int ConsecutiveRed { get; private set; }
        public int ConsecutiveGreen { get; private set; }

        private readonly int[] groupSpinsSince;
        private readonly int[] groupConsecutive;
        private readonly long[] groupSpinsSinceSum;
        private readonly long[] groupConsecutiveSum;
        private readonly int[] maxSpinsSince;
        private readonly int[] maxConsecutive;
        private readonly long[] groupSpinsSinceSumOfSquares;

        private bool _enableWriteCsvFile = true;
        public bool EnableWriteCsvFile {
            get {
                return EnableFileOutput && _enableWriteCsvFile;
            }
            set {
                _enableWriteCsvFile = value;
            }
        }

        protected override bool ShouldWriteCsv => EnableWriteCsvFile;

        private readonly List<GameCellGroup> groupOuputOrder;
        public override string GetCsvFilePath() => GetOutputFilePath("stats.csv");
        public string GetCsvSummaryFilepath() => GetOutputFilePath("summary.txt");
        protected override void WriteHeader() {
            // this file has always used '\n' line endings
            StreamWriter!.NewLine = "\n";
            StreamWriter.Write("text,color,sinceLastRed,sinceLastBlack,sinceLastGreen,consecRed,consecBlack,consecGreen,groups,");
            for (int i = 0; i < groupOuputOrder.Count; i++) {
                var group = groupOuputOrder[i];
                StreamWriter.Write($"sinceLast{group},consec{group}");
                if (i < groupOuputOrder.Count - 1) {
                    StreamWriter.Write(",");
                }
            }
            StreamWriter.WriteLine();
        }
        protected override void WriteLineFor(GameCell cell) {
            var line = Line
                .Append(cell.Text).Append(',')
                .Append(ColorText(cell.Color)).Append(',')
                .Append(SpinsSinceLastRed).Append(',')
                .Append(SpinsSinceLastBlack).Append(',')
                .Append(SpinsSinceLastGreen).Append(',')
                .Append(ConsecutiveRed).Append(',')
                .Append(ConsecutiveBlack).Append(',')
                .Append(ConsecutiveGreen).Append(',')
                .Append(cell.GroupsText).Append(',');
            for (int i = 0; i < groupOuputOrder.Count; i++) {
                int g = (int)groupOuputOrder[i];
                line.Append(groupSpinsSince[g]).Append(',').Append(groupConsecutive[g]);
                if (i < groupOuputOrder.Count - 1) {
                    line.Append(',');
                }
            }
            line.WriteLineTo(StreamWriter!);
        }
        private long _numberOfSpins = 0;
        public override void RecordSpin(GameCell cell) {
            _numberOfSpins++;
            switch (cell.Color) {
                case GameCellColor.Black:
                    SpinsSinceLastBlack = 0;
                    SpinsSinceLastGreen++;
                    SpinsSinceLastRed++;
                    ConsecutiveBlack++;
                    ConsecutiveRed = 0;
                    ConsecutiveGreen = 0;
                    break;
                case GameCellColor.Red:
                    SpinsSinceLastRed = 0;
                    SpinsSinceLastBlack++;
                    SpinsSinceLastGreen++;
                    ConsecutiveRed++;
                    ConsecutiveBlack = 0;
                    ConsecutiveGreen = 0;
                    break;
                case GameCellColor.Green:
                    SpinsSinceLastGreen = 0;
                    SpinsSinceLastRed++;
                    SpinsSinceLastBlack++;
                    ConsecutiveGreen++;
                    ConsecutiveBlack = 0;
                    ConsecutiveRed = 0;
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(cell.Color));
            }

            // group analysis here
            int mask = cell.GroupMask;
            for (int g = 0; g < NumGroups; g++) {
                if ((mask & (1 << g)) != 0) {
                    groupSpinsSince[g] = 0;
                    groupConsecutive[g]++;
                }
                else {
                    groupSpinsSince[g]++;
                    groupConsecutive[g] = 0;
                }

                int since = groupSpinsSince[g];
                groupSpinsSinceSum[g] += since;
                groupConsecutiveSum[g] += groupConsecutive[g];
                groupSpinsSinceSumOfSquares[g] += (long)since * since;

                if (since > maxSpinsSince[g]) {
                    maxSpinsSince[g] = since;
                }
                if (groupConsecutive[g] > maxConsecutive[g]) {
                    maxConsecutive[g] = groupConsecutive[g];
                }
            }

            WriteCsvLine(cell);
        }
        public override void Reset() {
            base.Reset();
            _numberOfSpins = 0;
            SpinsSinceLastBlack = SpinsSinceLastRed = SpinsSinceLastGreen = 0;
            ConsecutiveBlack = ConsecutiveRed = ConsecutiveGreen = 0;
            Array.Clear(groupSpinsSince);
            Array.Clear(groupConsecutive);
            Array.Clear(groupSpinsSinceSum);
            Array.Clear(groupConsecutiveSum);
            Array.Clear(maxSpinsSince);
            Array.Clear(maxConsecutive);
            Array.Clear(groupSpinsSinceSumOfSquares);
        }

        public long NumberOfSpins => _numberOfSpins;
        /// <summary>The average, over all spins, of the number of spins since the group was last hit.</summary>
        public double GetAverageSpinsSince(GameCellGroup group) =>
            _numberOfSpins == 0 ? 0 : (double)groupSpinsSinceSum[(int)group] / _numberOfSpins;
        /// <summary>The standard deviation of the number of spins since the group was last hit.</summary>
        public double GetStandardDeviationSpinsSince(GameCellGroup group) {
            if (_numberOfSpins == 0) { return 0; }
            double mean = GetAverageSpinsSince(group);
            double variance = (double)groupSpinsSinceSumOfSquares[(int)group] / _numberOfSpins - mean * mean;
            return Math.Sqrt(Math.Max(0, variance));
        }
        /// <summary>The average length of the current run of consecutive hits, over all spins.</summary>
        public double GetAverageConsecutive(GameCellGroup group) =>
            _numberOfSpins == 0 ? 0 : (double)groupConsecutiveSum[(int)group] / _numberOfSpins;
        public int GetMaxSpinsSince(GameCellGroup group) => maxSpinsSince[(int)group];
        public int GetMaxConsecutive(GameCellGroup group) => maxConsecutive[(int)group];

        public async Task WriteTextSummaryToAsync(StreamWriter writer) {
            await writer.WriteLineAsync($"Number of spins: {_numberOfSpins:N0}\n");
            await writer.WriteLineAsync($"* Legend ********************************************************************************************");
            await writer.WriteLineAsync($"*  last since = The number of spins since this group was last hit.                                  *");
            await writer.WriteLineAsync($"*  max consecutive = The maximum number of spins which this group hit consecutively (in a row).     *");
            await writer.WriteLineAsync($"*****************************************************************************************************\n");
            foreach (var nextThree in groupOuputOrder.Chunk(3)) {
                foreach (var group in nextThree) {
                    await writer.WriteAsync($"------ {group} ------".PadRight(30));
                }
                await writer.WriteLineAsync("");
                foreach (var group in nextThree) {
                    await writer.WriteAsync($"last since - avg: {GetAverageSpinsSince(group):F}".PadRight(30));
                }
                await writer.WriteLineAsync("");
                foreach (var group in nextThree) {
                    await writer.WriteAsync($"last since - max: {GetMaxSpinsSince(group)}".PadRight(30));
                }

                await writer.WriteLineAsync("");
                foreach (var group in nextThree) {
                    await writer.WriteAsync($"max consecutive:  {GetMaxConsecutive(group)}".PadRight(30));
                }

                await writer.WriteLineAsync("");
                foreach (var group in nextThree) {
                    await writer.WriteAsync($"stddev:  {GetStandardDeviationSpinsSince(group):F2}".PadRight(30));
                }

                await writer.WriteLineAsync("");
                await writer.WriteLineAsync("");
            }
            await writer.FlushAsync();
        }
        public async Task CreateSummaryFileAsync() {
            if(!EnableFileOutput) { return; }

            using var writer = new StreamWriter(GetCsvSummaryFilepath(), false);

            await WriteTextSummaryToAsync(writer);
        }
        public override async Task GameCompleted() {
            // flush the per-spin csv, then write the summary
            await base.GameCompleted();
            await CreateSummaryFileAsync();
        }

        public async Task WriteGameSummaryHeaderToAsync(StreamWriter writer) {
            await writer.WriteLineAsync("group,avgLastSince,maxSpinsSince,maxConsecutive");
        }

        public async Task WriteGameSummaryToAsync(StreamWriter writer) {
            foreach (var group in groupOuputOrder) {
                await writer.WriteAsync($"{group},");
                await writer.WriteAsync($"{GetAverageSpinsSince(group)},");
                await writer.WriteAsync($"{GetMaxSpinsSince(group)},");
                await writer.WriteAsync($"{GetMaxConsecutive(group)}");
                await writer.WriteLineAsync(string.Empty);
            }
        }

        string IGameRollupRecorder.GetMethodDisplayName() => "Group stats";

        string IGameRollupRecorder.GetMethodCompactName() => "groupstats";
    }
}
