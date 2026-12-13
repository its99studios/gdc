@tool
class_name GDCParser
extends RefCounted


var tokens: Array[GDCToken] = []
var current: int = 0

var errors: Array[String] = []
var diagnostics: Array[GDCParserDiagnostic] = []
var _dialogue_identifiers: Dictionary = {}


func parse(p_tokens: Array[GDCToken], p_lexer_diagnostics: Array[GDCLexerDiagnostic] = []) -> GDCParseResult:
	tokens = p_tokens
	current = 0

	errors.clear()
	diagnostics.clear()
	_dialogue_identifiers.clear()

	var file_token: GDCToken = _peek()
	var character := ""
	var dialogues: Array[GDCDialogue] = []
	var parents: Array[String] = []

	_skip_newlines()

	if _match_keyword("extends"):
		var first_parent := _consume_identifier("Expected at least one parent character name.")
		if not first_parent.is_empty():
			parents.append(first_parent)
		while _match(GDCToken.Type.COMMA):
			var parent_token: GDCToken = _peek()
			var parent := _consume_identifier("Expected a parent character name after ','.")
			if not parent.is_empty():
				if parent in parents:
					_error("Parent character '%s' is listed more than once." % parent, "PAR016", parent_token)
				else:
					parents.append(parent)
		_consume_line_end()
		_skip_newlines()

	if not _match_keyword("character"):
		_error("A file must begin with a character declaration.", "PAR001")
		return GDCParseResult.new(null, errors, p_lexer_diagnostics, diagnostics)

	character = _consume_identifier("Expected a character name after 'character'.")
	_consume_line_end()
	if character.is_empty():
		return GDCParseResult.new(null, errors, p_lexer_diagnostics, diagnostics)

	while not _is_at_end():
		_skip_newlines()
		if _is_at_end():
			break

		if _match(GDCToken.Type.DEDENT):
			continue

		if _check_keyword("dialogue"):
			var declaration_token := _advance()
			var identifier_token := _peek()
			var dialogue := _parse_dialogue(declaration_token)

			if not dialogue.identifier.is_empty():
				if _dialogue_identifiers.has(dialogue.identifier):
					_report_error_at(
						identifier_token,
						"Dialogue '%s' is declared more than once." % dialogue.identifier,
						"PAR003"
					)
				else:
					_dialogue_identifiers[dialogue.identifier] = true

				dialogues.append(dialogue)

		else:
			_error("Expected a dialogue declaration.", "PAR002")
			_synchronize_top_level()

	var file := GDCFile.new(
		character,
		dialogues,
		parents,
		GDCSourceLocation.new(file_token.line, file_token.column)
	)

	return GDCParseResult.new(file, errors, p_lexer_diagnostics, diagnostics)


# Parses a complete dialogue declaration.
func _parse_dialogue(declaration_token: GDCToken) -> GDCDialogue:
	var identifier := _consume_identifier("Expected a dialogue identifier.")
	if identifier.is_empty():
		_synchronize_line()
		return GDCDialogue.new()

	var speaker_override := ""
	if _match_keyword("as"):
		if _check(GDCToken.Type.STRING):
			var speaker_value := str(_advance().value)
			if speaker_value.strip_edges().is_empty():
				_error("A dialogue speaker override cannot be empty.", "PAR017", tokens[current - 1])
			else:
				speaker_override = speaker_value
		else:
			speaker_override = _consume_identifier("Expected a speaker name after 'as'.")

	_consume(
		GDCToken.Type.COLON,
		"Expected ':' after the dialogue declaration."
	)

	_consume_line_end()

	if not _match(GDCToken.Type.INDENT):
		_error("Expected an indented dialogue body.", "PAR014")
		if not _is_at_end() and not _check_keyword("dialogue") and not _check(GDCToken.Type.DEDENT):
			_synchronize_line()
		return GDCDialogue.new()

	var result := _parse_instruction_block(true, false)

	if not result.ended:
		_error(
			"Dialogue '%s' is missing its 'end' instruction." % identifier,
			"PAR004",
			declaration_token
		)

	_skip_newlines()
	while result.ended and _check_keyword("end"):
		var duplicate_end_token: GDCToken = _advance()
		_error("A dialogue can only have one 'end' instruction.", "PAR009", duplicate_end_token)
		_consume_line_end()
		_skip_newlines()

	_consume(
		GDCToken.Type.DEDENT,
		"Expected the end of the dialogue block."
	)

	return GDCDialogue.new(
		identifier,
		result.instructions,
		speaker_override,
		GDCSourceLocation.new(declaration_token.line, declaration_token.column)
	)


