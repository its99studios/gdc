extends SceneTree


const LexerScript = preload("res://addons/gdc/Language/GDCLexer.gd")
const ParserScript = preload("res://addons/gdc/Language/GDCParser.gd")
const ProjectCompilerScript = preload("res://addons/gdc/Project/GDCProjectCompiler.gd")
const InterpreterScript = preload("res://addons/gdc/Runtime/GDCInterpreter.gd")
const EditorPluginScript = preload("res://addons/gdc/gdc_editor_plugin.gd")

var _failures: int = 0


func _initialize() -> void:
	_test_keywords()
	_test_identifiers_and_positions()
	_test_numbers()
	_test_strings()
	_test_comments_and_line_endings()
	_test_lexer_diagnostics()
	_test_parser_diagnostics()
	_test_parser_diagnostic_parity()
	_test_semantic_analysis()
	_test_bytecode_lowering()
	_test_bytecode_lowering_frame_autoadvance_and_choices()
	_test_bytecode_lowering_float32_overflow()
	_test_bytecode_lowering_end_inside_choice()
	_test_bytecode_leb128()
	_test_bytecode_string_table()
	_test_bytecode_file_and_compatibility()
	_test_bytecode_header_and_metadata()
	_test_bytecode_dialogue_directory()
	_test_bytecode_instruction_round_trip()
	_test_bytecode_instruction_reader_rejects_invalid_data()
	_test_bytecode_file_round_trip()
	_test_bytecode_cross_runtime_portability()
	_test_bytecode_file_rejects_invalid_data()
	_test_compiler_pipeline()
	_test_compiler_diagnostics()
	_test_project_dialogue_resolution()
	_test_project_validation()
	_test_project_compiler_source_discovery_and_exclusions()
	_test_project_compiler_invalid_sources_and_project_validation()
	_test_project_compiler_cross_file_inheritance()
	_test_interpreter_basic_execution()
	_test_interpreter_wait_modes_and_auto_advance()
	_test_interpreter_choices_switch_and_end()
	_test_interpreter_input_pause_and_stop()
	_test_interpreter_invalid_pause_duration()
	_test_runtime_loader_path_and_uid()
	_test_runtime_loader_cache_and_static_api()
	_test_project_compile_load_and_interpret_end_to_end()
	_test_interpreter_runtime_parity_edges()
	_test_editor_plugin_script_is_available()
	_test_semver_and_package_versions()
	_test_parent_and_speaker_tokens()
	_test_frame_suffix_tokens()
	_test_indentation()
	_test_parser_v2_features()
	_test_basic_dialogue_and_attached_autoadvance()
	_test_autoadvance_units()
	_test_speaker_prefixed_say()
	_test_nested_choices_and_multiple_parents()
	_test_empty_dialogue_speaker_override()
	_test_missing_instruction_operands()
	_test_end_inside_choice_option()
	_test_parser_errors_and_recovery()
	_test_malformed_choice_option_recovery()

	if _failures > 0:
		push_error("GDC.Native tests failed: %d failure(s)." % _failures)
		quit(1)
		return

	print("GDC.Native language front-end tests passed.")
	quit(0)


func _test_keywords() -> void:
	var source := "character dialogue say speaker autoadvance wait choice event end switch extends as"
	var tokens := LexerScript.new().tokenize(source)
	var keywords := tokens.filter(func(token): return token.type == GDCToken.Type.KEYWORD)
	var expected := ["character", "dialogue", "say", "speaker", "autoadvance", "wait", "choice", "event", "end", "switch", "extends", "as"]
	_check(keywords.size() == expected.size(), "Expected every reserved keyword to be recognized.")
	_check(keywords.map(func(token): return token.value) == expected, "Expected reserved keywords in source order.")


func _test_identifiers_and_positions() -> void:
	var tokens := LexerScript.new().tokenize("character Player_2\ndialogue _intro3:")
	var identifiers := tokens.filter(func(token): return token.type == GDCToken.Type.IDENTIFIER)
	_check(identifiers.size() == 2, "Expected two identifiers.")
	if identifiers.size() == 2:
		_check(identifiers[0].value == "Player_2", "Expected identifiers to allow underscores and digits.")
		_check(identifiers[0].line == 1 and identifiers[0].column == 11, "Expected the first identifier's source location.")
		_check(identifiers[1].value == "_intro3", "Expected identifiers to allow a leading underscore.")
		_check(identifiers[1].line == 2 and identifiers[1].column == 10, "Expected the second identifier's source location.")


func _test_numbers() -> void:
	var tokens := LexerScript.new().tokenize("wait 12\nwait 2.75")
	var numbers := tokens.filter(func(token): return token.type == GDCToken.Type.NUMBER)
	_check(numbers.size() == 2, "Expected integer and decimal number tokens.")
	if numbers.size() == 2:
		_check(numbers[0].value == 12, "Expected integer values to be parsed numerically.")
		_check(numbers[1].value == 2.75, "Expected decimal values to be parsed numerically.")


func _test_strings() -> void:
	var tokens := LexerScript.new().tokenize("say \"double\"\nsay 'single'\nsay \"line\\n tab\\t slash\\\\ quote\\\" apostrophe\\'\"")
	var strings := tokens.filter(func(token): return token.type == GDCToken.Type.STRING)
	_check(strings.size() == 3, "Expected double-quoted, single-quoted, and escaped strings.")
	if strings.size() == 3:
		_check(strings[0].value == "double", "Expected double-quoted string contents.")
		_check(strings[1].value == "single", "Expected single-quoted string contents.")
		_check(strings[2].value == "line\n tab\t slash\\ quote\" apostrophe'", "Expected supported escape sequences to be decoded.")


func _test_comments_and_line_endings() -> void:
	var tokens := LexerScript.new().tokenize("character Player # trailing comment\r\n# full-line comment\r\ndialogue intro:")
	var identifiers := tokens.filter(func(token): return token.type == GDCToken.Type.IDENTIFIER)
	_check(identifiers.size() == 2, "Expected comments to be ignored.")
	_check(tokens.filter(func(token): return token.type == GDCToken.Type.NEWLINE).size() == 3, "Expected CRLF and comment lines to preserve line boundaries.")


func _test_lexer_diagnostics() -> void:
	var lexer = LexerScript.new()
	lexer.tokenize("  say \"Hello\"")
	_check(lexer.diagnostics.size() == 1, "Expected spaces used for indentation to produce one diagnostic.")
	if lexer.diagnostics.size() == 1:
		_check(lexer.diagnostics[0].code == "LEX001", "Expected the spaces-indentation diagnostic code.")
		_check(lexer.diagnostics[0].line == 1 and lexer.diagnostics[0].column == 1, "Expected the spaces-indentation source location.")

	lexer.tokenize("dialogue intro:\n\t\tsay \"A\"\n\tsay \"B\"")
	_check(lexer.diagnostics.any(func(diagnostic): return diagnostic.code == "LEX002"), "Expected inconsistent indentation to produce LEX002.")

	lexer.tokenize("say @")
	_check(lexer.diagnostics.any(func(diagnostic): return diagnostic.code == "LEX003"), "Expected unexpected characters to produce LEX003.")

	lexer.tokenize("say \"bad\\q\"")
	_check(lexer.diagnostics.any(func(diagnostic): return diagnostic.code == "LEX004"), "Expected unknown string escapes to produce LEX004.")

	lexer.tokenize("say \"unfinished")
	_check(lexer.diagnostics.any(func(diagnostic): return diagnostic.code == "LEX005"), "Expected unterminated strings to produce LEX005.")
	_check(not lexer.tokens.any(func(token): return token.type == GDCToken.Type.STRING), "Expected unterminated strings not to emit a string token.")

	var invalid_source := _parse("character Player\ndialogue greeting:\n\tsay @\n\tend\n")
	_check(not invalid_source.is_valid(), "Expected lexer diagnostics to invalidate the parse result.")
	_check(invalid_source.lexer_diagnostics.any(func(diagnostic): return diagnostic.code == "LEX003"), "Expected parse results to preserve lexer diagnostics.")


func _test_parser_diagnostics() -> void:
	var result := _parse("""character Player
dialogue greeting:
	end
dialogue greeting:
	end
""")
	_check(not result.is_valid(), "Expected a duplicate dialogue to invalidate the parse result.")
	_check(result.parser_diagnostics.size() == 1, "Expected one structured parser diagnostic.")
	if result.parser_diagnostics.size() == 1:
		var diagnostic: GDCParserDiagnostic = result.parser_diagnostics[0]
		_check(diagnostic.code == "PAR003", "Expected the duplicate dialogue diagnostic code PAR003.")
		_check(diagnostic.message == "Dialogue 'greeting' is declared more than once.", "Expected the Mono-compatible duplicate dialogue message.")
		_check(diagnostic.line == 4 and diagnostic.column == 10, "Expected the duplicate dialogue declaration's exact source location.")
	_check(result.errors.size() == result.parser_diagnostics.size(), "Expected legacy error strings to remain available alongside structured diagnostics.")




func _test_parser_diagnostic_parity() -> void:
	var cases := [
		{
			"source": "character Player\ndialogue greeting:\n\twait 2.5f\n\tend\n",
			"code": "PAR007",
			"message": "Frame waits must be whole numbers within the uint range.",
			"line": 3,
			"column": 2
		},
		{
			"source": "character Player\ndialogue greeting:\n\tautoadvance 2frames\n\tend\n",
			"code": "PAR018",
			"message": "Supported autoadvance suffixes are 'f' for process frames and 'pf' for physics frames.",
			"line": 3,
			"column": 15
		},
		{
			"source": "character Player\ndialogue greeting:\n\tsay \"Hello\"\n",
			"code": "PAR004",
			"message": "Dialogue 'greeting' is missing its 'end' instruction.",
			"line": 2,
			"column": 1
		},
		{
			"source": "character Player\ndialogue greeting:\n\twait 1\n\tautoadvance 1\n\tend\n",
			"code": "PAR005",
			"message": "'autoadvance' must follow a 'say' instruction and may only be specified once.",
			"line": 4,
			"column": 2
		},
		{
			"source": "extends First, First\ncharacter Player\ndialogue greeting:\n\tend\n",
			"code": "PAR016",
			"message": "Parent character 'First' is listed more than once.",
			"line": 1,
			"column": 16
		},
		{
			"source": "character Player\ndialogue greeting:\n\tsay \"Hello\" extra\n\tend\n",
			"code": "PAR015",
			"message": "Unexpected content after the instruction.",
			"line": 3,
			"column": 14
		},
		{
			"source": "character Player\ndialogue greeting:\n\tchoice:\n\t\t\"Yes\":\n\t\t\tend\n\t\t\"Yes\":\n\t\t\tend\n\tend\n",
			"code": "PAR011",
			"message": "Choice option 'Yes' is duplicated.",
			"line": 6,
			"column": 3
		}
	]
	for item in cases:
		var result := _parse(item.source)
		var matches = result.parser_diagnostics.filter(func(diagnostic): return diagnostic.code == item.code)
		_check(matches.size() == 1, "Expected exactly one %s diagnostic." % item.code)
		if matches.size() == 1:
			var diagnostic: GDCParserDiagnostic = matches[0]
			_check(diagnostic.message == item.message, "Expected Mono-compatible message for %s." % item.code)
			_check(diagnostic.line == item.line and diagnostic.column == item.column, "Expected Mono-compatible source location for %s." % item.code)



