extends SceneTree


const LexerScript = preload("res://Language/GDCLexer.gd")
const ParserScript = preload("res://Language/GDCParser.gd")

var _failures: int = 0


func _initialize() -> void:
	_test_keywords()
	_test_identifiers_and_positions()
	_test_numbers()
	_test_strings()
	_test_comments_and_line_endings()
	_test_parent_and_speaker_tokens()
	_test_frame_suffix_tokens()
	_test_indentation()
	_test_parser_v2_features()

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
	_check(dialogue.instructions.size() == 2, "Expected say and wait instructions.")
	if dialogue.instructions.size() != 2:
		return

	var say: GDCSayInstruction = dialogue.instructions[0]
	_check(say.has_auto_advance, "Expected autoadvance to attach to the preceding say.")
	_check(say.auto_advance_seconds == 60.0, "Expected the autoadvance duration to be 60.")
	_check(say.auto_advance_unit == GDCWaitInstruction.Unit.FRAMES, "Expected autoadvance to use process frames.")

	var wait: GDCWaitInstruction = dialogue.instructions[1]
	_check(wait.duration == 30.0, "Expected the wait duration to be 30.")
	_check(wait.unit == GDCWaitInstruction.Unit.PHYSICS_FRAMES, "Expected wait to use physics frames.")


func _check(condition: bool, message: String) -> void:
	if condition:
		return

	_failures += 1
	push_error("GDC.Native test failure: " + message)
