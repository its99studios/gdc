extends SceneTree

const WARMUP_ITERATIONS := 10
const MEASURED_ITERATIONS := 30
const WORKLOADS := [
	{"name": "events_small", "kind": "events", "count": 10},
	{"name": "events_medium", "kind": "events", "count": 1000},
	{"name": "events_large", "kind": "events", "count": 10000},
	{"name": "choices_small", "kind": "choices", "count": 10},
	{"name": "choices_medium", "kind": "choices", "count": 100},
	{"name": "choices_large", "kind": "choices", "count": 1000},
	{"name": "switches_small", "kind": "switches", "count": 10},
	{"name": "switches_medium", "kind": "switches", "count": 100},
	{"name": "switches_large", "kind": "switches", "count": 1000}
]
const CSV_HEADER := "runtime,workload,phase,iterations,mean_us,median_us,min_us,max_us,stddev_us,p95_us,p99_us,throughput_ops_sec,operations,checksum,managed_allocated_bytes_mean"

var _csv := PackedStringArray([CSV_HEADER])
var _raw_csv := PackedStringArray(["runtime,workload,phase,iteration,elapsed_us,operations,checksum"])
var _failed := false


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	for workload in WORKLOADS:
		var source := _build_source(workload.kind, workload.count)
		var compiler := GDCCompiler.new()
		var compilation = compiler.compile(source)
		if not compilation.is_valid():
			push_error("Benchmark fixture failed to compile: %s" % workload.name)
			for diagnostic in compilation.diagnostics:
				push_error(
					"  [%s/%s] line %d, column %d: %s"
					% [
						GDCCompilationStage.Stage.keys()[diagnostic.stage],
						diagnostic.code,
						diagnostic.location.line,
						diagnostic.location.column,
						diagnostic.message
					]
				)
			print("Failed fixture source:\n%s" % source)
			quit(1)
			return

		var bytecode: PackedByteArray = compilation.bytecode
		var reader := GDCBytecodeReader.new()
		var read_result = reader.read(bytecode)
		if not read_result.is_valid():
			push_error("Benchmark fixture failed to load: %s" % read_result.error)
			quit(1)
			return

		var workload_count: int = int(workload.count)
		var workload_kind: String = str(workload.kind)
		var expected_dialogues: int = workload_count + 1 if workload_kind == "switches" else 1
		var expected_events: int = (
			1 if workload_kind == "choices"
			else workload_count + 1 if workload_kind == "switches"
			else workload_count
		)
		var operations: int = workload_count
		_record_phase(workload.name, "compile", func():
			var result = compiler.compile(source)
			return result.is_valid() and result.bytecode == bytecode
		, 1, bytecode.size())

		_record_phase(workload.name, "bytecode_read", func():
			var result = reader.read(bytecode)
			return result.is_valid() and result.file.dialogues.size() == expected_dialogues
		, expected_dialogues, bytecode.size())

		_record_phase(workload.name, "runtime", func():
			var interpreter := GDCInterpreter.new()
			root.add_child(interpreter)
			var event_count := [0]
			var choice_count := [0]
			var finished := [false]
			interpreter.event_requested.connect(func(_identifier: String): event_count[0] += 1)
			interpreter.choice_requested.connect(func(_options: Array):
				choice_count[0] += 1
				interpreter.select_choice(0)
			)
			interpreter.dialogue_finished.connect(func(_identifier: String): finished[0] = true)
			interpreter.start(read_result.file, "main")
			var valid: bool = bool(finished[0]) and int(event_count[0]) == expected_events
			if workload.kind == "choices":
				valid = valid and choice_count[0] == 1
			interpreter.free()
			return valid
		, operations, expected_events)

	var output_path := "user://gdc_native_benchmark.csv"
	var file := FileAccess.open(output_path, FileAccess.WRITE)
	if file == null:
		push_error("Could not open benchmark CSV output: %s" % output_path)
		quit(1)
		return
	file.store_string("\n".join(_csv) + "\n")
	file.close()
	var raw_output_path := "user://gdc_native_benchmark_raw.csv"
	var raw_file := FileAccess.open(raw_output_path, FileAccess.WRITE)
	if raw_file == null:
		push_error("Could not open raw benchmark CSV output: %s" % raw_output_path)
		quit(1)
		return
	raw_file.store_string("\n".join(_raw_csv) + "\n")
	raw_file.close()
	print("GDC.Native raw benchmark results: %s" % ProjectSettings.globalize_path(raw_output_path))
	print("GDC.Native benchmark results: %s" % ProjectSettings.globalize_path(output_path))
	quit(1 if _failed else 0)


func _build_source(kind: String, count: int) -> String:
	match kind:
		"choices":
			var choice_lines := PackedStringArray(["character Benchmark", "dialogue main:"])
			choice_lines.append("\tchoice:")
			for index in range(count):
				choice_lines.append("\t\t\"Continue %d\":" % index)
				choice_lines.append("\t\t\tevent selected_%d" % index)
			choice_lines.append("\tend")
			return "\n".join(choice_lines) + "\n"
		"switches":
			var switch_lines := PackedStringArray(["character Benchmark"])
			for index in range(count + 1):
				var identifier := "main" if index == 0 else "switch_%d" % index
				switch_lines.append("dialogue %s:" % identifier)
				switch_lines.append("\tevent event_%d" % index)
				if index < count:
					switch_lines.append("\tswitch switch_%d" % (index + 1))
				else:
					switch_lines.append("\tend")
			return "\n".join(switch_lines) + "\n"
		_:
			var event_lines := PackedStringArray(["character Benchmark", "dialogue main:"])
			for index in range(count):
				event_lines.append("\tevent event_%d" % index)
			event_lines.append("\tend")
			return "\n".join(event_lines) + "\n"


func _record_phase(
	workload: String,
	phase: String,
	operation: Callable,
	operations: int,
	checksum: int
) -> void:
	var samples := PackedFloat64Array()
	for index in range(WARMUP_ITERATIONS):
		if not operation.call():
			push_error("Benchmark warm-up correctness check failed: %s / %s" % [workload, phase])
			_failed = true
			return

	for index in range(MEASURED_ITERATIONS):
		var start := Time.get_ticks_usec()
		var valid: bool = operation.call()
		var elapsed := float(Time.get_ticks_usec() - start)
		if not valid:
			push_error("Benchmark correctness check failed: %s / %s" % [workload, phase])
			_failed = true
			return
		samples.append(elapsed)
		_raw_csv.append("GDC.Native,%s,%s,%d,%.3f,%d,%d" % [workload, phase, index + 1, elapsed, operations, checksum])

	samples.sort()
	var total := 0.0
	for sample in samples:
		total += sample
	var mean := total / samples.size()
	var squared_differences := 0.0
	for sample in samples:
		squared_differences += pow(sample - mean, 2.0)
	var stddev := sqrt(squared_differences / samples.size())
	var median := (samples[14] + samples[15]) / 2.0
	var p95 := samples[ceili((samples.size() - 1) * 0.95)]
	var p99 := samples[ceili((samples.size() - 1) * 0.99)]
	var throughput := 1000000.0 * operations / mean if mean > 0.0 else 0.0
	_csv.append("GDC.Native,%s,%s,%d,%.3f,%.3f,%.3f,%.3f,%.3f,%.3f,%.3f,%.3f,%d,%d,%s" % [
		workload, phase, MEASURED_ITERATIONS, mean, median, samples[0],
		samples[samples.size() - 1], stddev, p95, p99, throughput, operations, checksum, ""
	])
	print("%s / %s: median %.3f us, p95 %.3f us" % [workload, phase, median, p95])