func _test_semantic_analysis() -> void:
	var file_location := GDCSourceLocation.new(1, 1)
	var first_dialogue := GDCDialogue.new("greeting", [], "", GDCSourceLocation.new(2, 1))
	var duplicate_dialogue := GDCDialogue.new("greeting", [], "", GDCSourceLocation.new(5, 1))
	var file := GDCFile.new(
		"Player",
		[first_dialogue, duplicate_dialogue],
		["Base", "Base", "Player"],
		file_location
	)
	var result := GDCSemanticAnalyzer.new().analyze(file)
	_check(not result.is_valid(), "Expected duplicate dialogues and invalid inheritance to fail semantic analysis.")
	_check(result.diagnostics.size() == 3, "Expected duplicate dialogue, duplicate parent, and self-inheritance diagnostics.")
	var codes := result.diagnostics.map(func(diagnostic): return diagnostic.code)
	_check(codes == ["SEM001", "SEM002", "SEM003"], "Expected Mono-compatible semantic diagnostic codes and ordering.")
	if result.diagnostics.size() == 3:
		_check(result.diagnostics[0].message == "Dialogue 'greeting' is declared more than once.", "Expected duplicate dialogue semantic message.")
		_check(result.diagnostics[0].location.line == 5 and result.diagnostics[0].location.column == 1, "Expected duplicate dialogue source location.")
		_check(result.diagnostics[1].message == "Character 'Player' extends 'Base' more than once.", "Expected duplicate parent semantic message.")
		_check(result.diagnostics[2].message == "Character 'Player' cannot extend itself.", "Expected self-inheritance semantic message.")
		_check(result.diagnostics[1].location.line == 1 and result.diagnostics[2].location.line == 1, "Expected inheritance diagnostics to point to the file declaration.")

	var valid_file := GDCFile.new("Player", [GDCDialogue.new("greeting")], ["Base"])
	var valid_result := GDCSemanticAnalyzer.new().analyze(valid_file)
	_check(valid_result.is_valid(), "Expected a valid file to pass semantic analysis.")



func _test_bytecode_lowering() -> void:
	var source := """character Player
dialogue start as Narrator:
	speaker Guide say "Hello"
	autoadvance 1.5
	speaker Player
	wait 2.5
	wait 12f
	wait 3pf
	event door_opened
	switch next
	end
dialogue next:
	end
"""
	var parsed := _parse(source)
	_check(parsed.is_valid(), "Expected bytecode lowering fixture to parse.")
	if not parsed.is_valid():
		return

	var result := GDCBytecodeLowerer.new().lower(parsed.file)
	_check(result.is_valid(), "Expected valid syntax to lower without diagnostics.")
	_check(result.dialogues.size() == 2, "Expected both dialogues to lower.")
	if result.dialogues.size() != 2:
		return

	var start: GDCBytecodeDialogue = result.dialogues[0]
	_check(start.identifier == "start" and start.speaker_override == "Narrator", "Expected dialogue metadata to be preserved.")
	_check(start.instructions.size() == 8, "Expected all top-level instructions to lower.")
	if start.instructions.size() != 8:
		return

	var say: GDCBytecodeSayInstruction = start.instructions[0]
	_check(say.text == "Hello" and say.speaker_override == "Guide", "Expected say text and speaker override to be preserved.")
	_check(say.has_auto_advance and say.auto_advance_unit == GDCBytecodeWaitInstruction.Unit.SECONDS, "Expected seconds auto-advance to be preserved.")
	_check(is_equal_approx(say.auto_advance_seconds, 1.5), "Expected seconds auto-advance duration.")

	_check(start.instructions[1] is GDCBytecodeSetSpeakerInstruction, "Expected set-speaker lowering.")
	var seconds_wait: GDCBytecodeWaitInstruction = start.instructions[2]
	_check(seconds_wait.unit == GDCBytecodeWaitInstruction.Unit.SECONDS and is_equal_approx(seconds_wait.seconds, 2.5), "Expected seconds wait lowering.")
	var frame_wait: GDCBytecodeWaitInstruction = start.instructions[3]
	_check(frame_wait.unit == GDCBytecodeWaitInstruction.Unit.FRAMES and frame_wait.frames == 12, "Expected process-frame wait lowering.")
	var physics_wait: GDCBytecodeWaitInstruction = start.instructions[4]
	_check(physics_wait.unit == GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES and physics_wait.frames == 3, "Expected physics-frame wait lowering.")
	_check(start.instructions[5] is GDCBytecodeEventInstruction, "Expected event lowering.")
	_check((start.instructions[5] as GDCBytecodeEventInstruction).identifier == "door_opened", "Expected event identifier.")
	_check(start.instructions[6] is GDCBytecodeSwitchInstruction, "Expected switch lowering.")
	_check((start.instructions[6] as GDCBytecodeSwitchInstruction).dialogue_identifier == "next", "Expected switch target.")
	_check(start.instructions[7] is GDCBytecodeEndInstruction, "Expected end lowering.")


func _test_bytecode_lowering_frame_autoadvance_and_choices() -> void:
	var source := """character Player
dialogue start:
	say "Process"
	autoadvance 60f
	say "Physics"
	autoadvance 30pf
	choice:
		"First":
			say "Inside"
			choice:
				"Nested":
					event selected
		"Second":
			wait 3f
	end
"""
	var parsed := _parse(source)
	_check(parsed.is_valid(), "Expected frame auto-advance and nested choice source to parse.")
	if not parsed.is_valid():
		return
	var result := GDCBytecodeLowerer.new().lower(parsed.file)
	_check(result.is_valid(), "Expected frame auto-advance and nested choice lowering to succeed.")
	if not result.is_valid():
		return
	var instructions = result.dialogues[0].instructions
	var process: GDCBytecodeSayInstruction = instructions[0]
	var physics: GDCBytecodeSayInstruction = instructions[1]
	_check(process.auto_advance_unit == GDCBytecodeWaitInstruction.Unit.FRAMES and process.auto_advance_frames == 60, "Expected process-frame auto-advance.")
	_check(physics.auto_advance_unit == GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES and physics.auto_advance_frames == 30, "Expected physics-frame auto-advance.")
	var choice: GDCBytecodeChoiceInstruction = instructions[2]
	_check(choice.options.size() == 2, "Expected both choice options.")
	if choice.options.size() == 2:
		_check(choice.options[0].instructions[0] is GDCBytecodeSayInstruction, "Expected nested option say lowering.")
		var nested: GDCBytecodeChoiceInstruction = choice.options[0].instructions[1]
		_check(nested.options[0].instructions[0] is GDCBytecodeEventInstruction, "Expected recursive nested choice lowering.")
		var option_wait: GDCBytecodeWaitInstruction = choice.options[1].instructions[0]
		_check(option_wait.unit == GDCBytecodeWaitInstruction.Unit.FRAMES and option_wait.frames == 3, "Expected wait lowering inside a choice option.")


func _test_bytecode_lowering_float32_overflow() -> void:
	var file := GDCFile.new(
		"Player",
		[
			GDCDialogue.new(
				"start",
				[
					GDCSayInstruction.new("Hello"),
					GDCWaitInstruction.new(1.0)
				]
			)
		]
	)
	var overflow_say: GDCSayInstruction = file.dialogues[0].instructions[0]
	overflow_say.location = GDCSourceLocation.new(7, 4)
	overflow_say.has_auto_advance = true
	overflow_say.auto_advance_seconds = 1.0e100
	var overflow_wait: GDCWaitInstruction = file.dialogues[0].instructions[1]
	overflow_wait.location = GDCSourceLocation.new(8, 4)
	overflow_wait.duration = 1.0e100

	var result := GDCBytecodeLowerer.new().lower(file)
	_check(not result.is_valid(), "Expected float32 overflow to produce lowering diagnostics.")
	_check(result.diagnostics.size() == 2, "Expected both auto-advance and wait overflow diagnostics.")
	if result.diagnostics.size() == 2:
		_check(result.diagnostics[0].code == "LWR003", "Expected LWR003 for auto-advance float32 overflow.")
		_check(result.diagnostics[1].code == "LWR004", "Expected LWR004 for wait float32 overflow.")
		_check(result.diagnostics[0].location.line == 7 and result.diagnostics[0].location.column == 4, "Expected auto-advance lowering diagnostics to retain the say instruction location.")
		_check(result.diagnostics[1].location.line == 8 and result.diagnostics[1].location.column == 4, "Expected wait lowering diagnostics to retain the wait instruction location.")


func _test_bytecode_lowering_end_inside_choice() -> void:
	var file := GDCFile.new(
		"Player",
		[
			GDCDialogue.new(
				"start",
				[
					GDCChoiceInstruction.new([
						GDCChoiceOption.new("Finish", [GDCEndInstruction.new()])
					])
				]
			)
		]
	)
	var result := GDCBytecodeLowerer.new().lower(file)
	_check(result.is_valid(), "Expected end inside a choice option to lower.")
	if result.is_valid():
		var choice: GDCBytecodeChoiceInstruction = result.dialogues[0].instructions[0]
		_check(choice.options[0].instructions[0] is GDCBytecodeEndInstruction, "Expected nested end instruction lowering.")



func _test_bytecode_leb128() -> void:
	var values := [0, 1, 127, 128, 300, 16383, 16384, 9223372036854775807]
	for value in values:
		var encoded := GDCLEB128.encode_unsigned(value)
		var decoded := GDCLEB128.decode_unsigned(encoded)
		_check(decoded.success, "Expected LEB128 value %s to decode." % value)
		if decoded.success:
			_check(decoded.value == value, "Expected LEB128 to round-trip %s." % value)
			_check(decoded.offset == encoded.size(), "Expected LEB128 decoder to report the consumed byte count.")

	var non_canonical := GDCLEB128.decode_unsigned(PackedByteArray([0x80, 0x00]))
	_check(not non_canonical.success, "Expected non-canonical LEB128 to be rejected.")
	var truncated := GDCLEB128.decode_unsigned(PackedByteArray([0x80]))
	_check(not truncated.success, "Expected truncated LEB128 to be rejected.")
	var overlong := GDCLEB128.decode_unsigned(PackedByteArray([0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x01]))
	_check(not overlong.success, "Expected values beyond signed 64-bit range to be rejected.")


func _test_bytecode_string_table() -> void:
	var table := GDCBytecodeStringTable.new()
	var hello_index := table.add(GDCBytecodeStringTable.DIALOGUE_TEXT, "Hello")
	var character_index := table.add(GDCBytecodeStringTable.CHARACTER_NAME, "Player")
	var duplicate_index := table.add(GDCBytecodeStringTable.DIALOGUE_TEXT, "Hello")
	var same_text_other_type := table.add(GDCBytecodeStringTable.CHARACTER_NAME, "Hello")
	_check(hello_index == 0 and character_index == 1, "Expected string table entries to receive sequential indices.")
	_check(duplicate_index == hello_index, "Expected duplicate typed strings to reuse their index.")
	_check(same_text_other_type != hello_index, "Expected identical text with different types to use separate entries.")

	var unicode_index := table.add(GDCBytecodeStringTable.CHARACTER_NAME, "é")
	_check(unicode_index == 3, "Expected Unicode strings to receive the next string index.")
	var bytes := table.serialize()
	var decoded := GDCBytecodeStringTable.deserialize(bytes)
	_check(decoded.success, "Expected serialized string table to deserialize.")
	if decoded.success:
		var restored: GDCBytecodeStringTable = decoded.string_table
		_check(restored.count == 4, "Expected all unique typed strings to be restored.")
		_check(restored.get_string(0) == "Hello", "Expected UTF-8 string content to survive round-trip.")
		_check(restored.get_string(1) == "Player", "Expected character name to survive round-trip.")
		_check(restored.get_string(3) == "é", "Expected multibyte UTF-8 content to survive round-trip.")
		_check(restored.get_string_type(1) == GDCBytecodeStringTable.CHARACTER_NAME, "Expected string type metadata to survive round-trip.")
		_check(decoded.offset == bytes.size(), "Expected string table deserializer to report the end offset.")


	var invalid_utf8 := GDCBytecodeStringTable.deserialize(PackedByteArray([0x01, 0x00, 0x01, 0xFF]))
	_check(not invalid_utf8.success, "Expected invalid UTF-8 string data to be rejected.")