# Parses instructions until a DEDENT or, when allowed, 'end'.
func _parse_instruction_block(
	stop_at_end: bool,
	consume_dedent: bool
) -> Dictionary:
	var instructions: Array[GDCInstruction] = []
	var ended := false

	while not _is_at_end():
		_skip_newlines()

		if _check(GDCToken.Type.DEDENT):
			if consume_dedent:
				_advance()

			break

		if _check_keyword("end"):
			var end_token: GDCToken = _advance()
			_consume_line_end()
			var end_instruction := GDCEndInstruction.new()
			end_instruction.location = GDCSourceLocation.new(end_token.line, end_token.column)
			instructions.append(end_instruction)

			if stop_at_end:
				ended = true
				break
			continue

		if _match_keyword("say"):
			var say_instruction := _parse_say()
			if say_instruction != null:
				instructions.append(say_instruction)

		elif _match_keyword("speaker"):
			var speaker_instruction := _parse_speaker()
			if speaker_instruction != null:
				instructions.append(speaker_instruction)

		elif _match_keyword("wait"):
			var wait_instruction := _parse_wait()
			if wait_instruction != null:
				instructions.append(wait_instruction)

		elif _match_keyword("choice"):
			instructions.append(_parse_choice())

		elif _match_keyword("event"):
			var event_instruction := _parse_event()
			if event_instruction != null:
				instructions.append(event_instruction)

		elif _match_keyword("autoadvance"):
			_parse_autoadvance(instructions)
		
		elif _match_keyword("switch"):
			var switch_instruction := _parse_switch()
			if switch_instruction != null:
				instructions.append(switch_instruction)

		else:
			_error("Unexpected token '%s' in instruction block." % _peek().lexeme, "PAR010")
			_synchronize_line()

	return {
		"instructions": instructions,
		"ended": ended
	}


# Parses a say instruction.
func _parse_say() -> GDCSayInstruction:
	var command_token: GDCToken = tokens[current - 1]
	if not _check(GDCToken.Type.STRING):
		_consume_string("Expected quoted dialogue text.")
		_consume_line_end()
		return null

	var text := str(_advance().value)
	var instruction := GDCSayInstruction.new(text)
	instruction.location = GDCSourceLocation.new(command_token.line, command_token.column)

	_consume_line_end()

	return instruction


# Parses either a speaker change or a speaker-prefixed say.
func _parse_speaker() -> GDCInstruction:
	var command_token: GDCToken = tokens[current - 1]
	if not _check(GDCToken.Type.IDENTIFIER):
		_consume_identifier("Expected a speaker name.")
		_consume_line_end()
		return null

	var speaker := str(_advance().value)
	if _match_keyword("say"):
		if not _check(GDCToken.Type.STRING):
			_consume_string("Expected quoted dialogue text.")
			_consume_line_end()
			return null

		var text := str(_advance().value)
		var instruction := GDCSayInstruction.new(text, speaker)
		instruction.location = GDCSourceLocation.new(command_token.line, command_token.column)
		_consume_line_end()
		return instruction

	_consume_line_end()

	var instruction := GDCSetSpeakerInstruction.new(speaker)
	instruction.location = GDCSourceLocation.new(command_token.line, command_token.column)
	return instruction


# Parses a wait instruction.
func _parse_wait() -> GDCWaitInstruction:
	var command_token: GDCToken = tokens[current - 1]
	if not _check(GDCToken.Type.NUMBER):
		_consume_number("Expected a wait duration.")
		_consume_line_end()
		return null

	var command_token: GDCToken = tokens[current - 1]
	var duration := _consume_number("Expected a wait duration.")
	var unit := _parse_wait_unit("wait", "PAR006")
	var valid_duration := duration >= 0.0

	if not is_finite(duration) or duration < 0.0:
		_error("Expected a finite, non-negative number.", "PAR012", command_token)
		valid_duration = false
	if unit != GDCWaitInstruction.Unit.SECONDS and (duration != floor(duration) or duration > 4294967295.0):
		_error("Frame waits must be whole numbers within the uint range.", "PAR007", command_token)
		valid_duration = false

	_consume_line_end()

	if not valid_duration:
		return null

	var instruction := GDCWaitInstruction.new(duration, unit)
	instruction.location = GDCSourceLocation.new(command_token.line, command_token.column)
	return instruction


