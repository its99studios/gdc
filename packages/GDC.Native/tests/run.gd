extends SceneTree

func _initialize() -> void:
	_test_keywords()
	_test_parent_and_speaker_tokens()
	_test_frame_suffix_tokens()
	_test_indentation()
	print("GDC.Native lexer tests passed.")
	quit(0)

func _test_keywords() -> void:
	var tokens := GDCLexer.new().tokenize("extends as character dialogue say wait")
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