func _test_bytecode_file_and_compatibility() -> void:
	var dialogue := GDCBytecodeDialogue.new([GDCBytecodeEndInstruction.new()], "start")
	var file := GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [dialogue], ["Base"])
	_check(file.bytecode_version == GDCBytecodeVersion.CURRENT, "Expected bytecode file version.")
	_check(file.character_name == "Player" and file.parents == ["Base"], "Expected bytecode file metadata.")
	_check(GDCBytecodeCompatibility.is_supported(GDCBytecodeVersion.CURRENT), "Expected current bytecode version to be supported.")
	_check(not GDCBytecodeCompatibility.is_supported(GDCBytecodeVersion.CURRENT + 1), "Expected unknown bytecode versions to be rejected.")



func _test_bytecode_header_and_metadata() -> void:
	var header := GDCBytecodeHeader.new(GDCBytecodeVersion.CURRENT, 1234)
	var header_bytes := header.serialize()
	_check(header_bytes.size() == 16, "Expected the GDCB header to be 16 bytes.")
	_check(header_bytes.slice(0, 4).get_string_from_ascii() == "GDCB", "Expected the GDCB magic signature.")
	var decoded_header := GDCBytecodeHeader.deserialize(header_bytes)
	_check(decoded_header.success, "Expected bytecode header to deserialize.")
	if decoded_header.success:
		_check(decoded_header.header.bytecode_version == GDCBytecodeVersion.CURRENT, "Expected bytecode version to round-trip.")
		_check(decoded_header.header.payload_length == 1234, "Expected payload length to round-trip.")
		_check(decoded_header.offset == 16, "Expected the header reader to advance by 16 bytes.")

	var metadata := GDCBytecodeMetadata.new(2, 300, 1, [3, 4])
	var metadata_bytes := metadata.serialize()
	var decoded_metadata := GDCBytecodeMetadata.deserialize(metadata_bytes)
	_check(decoded_metadata.success, "Expected bytecode metadata to deserialize.")
	if decoded_metadata.success:
		var restored: GDCBytecodeMetadata = decoded_metadata.metadata
		_check(restored.dialogue_count == 2, "Expected dialogue count to round-trip.")
		_check(restored.instruction_data_length == 300, "Expected instruction data length to round-trip.")
		_check(restored.character_name_string_index == 1, "Expected character string index to round-trip.")
		_check(restored.parent_character_string_indices == [3, 4], "Expected parent string indices to round-trip.")


func _test_bytecode_dialogue_directory() -> void:
	var directory := GDCBytecodeDialogueDirectory.new()
	directory.add(4, 0, 12, 0)
	directory.add(5, 12, 8, 3)
	var bytes := directory.serialize()
	var decoded := GDCBytecodeDialogueDirectory.deserialize(bytes, 2)
	_check(decoded.success, "Expected dialogue directory to deserialize.")
	if decoded.success:
		var restored: GDCBytecodeDialogueDirectory = decoded.directory
		_check(restored.entries.size() == 2, "Expected both dialogue directory entries.")
		_check(restored.entries[1].dialogue_id == 1, "Expected sequential dialogue IDs.")
		_check(restored.entries[1].dialogue_identifier_string_index == 5, "Expected dialogue identifier index.")
		_check(restored.entries[1].speaker_override_string_index_plus_one == 3, "Expected optional speaker index encoding.")
		_check(restored.entries[1].instruction_offset == 12 and restored.entries[1].instruction_length == 8, "Expected instruction range metadata.")



func _test_bytecode_instruction_round_trip() -> void:
	var table := GDCBytecodeStringTable.new()
	var writer := GDCBytecodeInstructionWriter.new()
	var bytes := PackedByteArray()
	var instructions: Array[GDCBytecodeInstruction] = [
		GDCBytecodeSayInstruction.new("Hello", "Guide"),
		GDCBytecodeSetSpeakerInstruction.new("Player"),
		GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.SECONDS, 1.5),
		GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.FRAMES, 0.0, 45),
		GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES, 0.0, 30),
		GDCBytecodeChoiceInstruction.new([
			GDCBytecodeChoiceOption.new("Continue", [
				GDCBytecodeSayInstruction.new("Nested"),
				GDCBytecodeEventInstruction.new("selected")
			])
		]),
		GDCBytecodeEventInstruction.new("door_opened"),
		GDCBytecodeSwitchInstruction.new("next"),
		GDCBytecodeEndInstruction.new()
	]
	var auto_say: GDCBytecodeSayInstruction = instructions[0]
	auto_say.has_auto_advance = true
	auto_say.auto_advance_seconds = 2.5
	for instruction in instructions:
		bytes.append_array(writer.write(instruction, table))

	var result := GDCBytecodeInstructionReader.new().read(bytes, table)
	_check(result.success, "Expected all bytecode instruction types to round-trip.")
	if not result.success:
		return
	_check(result.instructions.size() == instructions.size(), "Expected every bytecode instruction to be restored.")
	var restored_say: GDCBytecodeSayInstruction = result.instructions[0]
	_check(restored_say.text == "Hello" and restored_say.speaker_override == "Guide", "Expected Say fields to round-trip.")
	_check(restored_say.has_auto_advance and is_equal_approx(restored_say.auto_advance_seconds, 2.5), "Expected Say auto-advance to round-trip.")
	_check(result.instructions[3].frames == 45, "Expected process-frame wait to round-trip.")
	_check(result.instructions[4].unit == GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES, "Expected physics-frame wait to round-trip.")
	var restored_choice: GDCBytecodeChoiceInstruction = result.instructions[5]
	_check(restored_choice.options[0].instructions[0] is GDCBytecodeSayInstruction, "Expected nested Say instruction to round-trip.")
	_check((restored_choice.options[0].instructions[1] as GDCBytecodeEventInstruction).identifier == "selected", "Expected nested Event instruction to round-trip.")
	_check((result.instructions[7] as GDCBytecodeSwitchInstruction).dialogue_identifier == "next", "Expected Switch target to round-trip.")
	_check(result.instructions[8] is GDCBytecodeEndInstruction, "Expected End instruction to round-trip.")


func _test_bytecode_instruction_reader_rejects_invalid_data() -> void:
	var table := GDCBytecodeStringTable.new()
	table.add(GDCBytecodeStringTable.DIALOGUE_TEXT, "Hello")
	var reader := GDCBytecodeInstructionReader.new()
	_check(not reader.read(PackedByteArray([0xFF]), table).success, "Expected unknown opcodes to be rejected.")
	_check(not reader.read(PackedByteArray([0x03, 0x03]), table).success, "Expected unknown wait units to be rejected.")
	_check(not reader.read(PackedByteArray([0x01, 0x00]), table).success, "Expected truncated Say instructions to be rejected.")
	_check(reader.read(PackedByteArray([0x04, 0x01, 0x00, 0x01, 0x00]), table).success, "Expected End inside a Choice option to be accepted.")


func _test_bytecode_file_round_trip() -> void:
	var dialogue_one := GDCBytecodeDialogue.new([
		GDCBytecodeSayInstruction.new("Hello", "Guide"),
		GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.SECONDS, 1.25),
		GDCBytecodeEndInstruction.new()
	], "greeting", "Narrator")
	var dialogue_two := GDCBytecodeDialogue.new([
		GDCBytecodeChoiceInstruction.new([
			GDCBytecodeChoiceOption.new("Continue", [
				GDCBytecodeEndInstruction.new(),
				GDCBytecodeEventInstruction.new("continue_selected")
			])
		]),
		GDCBytecodeSwitchInstruction.new("next"),
		GDCBytecodeEndInstruction.new()
	], "choice")
	var file := GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		"Player",
		[dialogue_one, dialogue_two],
		["Base", "Shared"]
	)
	var written := GDCBytecodeWriter.new().write(file)
	_check(written.is_valid(), "Expected a complete bytecode file to serialize.")
	if not written.is_valid():
		return
	var restored := GDCBytecodeReader.new().read(written.data)
	_check(restored.is_valid(), "Expected serialized bytecode to deserialize: %s" % restored.error)
	if not restored.is_valid():
		return
	_check(restored.file.character_name == "Player", "Expected character name to round-trip.")
	_check(restored.file.parents == ["Base", "Shared"], "Expected parent characters to round-trip.")
	_check(restored.file.dialogues.size() == 2, "Expected both dialogues to round-trip.")
	_check(restored.file.dialogues[0].identifier == "greeting", "Expected dialogue identifiers to round-trip.")
	_check(restored.file.dialogues[0].speaker_override == "Narrator", "Expected dialogue speaker override to round-trip.")
	var restored_say: GDCBytecodeSayInstruction = restored.file.dialogues[0].instructions[0]
	_check(restored_say.text == "Hello" and restored_say.speaker_override == "Guide", "Expected Say data to round-trip through the complete file.")
	var restored_choice: GDCBytecodeChoiceInstruction = restored.file.dialogues[1].instructions[0]
	_check(restored_choice.options[0].instructions[0] is GDCBytecodeEndInstruction, "Expected nested End to round-trip through the complete file.")
	_check((restored_choice.options[0].instructions[1] as GDCBytecodeEventInstruction).identifier == "continue_selected", "Expected following nested instruction to round-trip.")
	_check((restored.file.dialogues[1].instructions[1] as GDCBytecodeSwitchInstruction).dialogue_identifier == "next", "Expected Switch instruction to round-trip.")