func _parse_wait_unit(command: String, diagnostic_code: String) -> GDCWaitInstruction.Unit:
	if _check(GDCToken.Type.IDENTIFIER):
		var suffix_token: GDCToken = _advance()
		var suffix := str(suffix_token.value)
		match suffix:
			"f":
				return GDCWaitInstruction.Unit.FRAMES
			"pf":
				return GDCWaitInstruction.Unit.PHYSICS_FRAMES
			_:
				_error("Supported %s suffixes are 'f' for process frames and 'pf' for physics frames." % command, diagnostic_code, suffix_token)
	return GDCWaitInstruction.Unit.SECONDS


# Parses an event instruction.
func _parse_event() -> GDCEventInstruction:
	var command_token: GDCToken = tokens[current - 1]
	if not _check(GDCToken.Type.IDENTIFIER):
		_consume_identifier("Expected an event name.")
		_consume_line_end()
		return null

	var identifier := str(_advance().value)
	_consume_line_end()
	var instruction := GDCEventInstruction.new(identifier)
	instruction.location = GDCSourceLocation.new(command_token.line, command_token.column)
	return instruction


# Attaches autoadvance to the preceding say instruction.
func _parse_autoadvance(
	instructions: Array[GDCInstruction]
) -> void:
	if not _check(GDCToken.Type.NUMBER):
		_consume_number("Expected an auto-advance duration.", "PAR014")
		_consume_line_end()
		return

	var command_token: GDCToken = tokens[current - 1]
	var duration := _consume_number("Expected an auto-advance duration.")
	var errors_before_unit := errors.size()
	var unit := _parse_wait_unit("autoadvance", "PAR018")
	var valid_duration := is_finite(duration) and duration >= 0.0 and errors.size() == errors_before_unit
	if not is_finite(duration) or duration < 0.0:
		_error("Expected a finite, non-negative number.", "PAR012", command_token)
	if unit != GDCWaitInstruction.Unit.SECONDS and (duration != floor(duration) or duration > 4294967295.0):
		_error("Frame auto-advance durations must be whole numbers within the uint range.", "PAR019", command_token)
		valid_duration = false

	if valid_duration:
		if instructions.is_empty():
			_error("'autoadvance' must follow a 'say' instruction and may only be specified once.", "PAR005", command_token)
		else:
			var previous = instructions.back()
			if previous is GDCSayInstruction:
				if previous.has_auto_advance:
					_error("'autoadvance' must follow a 'say' instruction and may only be specified once.", "PAR005", command_token)
				else:
					previous.has_auto_advance = true
					previous.auto_advance_seconds = duration
					previous.auto_advance_unit = unit
			else:
				_error("'autoadvance' must follow a 'say' instruction and may only be specified once.", "PAR005", command_token)

	_consume_line_end()


# Parses a complete choice block.

func _parse_choice() -> GDCChoiceInstruction:
	var command_token: GDCToken = tokens[current - 1]
	_consume(
		GDCToken.Type.COLON,
		"Expected ':' after 'choice'."
	)

	_consume_line_end()

	if not _check(GDCToken.Type.INDENT):
		_error("Expected an indented list of choice options.", "PAR014")
		var empty_choice := GDCChoiceInstruction.new()
		empty_choice.location = GDCSourceLocation.new(command_token.line, command_token.column)
		return empty_choice

	_advance()

	var options: Array[GDCChoiceOption] = []
	var option_identifiers: Dictionary = {}

	while not _is_at_end():
		_skip_newlines()

		if _match(GDCToken.Type.DEDENT):
			break

		if not _check(GDCToken.Type.STRING):
			_error("Expected a quoted choice option.", "PAR014")
			_synchronize_line()
			continue

		var option_token: GDCToken = _advance()
		var option_text := str(option_token.value)

		if not _match(GDCToken.Type.COLON):
			_error("Expected ':' after choice option.", "PAR014")
			_synchronize_line()
			continue

		if not _match(GDCToken.Type.NEWLINE):
			_error("Unexpected content after the instruction.", "PAR015")
			_synchronize_line()
			continue

		if not _match(GDCToken.Type.INDENT):
			_error("Expected an indented choice option body.", "PAR014")
			if _check(GDCToken.Type.NEWLINE):
				_synchronize_line()
			continue

		var result := _parse_instruction_block(false, true)

		if option_identifiers.has(option_text):
			_error(
				"Choice option '%s' is duplicated." % option_text,
				"PAR011",
				option_token
			)
		else:
			option_identifiers[option_text] = true

		options.append(
			_create_choice_option(option_text, result.instructions, option_token)
		)

	var instruction := GDCChoiceInstruction.new(options)
	instruction.location = GDCSourceLocation.new(command_token.line, command_token.column)
	return instruction

