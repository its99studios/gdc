using System.Globalization;
using System.Text;
using GDC.Mono.Bytecode;
using GDC.Mono.Language;
using GDC.Mono.Runtime;
using Godot;

public partial class BenchmarkRunner : Node
{
    private const int WarmupIterations = 10;
    private const int MeasuredIterations = 30;
    private static readonly (string Name, int Events)[] Workloads =
    [
        ("small", 10),
        ("medium", 1000),
        ("large", 10000)
    ];

    public override void _Ready()
    {
        RunBenchmarks();
        GetTree().Quit();
    }

    private void RunBenchmarks()
    {
        List<string> csv =
        [
            "runtime,workload,phase,iterations,mean_us,median_us,min_us,max_us,stddev_us,p95_us,p99_us,throughput_ops_sec,operations,checksum,managed_allocated_bytes_mean"
        ];
        List<string> rawCsv = ["runtime,workload,phase,iteration,elapsed_us,operations,checksum,managed_allocated_bytes"];

        foreach ((string name, int eventCount) in Workloads)
        {
            string source = BuildSource(eventCount);
            GDCCompiler compiler = new();
            GDCCompilationResult compilation = compiler.Compile(source);

            if (!compilation.is_valid || compilation.bytecode is null)
            {
                GD.PushError($"Benchmark fixture failed to compile: {name}");
                return;
            }

            byte[] bytecode = compilation.bytecode;
            GDCBytecodeReader reader = new();
            GDCBytecodeFile bytecodeFile;
            using (MemoryStream stream = new(bytecode, writable: false))
                bytecodeFile = reader.Read(stream);

            RecordPhase(csv, rawCsv, name, "compile", () =>
            {
                GDCCompilationResult result = compiler.Compile(source);
                return result.is_valid && result.bytecode is not null && result.bytecode.SequenceEqual(bytecode);
            }, 1, bytecode.Length);

            RecordPhase(csv, rawCsv, name, "bytecode_read", () =>
            {
                using MemoryStream stream = new(bytecode, writable: false);
                GDCBytecodeFile result = reader.Read(stream);
                return result.dialogues.Count == 1;
            }, 1, bytecode.Length);

            RecordPhase(csv, rawCsv, name, "runtime", () =>
            {
                GDCInterpreter interpreter = new();
                AddChild(interpreter);
                int observedEvents = 0;
                bool finished = false;
                interpreter.EventRequested += _ => observedEvents++;
                interpreter.DialogueFinished += _ => finished = true;
                interpreter.Start(bytecodeFile, "main");
                bool valid = finished && observedEvents == eventCount;
                interpreter.Free();
                return valid;
            }, eventCount, eventCount);
        }

        string outputPath = ProjectSettings.GlobalizePath("user://gdc_mono_benchmark.csv");
        using StreamWriter writer = new(outputPath, false, new UTF8Encoding(false));
        foreach (string line in csv)
            writer.WriteLine(line);
        GD.Print($"GDC.Mono benchmark results: {outputPath}");
        string rawOutputPath = ProjectSettings.GlobalizePath("user://gdc_mono_benchmark_raw.csv");
        using StreamWriter rawWriter = new(rawOutputPath, false, new UTF8Encoding(false));
        foreach (string line in rawCsv)
            rawWriter.WriteLine(line);
        GD.Print($"GDC.Mono raw benchmark results: {rawOutputPath}");
    }

    private static string BuildSource(int eventCount)
    {
        StringBuilder source = new();
        source.AppendLine("character Benchmark");
        source.AppendLine("dialogue main:");
        for (int index = 0; index < eventCount; index++)
            source.Append("\tevent event_").Append(index).AppendLine();
        source.AppendLine("\tend");
        return source.ToString();
    }

    private static void RecordPhase(
        List<string> csv,
        List<string> rawCsv,
        string workload,
        string phase,
        Func<bool> operation,
        int operations,
        int checksum)
    {
        for (int index = 0; index < WarmupIterations; index++)
        {
            if (!operation())
            {
                GD.PushError($"Benchmark warm-up correctness check failed: {workload} / {phase}");
                return;
            }
        }

        List<double> samples = new(MeasuredIterations);
        List<ulong> allocations = new(MeasuredIterations);
        for (int index = 0; index < MeasuredIterations; index++)
        {
            ulong allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            long start = Time.GetTicksUsec();
            bool valid = operation();
            double elapsed = Time.GetTicksUsec() - start;
            ulong allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

            if (!valid)
            {
                GD.PushError($"Benchmark correctness check failed: {workload} / {phase}");
                return;
            }

            samples.Add(elapsed);
            allocations.Add(allocated);
            rawCsv.Add(string.Join(",", ["GDC.Mono", workload, phase, (index + 1).ToString(CultureInfo.InvariantCulture), elapsed.ToString("F3", CultureInfo.InvariantCulture), operations.ToString(CultureInfo.InvariantCulture), checksum.ToString(CultureInfo.InvariantCulture), allocated.ToString(CultureInfo.InvariantCulture)]));
        }

        samples.Sort();
        double mean = samples.Average();
        double variance = samples.Sum(sample => Math.Pow(sample - mean, 2)) / samples.Count;
        double stddev = Math.Sqrt(variance);
        double median = (samples[14] + samples[15]) / 2;
        double p95 = samples[(int)Math.Ceiling((samples.Count - 1) * 0.95)];
        double p99 = samples[(int)Math.Ceiling((samples.Count - 1) * 0.99)];
        double throughput = mean > 0 ? 1_000_000d * operations / mean : 0;
        double allocationMean = allocations.Average();

        string[] fields =
        [
            "GDC.Mono",
            workload,
            phase,
            MeasuredIterations.ToString(CultureInfo.InvariantCulture),
            mean.ToString("F3", CultureInfo.InvariantCulture),
            median.ToString("F3", CultureInfo.InvariantCulture),
            samples[0].ToString("F3", CultureInfo.InvariantCulture),
            samples[^1].ToString("F3", CultureInfo.InvariantCulture),
            stddev.ToString("F3", CultureInfo.InvariantCulture),
            p95.ToString("F3", CultureInfo.InvariantCulture),
            p99.ToString("F3", CultureInfo.InvariantCulture),
            throughput.ToString("F3", CultureInfo.InvariantCulture),
            operations.ToString(CultureInfo.InvariantCulture),
            checksum.ToString(CultureInfo.InvariantCulture),
            allocationMean.ToString("F0", CultureInfo.InvariantCulture)
        ];
        csv.Add(string.Join(",", fields));
        GD.Print($"{workload} / {phase}: median {median:F3} us, p95 {p95:F3} us");
    }
}