func _test_bytecode_cross_runtime_portability() -> void:
	var instructions: Array[GDCBytecodeInstruction] = [
		GDCBytecodeSetSpeakerInstruction.new("Player"),
		GDCBytecodeSayInstruction.new("Hello", "Morgan"),
		GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.SECONDS, 1.5),
		GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.FRAMES, 0.0, 12),
		GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES, 0.0, 7),
		GDCBytecodeChoiceInstruction.new([
			GDCBytecodeChoiceOption.new("Proceed", [
				GDCBytecodeSayInstruction.new("Nested line"),
				GDCBytecodeEndInstruction.new()
			]),
			GDCBytecodeChoiceOption.new("Leave", [
				GDCBytecodeEventInstruction.new("LeaveEvent")
			])
		]),
		GDCBytecodeEventInstruction.new("OpenDoor"),
		GDCBytecodeSwitchInstruction.new("next"),
		GDCBytecodeEndInstruction.new()
	]
	var say: GDCBytecodeSayInstruction = instructions[1]
	say.has_auto_advance = true
	say.auto_advance_unit = GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES
	say.auto_advance_frames = 5
	var file := GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		"Player",
		[GDCBytecodeDialogue.new(instructions, "intro", "Narrator")],
		["Base", "Shared"]
	)
	var written := GDCBytecodeWriter.new().write(file)
	_check(written.is_valid(), "Expected Native to write the shared cross-runtime fixture.")
	if not written.is_valid():
		return

	var fixture_directory := ProjectSettings.globalize_path("res://../../test-project/.godot")
	DirAccess.make_dir_recursive_absolute(fixture_directory)
	var native_fixture_path := fixture_directory.path_join("gdc-native-to-mono.gdcb")
	var mono_fixture_path := fixture_directory.path_join("gdc-mono-to-native.gdcb")
	var native_output := FileAccess.open(native_fixture_path, FileAccess.WRITE)
	_check(native_output != null, "Expected to create the Native-to-Mono bytecode fixture.")
	if native_output == null:
		return
	native_output.store_buffer(written.data)
	native_output.close()

	if not FileAccess.file_exists(mono_fixture_path):
		return
	var mono_bytes := FileAccess.get_file_as_bytes(mono_fixture_path)
	_check(mono_bytes == written.data, "Expected Mono and Native writers to produce byte-identical GDCB files.")
	var mono_read := GDCBytecodeReader.new().read(mono_bytes)
	_check(mono_read.is_valid(), "Expected Native to read the bytecode file produced by Mono: %s" % mono_read.error)
	if not mono_read.is_valid():
		return
	_check(mono_read.file.character_name == "Player", "Expected cross-runtime character metadata.")
	_check(mono_read.file.parents == ["Base", "Shared"], "Expected cross-runtime parent metadata.")
	_check(mono_read.file.dialogues[0].speaker_override == "Narrator", "Expected cross-runtime dialogue speaker override.")
	var restored_say: GDCBytecodeSayInstruction = mono_read.file.dialogues[0].instructions[1]
	_check(restored_say.text == "Hello" and restored_say.speaker_override == "Morgan", "Expected cross-runtime Say fields.")
	_check(restored_say.has_auto_advance and restored_say.auto_advance_unit == GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES and restored_say.auto_advance_frames == 5, "Expected cross-runtime physics-frame auto-advance.")
	_check(mono_read.file.dialogues[0].instructions[2].unit == GDCBytecodeWaitInstruction.Unit.SECONDS, "Expected cross-runtime seconds wait.")
	_check(mono_read.file.dialogues[0].instructions[3].unit == GDCBytecodeWaitInstruction.Unit.FRAMES, "Expected cross-runtime process-frame wait.")
	_check(mono_read.file.dialogues[0].instructions[4].unit == GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES, "Expected cross-runtime physics-frame wait.")
	var restored_choice: GDCBytecodeChoiceInstruction = mono_read.file.dialogues[0].instructions[5]
	_check(restored_choice.options[0].instructions[1] is GDCBytecodeEndInstruction, "Expected cross-runtime nested End.")


func _test_bytecode_file_rejects_invalid_data() -> void:
	var missing_end := GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		"Player",
		[GDCBytecodeDialogue.new([GDCBytecodeSayInstruction.new("Hello")], "start")]
	)
	_check(not GDCBytecodeWriter.new().write(missing_end).is_valid(), "Expected writer to reject dialogues without End.")

	var nested_end := GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		"Player",
		[GDCBytecodeDialogue.new([
			GDCBytecodeChoiceInstruction.new([
				GDCBytecodeChoiceOption.new("Finish", [GDCBytecodeEndInstruction.new()])
			]),
			GDCBytecodeEndInstruction.new()
		], "start")]
	)
	var nested_written := GDCBytecodeWriter.new().write(nested_end)
	_check(nested_written.is_valid(), "Expected writer to allow End inside choice options.")
	if nested_written.is_valid():
		var nested_restored := GDCBytecodeReader.new().read(nested_written.data)
		_check(nested_restored.is_valid(), "Expected reader to preserve End inside choice options.")
		if nested_restored.is_valid():
			var nested_choice: GDCBytecodeChoiceInstruction = nested_restored.file.dialogues[0].instructions[0]
			_check(nested_choice.options[0].instructions[0] is GDCBytecodeEndInstruction, "Expected nested End to survive serialization.")

	var valid := GDCBytecodeWriter.new().write(GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		"Player",
		[]
	))
	if valid.is_valid():
		var trailing := valid.data.duplicate()
		trailing.append(0xFF)
		_check(not GDCBytecodeReader.new().read(trailing).is_valid(), "Expected reader to reject trailing file data.")
		var truncated := valid.data.slice(0, valid.data.size() - 1)
		_check(not GDCBytecodeReader.new().read(truncated).is_valid(), "Expected reader to reject truncated payloads.")
	_check(not GDCBytecodeReader.new().read(PackedByteArray([0, 0, 0, 0])).is_valid(), "Expected reader to reject an invalid signature.")



func _test_compiler_pipeline() -> void:
	var source := """extends BaseCharacter, SecondaryCharacter
character Player
dialogue greeting as Narrator:
	say "Hello!"
	autoadvance 1.5
	choice:
		"Continue":
			event continued
		"Leave":
			say "Goodbye."
	end
"""
	var result := GDCCompiler.new().compile(source)
	_check(result.is_valid(), "Expected valid source to compile: %s" % _compilation_messages(result))
	if not result.is_valid():
		return

	var loaded := GDCBytecodeReader.new().read(result.bytecode)
	_check(loaded.is_valid(), "Expected compiler output to be readable bytecode.")
	if not loaded.is_valid():
		return
	_check(loaded.file.character_name == "Player", "Expected compiler to preserve character name.")
	_check(loaded.file.parents == ["BaseCharacter", "SecondaryCharacter"], "Expected compiler to preserve parent names.")
	var dialogue: GDCBytecodeDialogue = loaded.file.dialogues[0]
	_check(dialogue.identifier == "greeting" and dialogue.speaker_override == "Narrator", "Expected compiler to preserve dialogue metadata.")
	var say: GDCBytecodeSayInstruction = dialogue.instructions[0]
	_check(say.text == "Hello!" and say.has_auto_advance, "Expected compiler to lower Say and auto-advance.")
	var choice: GDCBytecodeChoiceInstruction = dialogue.instructions[1]
	_check(choice.options.size() == 2, "Expected compiler to preserve both choice options.")
	_check((choice.options[0].instructions[0] as GDCBytecodeEventInstruction).identifier == "continued", "Expected compiler to preserve nested events.")


func _test_compiler_diagnostics() -> void:
	var lexical := GDCCompiler.new().compile("""character Player
dialogue greeting:
	say "Hello" $
	end
""")
	_check(not lexical.is_valid(), "Expected lexical errors to prevent bytecode generation.")
	_check(lexical.diagnostics.any(func(diagnostic): return diagnostic.stage == GDCCompilationStage.Stage.LEXING and diagnostic.code == "LEX003"), "Expected compiler to report lexer diagnostics.")

	var syntax := GDCCompiler.new().compile("""character Player
dialogue greeting:
	say "Hello"
""")
	_check(not syntax.is_valid(), "Expected syntax errors to prevent bytecode generation.")
	_check(syntax.diagnostics.any(func(diagnostic): return diagnostic.stage == GDCCompilationStage.Stage.PARSING and diagnostic.code == "PAR004"), "Expected compiler to report parser diagnostics.")


func _compilation_messages(result: GDCCompilationResult) -> String:
	var messages: Array[String] = []
	for diagnostic in result.diagnostics:
		messages.append("%s: %s" % [diagnostic.code, diagnostic.message])
	return "\n".join(messages)



func _test_project_dialogue_resolution() -> void:
	var parent := GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		"Parent",
		[
			GDCBytecodeDialogue.new([GDCBytecodeEndInstruction.new()], "inherited"),
			GDCBytecodeDialogue.new([GDCBytecodeEndInstruction.new()], "own")
		]
	)
	var child := GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		"Child",
		[
			GDCBytecodeDialogue.new([GDCBytecodeEndInstruction.new()], "own", "ChildSpeaker")
		],
		["Parent"]
	)
	var resolver := GDCProjectDialogueResolver.new([child, parent])
	var inherited := resolver.resolve("Child", "inherited")
	_check(inherited != null, "Expected inherited dialogue resolution.")
	if inherited != null:
		_check(inherited.requested_character_name == "Child", "Expected requested character to be retained.")
		_check(inherited.source_character_name == "Parent", "Expected inherited source character.")
		_check(inherited.speaker_name == "Child", "Expected inherited dialogue to use requested character as default speaker.")
	var own := resolver.resolve("Child", "own")
	_check(own != null and own.source_character_name == "Child", "Expected the child's own dialogue to take precedence.")
	if own != null:
		_check(own.speaker_name == "ChildSpeaker", "Expected dialogue speaker override to take precedence.")
	_check(resolver.resolve("Missing", "own") == null, "Expected unknown characters not to resolve.")
	_check(resolver.resolve("Child", "missing") == null, "Expected missing dialogues not to resolve.")


func _test_project_validation() -> void:
	var base := GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		"Base",
		[
			GDCBytecodeDialogue.new([
				GDCBytecodeSwitchInstruction.new("inherited"),
				GDCBytecodeEndInstruction.new()
			], "start"),
			GDCBytecodeDialogue.new([GDCBytecodeEndInstruction.new()], "inherited")
		]
	)
	var child := GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		"Child",
		[
			GDCBytecodeDialogue.new([
				GDCBytecodeChoiceInstruction.new([
					GDCBytecodeChoiceOption.new("Go", [
						GDCBytecodeSwitchInstruction.new("missing")
					])
				]),
				GDCBytecodeEndInstruction.new()
			], "start")
		],
		["Base"]
	)
	var valid := GDCProjectValidator.new().validate([base, child])
	_check(not valid.is_valid(), "Expected an unresolved nested switch to fail project validation.")
	_check(valid.diagnostics.any(func(diagnostic): return diagnostic.code == "PRJ006"), "Expected PRJ006 for unresolved nested switch targets.")

	var duplicate_and_cycles := GDCProjectValidator.new().validate([
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "First", [
			GDCBytecodeDialogue.new([GDCBytecodeEndInstruction.new()], "same"),
			GDCBytecodeDialogue.new([GDCBytecodeEndInstruction.new()], "same")
		], ["Second"]),
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Second", [], ["First"]),
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Second", [], ["Missing"]),
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Third", [], ["Missing"])
	])
	_check(duplicate_and_cycles.diagnostics.any(func(diagnostic): return diagnostic.code == "PRJ001"), "Expected duplicate character names to be diagnosed.")
	_check(duplicate_and_cycles.diagnostics.any(func(diagnostic): return diagnostic.code == "PRJ003"), "Expected duplicate dialogue identifiers to be diagnosed.")
	_check(duplicate_and_cycles.diagnostics.any(func(diagnostic): return diagnostic.code == "PRJ004"), "Expected missing parent characters to be diagnosed.")
	_check(duplicate_and_cycles.diagnostics.any(func(diagnostic): return diagnostic.code == "PRJ005"), "Expected inheritance cycles to be diagnosed.")