func _create_choice_option(
	option_text: String,
	instructions: Array[GDCInstruction],
	option_token: GDCToken
) -> GDCChoiceOption:
	var option := GDCChoiceOption.new(option_text, instructions)
	option.location = GDCSourceLocation.new(option_token.line, option_token.column)
	return option


# Parses a switch instruction.
func _parse_switch() -> GDCSwitchInstruction:
	var command_token: GDCToken = tokens[current - 1]
	if not _check(GDCToken.Type.IDENTIFIER):
		_consume_identifier("Expected a dialogue identifier after 'switch'.", "PAR013")
		_consume_line_end()
		return null

	var identifier := str(_advance().value)
	_consume_line_end()
	var instruction := GDCSwitchInstruction.new(identifier)
	instruction.location = GDCSourceLocation.new(command_token.line, command_token.column)
	return instruction

# Consumes an identifier.
func _consume_identifier(message: String, code: String = "PAR013") -> String:
	if _check(GDCToken.Type.IDENTIFIER):
		return str(_advance().value)

	_error(message, code)
	return ""


# Consumes a string.
func _consume_string(message: String, code: String = "PAR014") -> String:
	if _check(GDCToken.Type.STRING):
		return str(_advance().value)

	_error(message, code)
	return ""


# Consumes a number.
func _consume_number(message: String, code: String = "PAR014") -> float:
	if _check(GDCToken.Type.NUMBER):
		return float(_advance().value)

	_error(message, code)
	return 0.0


# Consumes the end of a source line.
func _consume_line_end() -> void:
	if _match(GDCToken.Type.NEWLINE):
		return

	if not _is_at_end() and not _check(GDCToken.Type.DEDENT):
		_error("Unexpected content after the instruction.", "PAR015")
		_synchronize_line()


# Consumes a token of a specific type.
func _consume(
	type: GDCToken.Type,
	message: String,
	code: String = "PAR014"
) -> GDCToken:
	if _check(type):
		return _advance()

	_error(message, code)
	return null


# Matches a keyword.
func _match_keyword(keyword: String) -> bool:
	if _check_keyword(keyword):
		_advance()
		return true

	return false


# Checks whether the current token is a keyword.
func _check_keyword(keyword: String) -> bool:
	return (
		not _is_at_end()
		and _peek().type == GDCToken.Type.KEYWORD
		and _peek().value == keyword
	)


# Matches a token type.
func _match(type: GDCToken.Type) -> bool:
	if _check(type):
		_advance()
		return true

	return false


# Checks the current token type.
func _check(type: GDCToken.Type) -> bool:
	if _is_at_end():
		return type == GDCToken.Type.EOF

	return _peek().type == type


# Advances through the token stream.
func _advance() -> GDCToken:
	if not _is_at_end():
		current += 1

	return tokens[current - 1]


# Returns the current token.
func _peek() -> GDCToken:
	return tokens[current]


# Skips blank lines.
func _skip_newlines() -> void:
	while _match(GDCToken.Type.NEWLINE):
		pass


# Checks whether the parser reached EOF.
func _is_at_end() -> bool:
	return (
		current >= tokens.size()
		or _peek().type == GDCToken.Type.EOF
	)


# Reports an error with its source location.
func _error(message: String, code: String = "PAR014", token: GDCToken = null) -> void:
	var source_token: GDCToken = token
	if source_token == null and not tokens.is_empty():
		source_token = _peek()
	var line := 1
	var column := 1
	if source_token != null:
		line = source_token.line
		column = source_token.column
	_add_diagnostic(code, message, line, column)


func _report_error_at(
	token: GDCToken,
	message: String,
	code: String = "PAR003"
) -> void:
	_add_diagnostic(code, message, token.line, token.column)


func _add_diagnostic(code: String, message: String, line: int, column: int) -> void:
	diagnostics.append(GDCParserDiagnostic.new(code, message, line, column))
	errors.append("Line %d, column %d: %s" % [line, column, message])


# Skips the remainder of the current line.
func _synchronize_line() -> void:
	while not _is_at_end():
		if _check(GDCToken.Type.NEWLINE):
			_advance()
			return

		_advance()


# Recovers when an unexpected top-level token is encountered.
func _synchronize_top_level() -> void:
	while not _is_at_end():
		if _check(GDCToken.Type.NEWLINE):
			_advance()
			return

		if _check_keyword("dialogue"):
			return

		_advance()
