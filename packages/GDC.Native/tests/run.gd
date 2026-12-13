extends SceneTree


const LexerScript = preload("res://Language/GDCLexer.gd")
const ParserScript = preload("res://Language/GDCParser.gd")

var _failures: int = 0


func _initialize() -> void:
	_test_keywords()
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
	var tokens := LexerScript.new().tokenize("extends as character dialogue say wait")
	var keywords := tokens.filter(func(token): return token.type == GDCToken.Type.KEYWORD)
	_check(keywords.size() == 6, "Expected six language keywords.")
	_check(keywords.size() >= 2 and keywords[0].value == "extends", "Expected 'extends' as the first keyword.")
	_check(keywords.size() >= 2 and keywords[1].value == "as", "Expected 'as' as the second keyword.")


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
	var tokens := LexerScript.new().tokenize("dialogue intro:\n\tsay \"Hello\"\n")
	_check(tokens.any(func(token): return token.type == GDCToken.Type.INDENT), "Expected an INDENT token.")
	_check(tokens.any(func(token): return token.type == GDCToken.Type.DEDENT), "Expected a DEDENT token.")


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