func _test_project_compiler_source_discovery_and_exclusions() -> void:
	var root := _create_temp_project()
	_write_temp_source(root, "Characters/Player.gdc2", "character Player\ndialogue start:\n\tend\n")
	_write_temp_source(root, "Quests/Main/Introduction.gdc2", "character Introduction\ndialogue start:\n\tend\n")
	_write_temp_source(root, "dialogue/merchant.gdc2", "character Merchant\ndialogue start:\n\tend\n")
	_write_temp_source(root, ".godot/generated.gdc2", "character Generated\ndialogue start:\n\tend\n")
	_write_temp_source(root, ".git/hooks/example.gdc2", "character GitFile\ndialogue start:\n\tend\n")
	_write_temp_source(root, "addons/example/plugin.gdc2", "character Plugin\ndialogue start:\n\tend\n")
	_write_temp_source(root, "Characters/addons/Dialogue.gdc2", "character Dialogue\ndialogue start:\n\tend\n")

	var result := ProjectCompilerScript.new().compile(root)
	_check(result.is_valid(), "Expected project compilation to succeed.")
	_check(result.compiled_files.size() == 4, "Expected recursive source discovery with only root addons and generated folders excluded.")
	_check(FileAccess.file_exists(root.path_join(".godot/gdc/Characters/Player.gdcb")), "Expected compiled bytecode to preserve the Characters relative path.")
	_check(FileAccess.file_exists(root.path_join(".godot/gdc/Quests/Main/Introduction.gdcb")), "Expected nested quest bytecode output.")
	_check(FileAccess.file_exists(root.path_join(".godot/gdc/Characters/addons/Dialogue.gdcb")), "Expected nested addons folders to be included.")
	_check(not FileAccess.file_exists(root.path_join(".godot/gdc/addons/example/plugin.gdcb")), "Expected the root addons folder to be excluded.")
	_remove_temp_project(root)


func _test_project_compiler_invalid_sources_and_project_validation() -> void:
	var root := _create_temp_project()
	_write_temp_source(root, "valid/Player.gdc2", "character Player\ndialogue start:\n\tend\n")
	var invalid_source := _write_temp_source(root, "invalid/Bad.gdc2", "character Bad\ndialogue start:\n\tsay \"Hello\" $\n\tend\n")
	var stale_output := root.path_join(".godot/gdc/invalid/Bad.gdcb")
	DirAccess.make_dir_recursive_absolute(stale_output.get_base_dir())
	var stale_file := FileAccess.open(stale_output, FileAccess.WRITE)
	stale_file.store_buffer(PackedByteArray([1, 2, 3]))
	stale_file.close()

	var invalid_result := ProjectCompilerScript.new().compile(root)
	_check(not invalid_result.is_valid(), "Expected an invalid source to fail project compilation.")
	_check(invalid_result.compiled_files.size() == 1, "Expected valid source files to compile despite a separate invalid source.")
	_check(not FileAccess.file_exists(stale_output), "Expected stale bytecode for an invalid source to be removed.")
	_check(invalid_result.diagnostics.any(func(diagnostic): return diagnostic.source_path == invalid_source), "Expected source-specific compilation diagnostics.")
	_remove_temp_project(root)

	var invalid_project := _create_temp_project()
	_write_temp_source(invalid_project, "Characters/Child.gdc2", "extends MissingParent\ncharacter Child\ndialogue start:\n\tswitch missing\n\tend\n")
	var project_result := ProjectCompilerScript.new().compile(invalid_project)
	_check(not project_result.is_valid(), "Expected project-wide validation errors to fail compilation.")
	_check(project_result.diagnostics.is_empty(), "Expected valid individual files to reach project validation.")
	_check(project_result.validation_diagnostics.any(func(diagnostic): return diagnostic.code == "PRJ004"), "Expected missing parent validation.")
	_check(project_result.validation_diagnostics.any(func(diagnostic): return diagnostic.code == "PRJ006"), "Expected unresolved switch validation.")
	_check(project_result.compiled_files.is_empty(), "Expected no bytecode outputs when project validation fails.")
	_check(not FileAccess.file_exists(invalid_project.path_join(".godot/gdc/Characters/Child.gdcb")), "Expected failed project validation to prevent bytecode output.")
	_remove_temp_project(invalid_project)


func _test_project_compiler_cross_file_inheritance() -> void:
	var root := _create_temp_project()
	_write_temp_source(root, "Characters/Child.gdc2", "extends Parent\ncharacter Child\ndialogue start:\n\tend\n")
	_write_temp_source(root, "Characters/Parent.gdc2", "character Parent\ndialogue start:\n\tend\n")
	var result := ProjectCompilerScript.new().compile(root)
	_check(result.is_valid(), "Expected cross-file parent references to validate.")
	_check(result.compiled_files.size() == 2, "Expected both parent and child bytecode files.")
	_remove_temp_project(root)


func _create_temp_project() -> String:
	var root := OS.get_user_data_dir().path_join("GDCNativeTests_%d" % Time.get_ticks_usec())
	DirAccess.make_dir_recursive_absolute(root)
	return root


func _write_temp_source(root: String, relative_path: String, source: String) -> String:
	var path := root.path_join(relative_path)
	DirAccess.make_dir_recursive_absolute(path.get_base_dir())
	var file := FileAccess.open(path, FileAccess.WRITE)
	file.store_string(source)
	file.close()
	return path


func _remove_temp_project(path: String) -> void:
	for file_name in DirAccess.get_files_at(path):
		DirAccess.remove_absolute(path.path_join(file_name))
	for directory_name in DirAccess.get_directories_at(path):
		_remove_temp_project(path.path_join(directory_name))
	DirAccess.remove_absolute(path)



func _test_interpreter_basic_execution() -> void:
	var interpreter := InterpreterScript.new()
	var lines: Array[String] = []
	var speakers: Array[String] = []
	interpreter.dialogue_line_requested.connect(func(text: String, speaker: String, _auto: bool, _seconds: float) -> void:
		lines.append(text)
		speakers.append(speaker)
	)
	interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([
				GDCBytecodeSetSpeakerInstruction.new("Narrator"),
				GDCBytecodeSayInstruction.new("Hello"),
				GDCBytecodeEndInstruction.new()
			], "intro")
		]),
		"intro"
	)
	_check(lines == ["Hello"] and speakers == ["Narrator"], "Expected interpreter to execute speaker and Say instructions.")
	_check(interpreter._state.status == GDCExecutionStatus.Status.WAITING_FOR_INPUT, "Expected Say to wait for input.")
	interpreter.free()


func _test_interpreter_wait_modes_and_auto_advance() -> void:
	var interpreter := InterpreterScript.new()
	var lines: Array[String] = []
	interpreter.dialogue_line_requested.connect(func(text: String, _speaker: String, _auto: bool, _seconds: float) -> void:
		lines.append(text)
	)
	interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([
				GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.SECONDS, 1.0),
				GDCBytecodeSayInstruction.new("After seconds"),
				GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.FRAMES, 0.0, 2),
				GDCBytecodeSayInstruction.new("After frames")
			], "intro")
		]),
		"intro"
	)
	interpreter._process(0.5)
	_check(lines.is_empty(), "Expected seconds wait to remain active before its duration.")
	interpreter._process(0.5)
	_check(lines == ["After seconds"], "Expected seconds wait to resume execution.")
	interpreter.advance()
	_check(interpreter._state.status == GDCExecutionStatus.Status.WAITING_FOR_TIMER, "Expected process-frame wait to start.")
	interpreter._process(1.0 / 60.0)
	_check(lines == ["After seconds"], "Expected process-frame wait to require both frames.")
	interpreter._process(1.0 / 60.0)
	_check(lines == ["After seconds", "After frames"], "Expected process-frame wait to resume execution.")
	interpreter.free()

	var physics_interpreter := InterpreterScript.new()
	var physics_lines: Array[String] = []
	physics_interpreter.dialogue_line_requested.connect(func(text: String, _speaker: String, _auto: bool, _seconds: float) -> void:
		physics_lines.append(text)
	)
	physics_interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([
				GDCBytecodeWaitInstruction.new(GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES, 0.0, 2),
				GDCBytecodeSayInstruction.new("After physics")
			], "intro")
		]),
		"intro"
	)
	physics_interpreter._physics_process(1.0 / 60.0)
	_check(physics_lines.is_empty(), "Expected physics wait to require both physics frames.")
	physics_interpreter._physics_process(1.0 / 60.0)
	_check(physics_lines == ["After physics"], "Expected physics wait to resume execution.")
	physics_interpreter.free()


func _test_interpreter_choices_switch_and_end() -> void:
	var interpreter := InterpreterScript.new()
	var lines: Array[String] = []
	var events: Array[String] = []
	var finished: Array[String] = []
	interpreter.dialogue_line_requested.connect(func(text: String, _speaker: String, _auto: bool, _seconds: float) -> void:
		lines.append(text)
	)
	interpreter.event_requested.connect(func(identifier: String) -> void:
		events.append(identifier)
	)
	interpreter.dialogue_finished.connect(func(identifier: String) -> void:
		finished.append(identifier)
	)
	interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([
				GDCBytecodeChoiceInstruction.new([
					GDCBytecodeChoiceOption.new("Choose", [
						GDCBytecodeEventInstruction.new("selected"),
						GDCBytecodeEndInstruction.new(),
						GDCBytecodeSayInstruction.new("Never")
					])
				]),
				GDCBytecodeSayInstruction.new("Never parent")
			], "intro")
		]),
		"intro"
	)
	_check(interpreter._state.status == GDCExecutionStatus.Status.WAITING_FOR_CHOICE, "Expected choice instruction to wait for selection.")
	interpreter.select_choice(0)
	_check(events == ["selected"], "Expected selected option event.")
	_check(lines.is_empty(), "Expected nested End to stop all execution immediately.")
	_check(finished == ["intro"], "Expected nested End to finish the dialogue.")
	interpreter.free()

	var switch_interpreter := InterpreterScript.new()
	var switched_lines: Array[String] = []
	switch_interpreter.dialogue_line_requested.connect(func(text: String, _speaker: String, _auto: bool, _seconds: float) -> void:
		switched_lines.append(text)
	)
	switch_interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([
				GDCBytecodeSwitchInstruction.new("target"),
				GDCBytecodeSayInstruction.new("Old dialogue")
			], "intro"),
			GDCBytecodeDialogue.new([
				GDCBytecodeSayInstruction.new("Target dialogue")
			], "target")
		]),
		"intro"
	)
	_check(switched_lines == ["Target dialogue"], "Expected Switch to abandon the old dialogue and execute the target.")
	switch_interpreter.free()


func _test_interpreter_input_pause_and_stop() -> void:
	var action := "gdc_native_interpreter_advance"
	if InputMap.has_action(action):
		InputMap.erase_action(action)
	InputMap.add_action(action)

	var interpreter := InterpreterScript.new()
	var lines: Array[String] = []
	interpreter.dialogue_line_requested.connect(func(text: String, _speaker: String, _auto: bool, _seconds: float) -> void:
		lines.append(text)
	)
	interpreter.set_advance_input(action)
	interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([
				GDCBytecodeSayInstruction.new("First"),
				GDCBytecodeSayInstruction.new("Second")
			], "intro")
		]),
		"intro"
	)
	interpreter.pause()
	Input.action_press(action)
	interpreter._process(1.0)
	Input.action_release(action)
	_check(lines == ["First"], "Expected paused interpreter to ignore advance input.")
	interpreter.resume()
	Input.action_press(action)
	interpreter._process(0.0)
	Input.action_release(action)
	_check(lines == ["First", "Second"], "Expected resumed interpreter to accept advance input.")
	interpreter.stop()
	_check(interpreter._state.status == GDCExecutionStatus.Status.STOPPED, "Expected Stop to clear interpreter execution.")
	interpreter.free()
	InputMap.erase_action(action)



