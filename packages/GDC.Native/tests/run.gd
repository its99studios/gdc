extends SceneTree


const LexerScript = preload("res://Language/GDCLexer.gd")
const ParserScript = preload("res://Language/GDCParser.gd")

func _initialize() -> void:
	_test_keywords()
	_test_parent_and_speaker_tokens()
	_test_frame_suffix_tokens()
	_test_indentation()
	_test_parser_v2_features()
	print("GDC.Native language front-end tests passed.")
	quit(0)

func _test_keywords() -> void:
	var tokens := LexerScript.new().tokenize("extends as character dialogue say wait")
	var keywords := tokens.filter(func(token): return token.type == GDCToken.Type.KEYWORD)
	assert(keywords.size() == 6)
	assert(keywords[0].value == "extends")
	assert(keywords[1].value == "as")

func _test_parent_and_speaker_tokens() -> void:
	var tokens := GDCLexer.new().tokenize("extends First, Second\ndialogue greeting as Narrator:")
	assert(tokens.any(func(token): return token.type == GDCToken.Type.COMMA))
	assert(tokens.any(func(token): return token.type == GDCToken.Type.KEYWORD and token.value == "as"))
	assert(tokens.any(func(token): return token.type == GDCToken.Type.IDENTIFIER and token.value == "Narrator"))

func _test_frame_suffix_tokens() -> void:
	var tokens := GDCLexer.new().tokenize("wait 60f\nwait 30pf")
	var identifiers := tokens.filter(func(token): return token.type == GDCToken.Type.IDENTIFIER)
	assert(identifiers.map(func(token): return token.value) == ["f", "pf"])

func _test_indentation() -> void:
	var tokens := GDCLexer.new().tokenize("dialogue intro:\n\tsay \"Hello\"\n")
	assert(tokens.any(func(token): return token.type == GDCToken.Type.INDENT))
	assert(tokens.any(func(token): return token.type == GDCToken.Type.DEDENT))

func _test_parser_v2_features() -> void:
	var source := """extends First, Second
character Player

dialogue greeting as Narrator:
	say "Hello!"
	autoadvance 60f
	wait 30pf
	end
"""
	var result := ParserScript.new().parse(GDCLexer.new().tokenize(source))
	assert(result.is_valid(), str(result.errors))
	assert(result.file.parents == ["First", "Second"])
	var dialogue: GDCDialogue = result.file.dialogues[0]
	assert(dialogue.speaker_override == "Narrator")
	assert(dialogue.instructions.size() == 3)
	var say: GDCSayInstruction = dialogue.instructions[0]
	assert(say.has_auto_advance)
	assert(say.auto_advance_seconds == 60.0)
	assert(say.auto_advance_unit == GDCWaitInstruction.Unit.FRAMES)
	var wait: GDCWaitInstruction = dialogue.instructions[1]
	assert(wait.duration == 30.0)
	assert(wait.unit == GDCWaitInstruction.Unit.PHYSICS_FRAMES)
