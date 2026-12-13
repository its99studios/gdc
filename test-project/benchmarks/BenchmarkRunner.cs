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
    private static readonly (string Name, string Kind, int Count)[] Workloads =
    [
        ("events_small", "events", 10),
        ("events_medium", "events", 1000),
        ("events_large", "events", 10000),
        ("choices_small", "choices", 10),
        ("choices_medium", "choices", 100),
        ("choices_large", "choices", 1000),
        ("switches_small", "switches", 10),
        ("switches_medium", "switches", 100),
        ("switches_large", "switches", 1000)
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
        bool failed = false;

        foreach ((string name, string kind, int count) in Workloads)
        {
            string source = BuildSource(kind, count);
            GDCCompiler compiler = new();
            GDCCompilationResult compilation = compiler.Compile(source);

            if (!compilation.is_valid || compilation.bytecode is null)
            {
                GD.PushError($"Benchmark fixture failed to compile: {name}");
                foreach (GDCCompilationDiagnostic diagnostic in compilation.diagnostics)
                    GD.PushError($"  [{diagnostic.stage}/{diagnostic.code}] line {diagnostic.location.line}, column {diagnostic.location.column}: {diagnostic.message}");
                GD.Print($"Failed fixture source:\n{source}");
                failed = true;
                break;
            }

            byte[] bytecode = compilation.bytecode;
            GDCBytecodeReader reader = new();
            GDCBytecodeFile bytecodeFile;
            using (MemoryStream stream = new(bytecode, writable: false))
                bytecodeFile = reader.Read(stream);

            int expectedDialogues = kind == "switches" ? count + 1 : 1;
            int expectedEvents = kind == "switches" ? count + 1 : kind == "choices" ? 1 : count;
            int operations = count;

            if (!RecordPhase(csv, rawCsv, name, "compile", () =>
            {
                GDCCompilationResult result = compiler.Compile(source);
                return result.is_valid && result.bytecode is not null && result.bytecode.SequenceEqual(bytecode);
            }, 1, bytecode.Length))
            {
                failed = true;
                break;
            }

            if (!RecordPhase(csv, rawCsv, name, "bytecode_read", () =>
            {
                using MemoryStream stream = new(bytecode, writable: false);
                GDCBytecodeFile result = reader.Read(stream);
                return result.dialogues.Count == expectedDialogues;
            }, expectedDialogues, bytecode.Length))
            {
                failed = true;
                break;
            }

            if (!RecordPhase(csv, rawCsv, name, "runtime", () =>
            {
                GDCInterpreter interpreter = new();
                AddChild(interpreter);
                int observedEvents = 0;
                int observedChoices = 0;
                bool finished = false;
                interpreter.EventRequested += _ => observedEvents++;
                interpreter.ChoiceRequested += _ =>
                {
                    observedChoices++;
                    interpreter.SelectChoice(0);
                };
                interpreter.DialogueFinished += _ => finished = true;
                interpreter.Start(bytecodeFile, "main");
                bool valid = finished && observedEvents == expectedEvents;
                if (kind == "choices")
                    valid &= observedChoices == 1;
                interpreter.Free();
                return valid;
            }, operations, expectedEvents))
            {
                failed = true;
                break;
            }
        }

        string outputPath = ProjectSettings.GlobalizePath("user://gdc_mono_benchmark.csv");
        using (StreamWriter writer = new(outputPath, false, new UTF8Encoding(false)))
            foreach (string line in csv)
                writer.WriteLine(line);
        GD.Print($"GDC.Mono benchmark results: {outputPath}");
        string rawOutputPath = ProjectSettings.GlobalizePath("user://gdc_mono_benchmark_raw.csv");
        using (StreamWriter rawWriter = new(rawOutputPath, false, new UTF8Encoding(false)))
            foreach (string line in rawCsv)
                rawWriter.WriteLine(line);
        GD.Print($"GDC.Mono raw benchmark results: {rawOutputPath}");
        if (failed)
            GetTree().Quit(1);
    }

    private static string BuildSource(string kind, int count)
    {
        StringBuilder source = new();
        source.AppendLine("character Benchmark");

        if (kind == "choices")
        {
            source.AppendLine("dialogue main:");
            source.AppendLine("\tchoice:");
            for (int index = 0; index < count; index++)
            {
                source.Append("\t\t\"Continue ").Append(index).AppendLine("\":");
                source.Append("\t\t\tevent selected_").Append(index).AppendLine();
            }
            source.AppendLine("\tend");
            return source.ToString();
        }

        if (kind == "switches")
        {
            for (int index = 0; index <= count; index++)
            {
                string identifier = index == 0 ? "main" : $"switch_{index}";
                source.Append("dialogue ").Append(identifier).AppendLine(":");
                source.Append("\tevent event_").Append(index).AppendLine();
                if (index < count)
                    source.Append("\tswitch switch_").Append(index + 1).AppendLine();
                else
                    source.AppendLine("\tend");
            }
            return source.ToString();
        }

        source.AppendLine("dialogue main:");
        for (int index = 0; index < count; index++)
            source.Append("\tevent event_").Append(index).AppendLine();
        source.AppendLine("\tend");
        return source.ToString();
    }

    private static bool RecordPhase(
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
                return false;
            }
        }

        List<double> samples = new(MeasuredIterations);
        List<long> allocations = new(MeasuredIterations);
        for (int index = 0; index < MeasuredIterations; index++)
        {
            long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            ulong start = Time.GetTicksUsec();
            bool valid = operation();
            double elapsed = Time.GetTicksUsec() - start;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

            if (!valid)
            {
                GD.PushError($"Benchmark correctness check failed: {workload} / {phase}");
                return false;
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
        return true;
    }
}