func _test_interpreter_invalid_pause_duration() -> void:
	var action := "gdc_native_interpreter_invalid_pause"
	if InputMap.has_action(action):
		InputMap.erase_action(action)
	InputMap.add_action(action)

	var interpreter = InterpreterScript.new()
	var lines: Array[String] = []
	var errors: Array[String] = []
	interpreter.dialogue_line_requested.connect(func(text: String, _speaker: String, _auto: bool, _seconds: float) -> void:
		lines.append(text)
	)
	interpreter.execution_error.connect(func(message: String) -> void:
		errors.append(message)
	)
	interpreter.set_advance_input(action)
	interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([
				GDCBytecodeSayInstruction.new("First"),
				GDCBytecodeSayInstruction.new("Second")
			], "intro")
		]),
		"intro"
	)
	interpreter.pause(-1.0)
	_check(errors == ["Pause duration must be finite and nonnegative."], "Expected invalid pause duration to emit an execution error.")
	_check(lines == ["First"], "Expected invalid pause duration to leave the current dialogue state unchanged.")
	Input.action_press(action)
	interpreter._process(0.0)
	Input.action_release(action)
	_check(lines == ["First", "Second"], "Expected the dialogue to remain advanceable after an invalid pause request.")

	interpreter.free()
	InputMap.erase_action(action)


func _test_runtime_loader_path_and_uid() -> void:
	var project_root := ProjectSettings.globalize_path("res://")
	var fixture_name := "gdc_native_loader_%d" % Time.get_ticks_usec()
	var fixture_root := project_root.path_join(fixture_name)
	var source_path := fixture_root.path_join("Characters/Player.gdc2")
	var resource_path := "res://%s/Characters/Player.gdc2" % fixture_name
	var output_path := project_root.path_join(".godot/gdc").path_join(fixture_name).path_join("Characters/Player.gdcb")
	DirAccess.make_dir_recursive_absolute(source_path.get_base_dir())
	var source_file := FileAccess.open(source_path, FileAccess.WRITE)
	source_file.store_string("character Player\ndialogue start:\n\tend\n")
	source_file.close()

	var missing_bytecode := GDCDialogueLoader.new(project_root).load(resource_path)
	_check(not missing_bytecode.is_valid() and missing_bytecode.diagnostic.code == "LOAD003", "Expected missing bytecode to produce LOAD003.")

	var compilation := GDCCompiler.new().compile("character Player\ndialogue start:\n\tend\n")
	_check(compilation.is_valid(), "Expected loader fixture source to compile.")
	DirAccess.make_dir_recursive_absolute(output_path.get_base_dir())
	var bytecode_file := FileAccess.open(output_path, FileAccess.WRITE)
	bytecode_file.store_buffer(compilation.bytecode)
	bytecode_file.close()

	var loader := GDCDialogueLoader.new(project_root)
	var loaded := loader.load(resource_path)
	_check(loaded.is_valid(), "Expected source path loading to succeed.")
	if loaded.is_valid():
		_check(loaded.bytecode_file.character_name == "Player", "Expected loader to return the compiled bytecode file.")

	var uid_id := ResourceUID.create_id()
	ResourceUID.add_id(uid_id, resource_path)
	var uid := ResourceUID.id_to_text(uid_id)
	var uid_loaded := GDCDialogueLoader.new(project_root).load(uid)
	_check(uid_loaded.is_valid(), "Expected UID loading to resolve to the source path.")
	ResourceUID.remove_id(uid_id)

	var missing_source := loader.load("res://missing/Player.gdc2")
	_check(not missing_source.is_valid() and missing_source.diagnostic.code == "LOAD001", "Expected missing source to produce LOAD001.")
	var invalid_uid := loader.load("uid://1234567890123456789")
	_check(not invalid_uid.is_valid() and invalid_uid.diagnostic.code == "LOAD002", "Expected unresolved UID to produce LOAD002.")
	var invalid_extension := loader.load("res://Characters/Player.txt")
	_check(not invalid_extension.is_valid() and invalid_extension.diagnostic.code == "LOAD005", "Expected non-GDC source paths to produce LOAD005.")

	GDC.clear_cache()
	_remove_temp_project(fixture_root)
	if FileAccess.file_exists(output_path):
		DirAccess.remove_absolute(output_path)


func _test_runtime_loader_cache_and_static_api() -> void:
	var project_root := ProjectSettings.globalize_path("res://")
	var fixture_name := "gdc_native_loader_cache_%d" % Time.get_ticks_usec()
	var fixture_root := project_root.path_join(fixture_name)
	var source_path := fixture_root.path_join("Characters/Player.gdc2")
	var resource_path := "res://%s/Characters/Player.gdc2" % fixture_name
	var output_path := project_root.path_join(".godot/gdc").path_join(fixture_name).path_join("Characters/Player.gdcb")
	DirAccess.make_dir_recursive_absolute(source_path.get_base_dir())
	var source_file := FileAccess.open(source_path, FileAccess.WRITE)
	source_file.store_string("character Player\ndialogue start:\n\tend\n")
	source_file.close()
	var compilation := GDCCompiler.new().compile("character Player\ndialogue start:\n\tend\n")
	_check(compilation.is_valid(), "Expected static loader fixture source to compile.")
	DirAccess.make_dir_recursive_absolute(output_path.get_base_dir())
	var bytecode_file := FileAccess.open(output_path, FileAccess.WRITE)
	bytecode_file.store_buffer(compilation.bytecode)
	bytecode_file.close()

	GDC.clear_cache()
	var first := GDC.load(resource_path)
	_check(first.is_valid(), "Expected static loader API to load a valid resource path.")
	if FileAccess.file_exists(output_path):
		DirAccess.remove_absolute(output_path)
	var cached := GDC.load(resource_path)
	_check(cached.is_valid(), "Expected cached bytecode to remain available after the file is removed.")
	GDC.clear_cache()
	var after_clear := GDC.load(resource_path)
	_check(not after_clear.is_valid() and after_clear.diagnostic.code == "LOAD003", "Expected clearing the cache to require the bytecode file again.")

	GDC.clear_cache()
	_remove_temp_project(fixture_root)
	if FileAccess.file_exists(output_path):
		DirAccess.remove_absolute(output_path)



func _test_project_compile_load_and_interpret_end_to_end() -> void:
	var project_root := ProjectSettings.globalize_path("res://")
	var fixture_name := "gdc_native_integration_%d" % Time.get_ticks_usec()
	var fixture_root := project_root.path_join(fixture_name)
	var source_path := fixture_root.path_join("Characters/Player.gdc2")
	var output_path := project_root.path_join(".godot/gdc").path_join(fixture_name).path_join("Characters/Player.gdcb")
	var resource_path := "res://%s/Characters/Player.gdc2" % fixture_name
	DirAccess.make_dir_recursive_absolute(source_path.get_base_dir())
	var source := FileAccess.open(source_path, FileAccess.WRITE)
	source.store_string("""character Player
dialogue intro:
	choice:
		"Finish":
			end
			say "This must never execute."
	end
""")
	source.close()

	GDC.clear_cache()
	var compilation := ProjectCompilerScript.new().compile(project_root)
	var compilation_errors := compilation.diagnostics.map(func(item: GDCProjectCompilationDiagnostic) -> String:
		return "%s: %s" % [item.diagnostic.code, item.diagnostic.message]
	)
	var validation_errors := compilation.validation_diagnostics.map(func(item: GDCProjectValidationDiagnostic) -> String:
		return "%s: %s" % [item.code, item.message]
	)
	_check(compilation.is_valid(), "Expected end-to-end project compilation to succeed. Compilation: %s. Validation: %s." % [compilation_errors, validation_errors])
	_check(FileAccess.file_exists(output_path), "Expected project compiler to write the internal .gdcb file.")
	if not compilation.is_valid() or not FileAccess.file_exists(output_path):
		GDC.clear_cache()
		_remove_temp_project(fixture_root)
		return

	var loaded := GDC.load(resource_path)
	_check(loaded.is_valid(), "Expected GDC.load to load the compiled source path.")
	if loaded.is_valid():
		var interpreter = InterpreterScript.new()
		var choices: Array[String] = []
		var lines: Array[String] = []
		var finished: Array[String] = []
		interpreter.choice_requested.connect(func(options: Array[String]) -> void:
			choices.append_array(options)
		)
		interpreter.dialogue_line_requested.connect(func(text: String, _speaker: String, _auto: bool, _seconds: float) -> void:
			lines.append(text)
		)
		interpreter.dialogue_finished.connect(func(identifier: String) -> void:
			finished.append(identifier)
		)
		interpreter.start(loaded.bytecode_file, "intro")
		_check(choices == ["Finish"], "Expected the serialized choice to be available after loading.")
		interpreter.select_choice(0)
		_check(lines.is_empty(), "Expected nested End to prevent later option instructions from executing.")
		_check(finished == ["intro"], "Expected nested End to finish the loaded dialogue.")
		interpreter.free()

	GDC.clear_cache()
	_remove_temp_project(fixture_root)
	if FileAccess.file_exists(output_path):
		DirAccess.remove_absolute(output_path)



func _test_interpreter_runtime_parity_edges() -> void:
	var errors: Array[String] = []
	var interpreter = InterpreterScript.new()
	interpreter.execution_error.connect(func(message: String) -> void:
		errors.append(message)
	)
	interpreter.start(null, "intro")
	_check(errors == ["Cannot start a dialogue with a null bytecode file."], "Expected null bytecode files to emit an execution error.")
	errors.clear()
	interpreter.start(GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", []), "missing")
	_check(errors.size() == 1 and errors[0].contains("was not found"), "Expected missing dialogue identifiers to emit an execution error.")
	interpreter.free()

	var action := "gdc_native_speaker_override"
	if InputMap.has_action(action):
		InputMap.erase_action(action)
	InputMap.add_action(action)
	var speaker_interpreter = InterpreterScript.new()
	var speakers: Array[String] = []
	speaker_interpreter.dialogue_line_requested.connect(func(_text: String, speaker: String, _auto: bool, _seconds: float) -> void:
		speakers.append(speaker)
	)
	speaker_interpreter.set_advance_input(action)
	speaker_interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([
				GDCBytecodeSetSpeakerInstruction.new("Persistent"),
				GDCBytecodeSayInstruction.new("Temporary line", "Temporary"),
				GDCBytecodeSayInstruction.new("Persistent line")
			], "intro")
		]),
		"intro"
	)
	_check(speakers == ["Temporary"], "Expected per-line speaker override.")
	Input.action_press(action)
	speaker_interpreter._process(0.0)
	Input.action_release(action)
	_check(speakers == ["Temporary", "Persistent"], "Expected per-line speaker override not to mutate persistent speaker.")
	speaker_interpreter.free()
	InputMap.erase_action(action)

	var auto_interpreter = InterpreterScript.new()
	var auto_lines: Array[String] = []
	auto_interpreter.dialogue_line_requested.connect(func(text: String, _speaker: String, _auto: bool, _seconds: float) -> void:
		auto_lines.append(text)
	)
	var auto_say := GDCBytecodeSayInstruction.new("First")
	auto_say.has_auto_advance = true
	auto_say.auto_advance_seconds = 1.0
	auto_interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([
				auto_say,
				GDCBytecodeSayInstruction.new("Second")
			], "intro")
		]),
		"intro"
	)
	auto_interpreter._process(0.5)
	_check(auto_lines == ["First"], "Expected timed auto-advance to wait for its duration.")
	auto_interpreter._process(0.5)
	_check(auto_lines == ["First", "Second"], "Expected timed auto-advance to resume automatically.")
	auto_interpreter.free()

	var missing_switch = InterpreterScript.new()
	var switch_errors: Array[String] = []
	var finished: Array[String] = []
	missing_switch.execution_error.connect(func(message: String) -> void:
		switch_errors.append(message)
	)
	missing_switch.dialogue_finished.connect(func(identifier: String) -> void:
		finished.append(identifier)
	)
	missing_switch.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([GDCBytecodeSwitchInstruction.new("missing")], "intro")
		]),
		"intro"
	)
	_check(switch_errors.size() == 1 and switch_errors[0].contains("was not found"), "Expected unresolved switch targets to emit execution errors.")
	_check(finished == ["intro"], "Expected unresolved switch targets to stop and finish the dialogue.")
	missing_switch.free()

	var stop_interpreter = InterpreterScript.new()
	var stopped: Array[String] = []
	var stopped_finished: Array[String] = []
	stop_interpreter.dialogue_stopped.connect(func(identifier: String) -> void:
		stopped.append(identifier)
	)
	stop_interpreter.dialogue_finished.connect(func(identifier: String) -> void:
		stopped_finished.append(identifier)
	)
	stop_interpreter.start(
		GDCBytecodeFile.new(GDCBytecodeVersion.CURRENT, "Player", [
			GDCBytecodeDialogue.new([GDCBytecodeSayInstruction.new("Waiting")], "intro")
		]),
		"intro"
	)
	stop_interpreter.stop()
	stop_interpreter.stop()
	_check(stopped == ["intro"] and stopped_finished == ["intro"], "Expected Stop to emit stopped and finished exactly once.")
	stop_interpreter.free()


func _test_editor_plugin_script_is_available() -> void:
	_check(EditorPluginScript != null, "Expected the GDC editor plugin script to preload.")



func _test_semver_and_package_versions() -> void:
	var parsed := SemVer.try_parse("2.0.0-rc.1+build.7")
	_check(parsed.success, "Expected valid SemVer to parse.")
	if parsed.success:
		_check(str(parsed.value) == "2.0.0-rc.1+build.7", "Expected SemVer prerelease and build metadata to round-trip.")
	_check(not SemVer.try_parse("01.0.0").success, "Expected leading zeroes in core SemVer numbers to be rejected.")
	_check(not SemVer.try_parse("1.0.0-01").success, "Expected leading zeroes in numeric prerelease identifiers to be rejected.")
	_check(not SemVer.try_parse("1.0.0+").success, "Expected empty build metadata to be rejected.")

	var release := SemVer.new(2, 0, 0)
	var release_candidate := SemVer.new(2, 0, 0, "rc.1")
	_check(release_candidate.compare_to(release) < 0, "Expected prerelease versions to precede the final release.")
	_check(SemVer.new(2, 0, 0, "1").compare_to(SemVer.new(2, 0, 0, "alpha")) < 0, "Expected numeric prerelease identifiers to precede nonnumeric identifiers.")
	_check(SemVer.new(2, 0, 0, "alpha.2").compare_to(SemVer.new(2, 0, 0, "alpha.10")) < 0, "Expected numeric prerelease identifiers to compare numerically.")
	_check(SemVer.new(2, 0, 0, "", "build.1").compare_to(SemVer.new(2, 0, 0)) == 0, "Expected build metadata not to affect SemVer precedence.")

	var version := GDCVersion.new()
	_check(str(version) == "2.0.0-dev", "Expected the Native package development version.")
	_check(GDCLanguageVersion.current.equals(SemVer.new(2, 0, 0)), "Expected current language version to be independent from package version.")


func _test_parent_and_speaker_tokens() -> void:
	var tokens := LexerScript.new().tokenize("extends First, Second\ndialogue greeting as Narrator:")
	_check(tokens.any(func(token): return token.type == GDCToken.Type.COMMA), "Expected a comma token between parent names.")
	_check(tokens.any(func(token): return token.type == GDCToken.Type.KEYWORD and token.value == "as"), "Expected the 'as' keyword token.")
	_check(tokens.any(func(token): return token.type == GDCToken.Type.IDENTIFIER and token.value == "Narrator"), "Expected the Narrator identifier token.")


func _test_frame_suffix_tokens() -> void:
	var tokens := LexerScript.new().tokenize("wait 60f\nwait 30pf")
	var identifiers := tokens.filter(func(token): return token.type == GDCToken.Type.IDENTIFIER)
	_check(identifiers.map(func(token): return token.value) == ["f", "pf"], "Expected both frame-duration suffixes.")


func _test_indentation() -> void:
	var tokens := LexerScript.new().tokenize("dialogue intro:\n\tsay \"Hello\"\n\t\twait 1\n\tend\n")
	var indentation := tokens.filter(func(token): return token.type == GDCToken.Type.INDENT)
	var dedentation := tokens.filter(func(token): return token.type == GDCToken.Type.DEDENT)
	_check(indentation.size() == 2, "Expected nested indentation levels.")
	_check(dedentation.size() == 2, "Expected both indentation levels to close.")


func _test_parser_v2_features() -> void:
	var source := """extends First, Second
character Player

dialogue greeting as Narrator:
	say "Hello!"
	autoadvance 60f
	wait 30pf
	end
"""
	var result = ParserScript.new().parse(LexerScript.new().tokenize(source))
	_check(result.is_valid(), "Expected the v2 syntax fixture to parse: %s" % str(result.errors))
	if not result.is_valid():
		return

	_check(result.file.parents == ["First", "Second"], "Expected both parent characters.")
	if result.file.dialogues.is_empty():
		_check(false, "Expected the greeting dialogue.")
		return

	var dialogue: GDCDialogue = result.file.dialogues[0]
	_check(dialogue.speaker_override == "Narrator", "Expected the dialogue speaker override.")
	_check(dialogue.instructions.size() == 3, "Expected say, wait, and end instructions.")
	if dialogue.instructions.size() != 3:
		return

	var say: GDCSayInstruction = dialogue.instructions[0]
	_check(say.has_auto_advance, "Expected autoadvance to attach to the preceding say.")
	_check(say.auto_advance_seconds == 60.0, "Expected the autoadvance duration to be 60.")
	_check(say.auto_advance_unit == GDCWaitInstruction.Unit.FRAMES, "Expected autoadvance to use process frames.")

	var wait: GDCWaitInstruction = dialogue.instructions[1]
	_check(wait.duration == 30.0, "Expected the wait duration to be 30.")
	_check(wait.unit == GDCWaitInstruction.Unit.PHYSICS_FRAMES, "Expected wait to use physics frames.")
	_check(dialogue.instructions[2] is GDCEndInstruction, "Expected the dialogue terminator to remain in the syntax tree.")



func _test_basic_dialogue_and_attached_autoadvance() -> void:
	var source := """character Player

dialogue greeting:
	say "Hello!"
	autoadvance 1.5
	speaker Player
	wait 3f
	end
"""
	var result = _parse(source)
	_check(result.is_valid(), "Expected a basic dialogue with attached autoadvance to parse.")
	if not result.is_valid():
		return

	var dialogue: GDCDialogue = result.file.dialogues[0]
	_check(dialogue.instructions.size() == 4, "Expected say, speaker, wait, and end instructions.")
	if dialogue.instructions.size() != 4:
		return

	var say: GDCSayInstruction = dialogue.instructions[0]
	_check(say.text == "Hello!", "Expected the dialogue line text.")
	_check(say.has_auto_advance, "Expected autoadvance to attach to the preceding say.")
	_check(say.auto_advance_seconds == 1.5, "Expected unsuffixed autoadvance to use seconds.")
	_check(say.auto_advance_unit == GDCWaitInstruction.Unit.SECONDS, "Expected seconds as the default autoadvance unit.")
	_check(dialogue.instructions[1] is GDCSetSpeakerInstruction, "Expected the speaker instruction.")
	var wait: GDCWaitInstruction = dialogue.instructions[2]
	_check(wait.duration == 3.0 and wait.unit == GDCWaitInstruction.Unit.FRAMES, "Expected the process-frame wait.")
	_check(dialogue.instructions[3] is GDCEndInstruction, "Expected the dialogue terminator to remain in the syntax tree.")


func _test_autoadvance_units() -> void:
	var commands := [
		{"source": "autoadvance 1.5", "unit": GDCWaitInstruction.Unit.SECONDS, "duration": 1.5},
		{"source": "autoadvance 60f", "unit": GDCWaitInstruction.Unit.FRAMES, "duration": 60.0},
		{"source": "autoadvance 60pf", "unit": GDCWaitInstruction.Unit.PHYSICS_FRAMES, "duration": 60.0}
	]
	for command in commands:
		var source := "character Player\ndialogue greeting:\n\tsay \"Hello!\"\n\t%s\n\tend\n" % command.source
		var result = _parse(source)
		_check(result.is_valid(), "Expected autoadvance unit fixture to parse: " + command.source)
		if not result.is_valid():
			continue
		var say: GDCSayInstruction = result.file.dialogues[0].instructions[0]
		_check(say.auto_advance_unit == command.unit, "Expected autoadvance unit for " + command.source)
		_check(say.auto_advance_seconds == command.duration, "Expected autoadvance duration for " + command.source)


func _test_speaker_prefixed_say() -> void:
	var result = _parse("character Player\ndialogue greeting:\n\tspeaker Player say \"Hello!\"\n\tend\n")
	_check(result.is_valid(), "Expected speaker-prefixed say syntax to parse.")
	if not result.is_valid():
		return
	var say: GDCSayInstruction = result.file.dialogues[0].instructions[0]
	_check(say.speaker_override == "Player", "Expected the speaker-prefixed say override.")
	_check(say.text == "Hello!", "Expected the speaker-prefixed say text.")


func _test_nested_choices_and_multiple_parents() -> void:
	var source := """extends first, second
character Player
dialogue greeting as Narrator:
	choice:
		"Fight!":
			event begin_fight
		"Leave":
			say "Goodbye."
	end
"""
	var result = _parse(source)
	_check(result.is_valid(), "Expected nested choices and multiple parents to parse.")
	if not result.is_valid():
		return
	_check(result.file.parents == ["first", "second"], "Expected both parent characters.")
	var dialogue: GDCDialogue = result.file.dialogues[0]
	_check(dialogue.speaker_override == "Narrator", "Expected the dialogue-level speaker override.")
	var choice: GDCChoiceInstruction = dialogue.instructions[0]
	_check(choice.options.size() == 2, "Expected two choice options.")
	if choice.options.size() == 2:
		_check(choice.options[0].instructions[0] is GDCEventInstruction, "Expected the first option's event.")
		_check(choice.options[1].instructions[0] is GDCSayInstruction, "Expected the second option's say.")


func _test_empty_dialogue_speaker_override() -> void:
	var empty_override := _parse("character Player\ndialogue greeting as \"\":\n\tend\n")
	_check(not empty_override.is_valid(), "Expected an empty dialogue speaker override to be rejected.")

	var whitespace_override := _parse("character Player\ndialogue greeting as \"   \":\n\tend\n")
	_check(not whitespace_override.is_valid(), "Expected a whitespace-only dialogue speaker override to be rejected.")


func _test_missing_instruction_operands() -> void:
	var result := _parse("""character Player
dialogue greeting:
	say
	speaker
	wait
	event
	switch
	end
""")
	_check(not result.is_valid(), "Expected missing instruction operands to be diagnosed.")
	if result.file.dialogues.is_empty():
		_check(false, "Expected the dialogue to remain available after operand errors.")
		return
	_check(result.file.dialogues[0].instructions.size() == 1, "Expected incomplete say, speaker, wait, event, and switch instructions to be omitted.")
	if not result.file.dialogues[0].instructions.is_empty():
		_check(result.file.dialogues[0].instructions[0] is GDCEndInstruction, "Expected only the valid end instruction to remain.")

	var missing_identifier := _parse("""character Player
dialogue :
	end
dialogue valid:
	end
""")
	_check(not missing_identifier.is_valid(), "Expected a missing dialogue identifier to be diagnosed.")
	_check(missing_identifier.file.dialogues.size() == 1, "Expected the incomplete dialogue declaration to be omitted.")
	if not missing_identifier.file.dialogues.is_empty():
		_check(missing_identifier.file.dialogues[0].identifier == "valid", "Expected recovery to preserve the following valid dialogue.")


func _test_parser_operand_and_suffix_recovery() -> void:
	var malformed_parents := _parse("""extends First,
character Player
dialogue greeting:
	end
""")
	_check(not malformed_parents.is_valid(), "Expected a missing extends parent to be diagnosed.")
	_check(malformed_parents.file.parents == ["First"], "Expected missing parents not to create empty parent entries.")

	var duplicate_parents := _parse("""extends First, First
character Player
dialogue greeting:
	end
""")
	_check(not duplicate_parents.is_valid(), "Expected duplicate extends parents to be diagnosed.")
	_check(duplicate_parents.file.parents == ["First"], "Expected duplicate parents not to be added twice.")

	var missing_auto_advance := _parse("""character Player
dialogue greeting:
	say "Hello"
	autoadvance
	end
""")
	_check(not missing_auto_advance.is_valid(), "Expected a missing autoadvance duration to be diagnosed.")
	if not missing_auto_advance.file.dialogues.is_empty():
		var instructions = missing_auto_advance.file.dialogues[0].instructions
		_check(instructions.size() == 2, "Expected missing autoadvance not to create an instruction.")
		if instructions.size() == 2 and instructions[0] is GDCSayInstruction:
			_check(not instructions[0].has_auto_advance, "Expected missing autoadvance not to mutate the preceding say.")

	var unknown_wait_suffix := _parse("""character Player
dialogue greeting:
	wait 2frames
	end
""")
	_check(not unknown_wait_suffix.is_valid(), "Expected unsupported wait suffixes to be diagnosed.")
	if not unknown_wait_suffix.file.dialogues.is_empty():
		var wait_instructions = unknown_wait_suffix.file.dialogues[0].instructions
		_check(wait_instructions.size() == 2, "Expected an unsupported wait suffix not to discard the wait.")
		if not wait_instructions.is_empty() and wait_instructions[0] is GDCWaitInstruction:
			_check(wait_instructions[0].unit == GDCWaitInstruction.Unit.SECONDS, "Expected unsupported wait suffix fallback to seconds.")

	var unknown_auto_suffix := _parse("""character Player
dialogue greeting:
	say "Hello"
	autoadvance 2frames
	end
""")
	_check(not unknown_auto_suffix.is_valid(), "Expected unsupported autoadvance suffixes to be diagnosed.")
	if not unknown_auto_suffix.file.dialogues.is_empty():
		var auto_instructions = unknown_auto_suffix.file.dialogues[0].instructions
		if not auto_instructions.is_empty() and auto_instructions[0] is GDCSayInstruction:
			_check(not auto_instructions[0].has_auto_advance, "Expected unsupported autoadvance suffix not to attach.")

	var fractional_frame_wait := _parse("""character Player
dialogue greeting:
	wait 2.5f
	end
""")
	_check(not fractional_frame_wait.is_valid(), "Expected fractional frame waits to be diagnosed.")
	if not fractional_frame_wait.file.dialogues.is_empty():
		var frame_wait_instructions = fractional_frame_wait.file.dialogues[0].instructions
		_check(frame_wait_instructions.size() == 1 and frame_wait_instructions[0] is GDCEndInstruction, "Expected invalid fractional frame waits to be omitted.")

	var fractional_auto_advance := _parse("""character Player
dialogue greeting:
	say "Hello"
	autoadvance 2.5pf
	end
""")
	_check(not fractional_auto_advance.is_valid(), "Expected fractional frame autoadvance to be diagnosed.")
	if not fractional_auto_advance.file.dialogues.is_empty():
		var fractional_auto_instructions = fractional_auto_advance.file.dialogues[0].instructions
		if not fractional_auto_instructions.is_empty() and fractional_auto_instructions[0] is GDCSayInstruction:
			_check(not fractional_auto_instructions[0].has_auto_advance, "Expected invalid frame autoadvance not to attach.")

	var missing_prefixed_text := _parse("""character Player
dialogue greeting:
	speaker Narrator say
	end
""")
	_check(not missing_prefixed_text.is_valid(), "Expected missing speaker-prefixed dialogue text to be diagnosed.")
	if not missing_prefixed_text.file.dialogues.is_empty():
		var prefixed_instructions = missing_prefixed_text.file.dialogues[0].instructions
		_check(prefixed_instructions.size() == 1 and prefixed_instructions[0] is GDCEndInstruction, "Expected incomplete speaker-prefixed say to be omitted.")

	var missing_choice_indent := _parse("""character Player
dialogue greeting:
	choice:
		"Broken":
		"Continue":
			say "Hello"
	end
""")
	_check(not missing_choice_indent.is_valid(), "Expected a choice option without an indented body to be diagnosed.")
	if not missing_choice_indent.file.dialogues.is_empty():
		var choice_instructions = missing_choice_indent.file.dialogues[0].instructions
		if not choice_instructions.is_empty() and choice_instructions[0] is GDCChoiceInstruction:
			var options = choice_instructions[0].options
			_check(options.size() == 1 and options[0].text == "Continue", "Expected recovery to preserve the next correctly formed choice option.")
			if options.size() == 1:
				_check(options[0].instructions.size() == 1 and options[0].instructions[0] is GDCSayInstruction, "Expected the recovered choice option body.")


func _test_end_inside_choice_option() -> void:
	var source := """character Player
dialogue greeting:
	choice:
		"Continue":
			end
			say "Unreachable"
	end
"""
	var result = _parse(source)
	_check(result.is_valid(), "Expected end inside a choice option to parse.")
	if not result.is_valid():
		return
	var choice: GDCChoiceInstruction = result.file.dialogues[0].instructions[0]
	_check(choice.options.size() == 1, "Expected one choice option.")
	if choice.options.size() == 1:
		_check(choice.options[0].instructions.size() == 2, "Expected instructions after end to remain represented.")
		if choice.options[0].instructions.size() == 2:
			_check(choice.options[0].instructions[0] is GDCEndInstruction, "Expected end to remain inside the choice option.")
			_check(choice.options[0].instructions[1] is GDCSayInstruction, "Expected the following say instruction to remain in the syntax tree.")


func _test_parser_errors_and_recovery() -> void:
	var missing_end := _parse("character Player\ndialogue greeting:\n\tsay \"Hello\"\n")
	_check(not missing_end.is_valid(), "Expected a dialogue missing end to be rejected.")

	var duplicate_dialogue := _parse("character Player\ndialogue greeting:\n\tend\ndialogue greeting:\n\tend\n")
	_check(not duplicate_dialogue.is_valid(), "Expected duplicate dialogue identifiers to be rejected.")

	var unexpected_top_level := _parse("""character Player
unexpected_content
dialogue greeting:
	end
""")
	_check(not unexpected_top_level.is_valid(), "Expected unexpected top-level content to be diagnosed.")
	_check(unexpected_top_level.file.dialogues.size() == 1, "Expected recovery to parse the dialogue after unexpected top-level content.")
	if not unexpected_top_level.file.dialogues.is_empty():
		_check(unexpected_top_level.file.dialogues[0].identifier == "greeting", "Expected recovery to preserve the following dialogue.")



func _test_file_and_dialogue_structure() -> void:
	var dialogue_before_character := _parse("""dialogue greeting:
	end
""")
	_check(not dialogue_before_character.is_valid(), "Expected a file without a leading character declaration to be rejected.")
	_check(dialogue_before_character.file == null, "Expected an invalid file header to produce no GDCFile.")

	var missing_character_name := _parse("""character
dialogue greeting:
	end
""")
	_check(not missing_character_name.is_valid(), "Expected a missing character identifier to be rejected.")
	_check(missing_character_name.file == null, "Expected a missing character identifier to prevent file creation.")

	var unexpected_character := _parse("""character Player
character Another
dialogue greeting:
	end
""")
	_check(not unexpected_character.is_valid(), "Expected a second character declaration to be rejected.")
	_check(unexpected_character.file.dialogues.size() == 1, "Expected recovery after a second character declaration to preserve later dialogues.")
	if not unexpected_character.file.dialogues.is_empty():
		_check(unexpected_character.file.dialogues[0].identifier == "greeting", "Expected the dialogue after a second character declaration to be retained.")

	var missing_dialogue_colon := _parse("""character Player
dialogue greeting
	end
""")
	_check(not missing_dialogue_colon.is_valid(), "Expected a missing dialogue colon to be diagnosed.")
	_check(missing_dialogue_colon.file.dialogues.size() == 1, "Expected a dialogue body with a missing colon to remain represented.")
	if not missing_dialogue_colon.file.dialogues.is_empty():
		_check(missing_dialogue_colon.file.dialogues[0].instructions.size() == 1 and missing_dialogue_colon.file.dialogues[0].instructions[0] is GDCEndInstruction, "Expected the body to remain parseable after a missing dialogue colon.")

	var missing_dialogue_indent := _parse("""character Player
dialogue broken:
dialogue valid:
	end
""")
	_check(not missing_dialogue_indent.is_valid(), "Expected a missing dialogue indentation level to be diagnosed.")
	_check(missing_dialogue_indent.file.dialogues.size() == 1, "Expected recovery to skip the malformed dialogue and retain the following declaration.")
	if not missing_dialogue_indent.file.dialogues.is_empty():
		_check(missing_dialogue_indent.file.dialogues[0].identifier == "valid", "Expected the following valid dialogue to survive recovery.")

	var duplicate_end := _parse("""character Player
dialogue greeting:
	end
	end
dialogue next:
	end
""")
	_check(not duplicate_end.is_valid(), "Expected duplicate dialogue terminators to be diagnosed.")
	_check(duplicate_end.file.dialogues.size() == 2, "Expected recovery after a duplicate terminator to preserve the next dialogue.")
	if duplicate_end.file.dialogues.size() == 2:
		_check(duplicate_end.file.dialogues[0].instructions.size() == 1, "Expected only the first end terminator in the syntax tree.")
		_check(duplicate_end.file.dialogues[1].identifier == "next", "Expected the following dialogue declaration.")


func _test_malformed_choice_option_recovery() -> void:
	var source := """character Player
dialogue greeting:
	choice:
		invalid_option
		"Continue":
			say "Hello"
	end
"""
	var result = _parse(source)
	_check(not result.is_valid(), "Expected a malformed choice option to be diagnosed.")
	if result.file.dialogues.is_empty() or result.file.dialogues[0].instructions.is_empty():
		_check(false, "Expected the parser to retain the dialogue and choice after a malformed option.")
		return
	var choice: GDCChoiceInstruction = result.file.dialogues[0].instructions[0]
	_check(choice.options.size() == 1, "Expected recovery to skip the malformed option and retain the following valid option.")
	if choice.options.size() == 1:
		_check(choice.options[0].text == "Continue", "Expected the recovered option to be Continue.")
		_check(choice.options[0].instructions.size() == 1 and choice.options[0].instructions[0] is GDCSayInstruction, "Expected the recovered option's say instruction.")


func _parse(source: String) -> GDCParseResult:
	var lexer = LexerScript.new()
	var tokens = lexer.tokenize(source)
	return ParserScript.new().parse(tokens, lexer.diagnostics)


func _check(condition: bool, message: String) -> void:
	if condition:
		return

	_failures += 1
	push_error("GDC.Native test failure: " + message)
