@tool
class_name GDCProjectValidator
extends RefCounted


var diagnostics: Array[GDCProjectValidationDiagnostic] = []


func validate(files: Array[GDCBytecodeFile]) -> GDCProjectValidationResult:
	diagnostics.clear()
	var characters: Dictionary = {}

	for file in files:
		if file == null:
			continue
		if characters.has(file.character_name):
			_report(
				"PRJ001",
				"Character name '%s' is used by more than one file." % file.character_name,
				file.character_name
			)
		else:
			characters[file.character_name] = file

	for character_name in characters:
		var file: GDCBytecodeFile = characters[character_name]
		var dialogue_identifiers: Dictionary = {}
		for dialogue in file.dialogues:
			if dialogue.identifier.strip_edges().is_empty():
				_report(
					"PRJ002",
					"Character '%s' contains a dialogue with no identifier." % character_name,
					character_name
				)
				continue
			if dialogue_identifiers.has(dialogue.identifier):
				_report(
					"PRJ003",
					"Dialogue '%s' is declared more than once for character '%s'." % [dialogue.identifier, character_name],
					character_name,
					dialogue.identifier
				)
			else:
				dialogue_identifiers[dialogue.identifier] = true

		for parent in file.parents:
			if not characters.has(parent):
				_report(
					"PRJ004",
					"Character '%s' extends missing parent character '%s'." % [character_name, parent],
					character_name
				)

	_validate_inheritance_cycles(characters)
	_validate_switch_targets(characters)
	return GDCProjectValidationResult.new(diagnostics)


func _validate_inheritance_cycles(characters: Dictionary) -> void:
	var states: Dictionary = {}
	var path: Array[String] = []
	for character_name in characters:
		_visit_inheritance(character_name, characters, states, path)


func _visit_inheritance(
	character_name: String,
	characters: Dictionary,
	states: Dictionary,
	path: Array[String]
) -> void:
	if states.has(character_name):
		if states[character_name] == 2:
			return
		if states[character_name] == 1:
			var cycle_start := path.find(character_name)
			var cycle: Array[String] = []
			for index in range(cycle_start, path.size()):
				cycle.append(path[index])
			cycle.append(character_name)
			_report(
				"PRJ005",
				"Character inheritance cycle: %s." % " -> ".join(PackedStringArray(cycle)),
				character_name
			)
			return

	states[character_name] = 1
	path.append(character_name)
	var file: GDCBytecodeFile = characters[character_name]
	for parent in file.parents:
		if characters.has(parent):
			_visit_inheritance(parent, characters, states, path)
	path.pop_back()
	states[character_name] = 2


func _validate_switch_targets(characters: Dictionary) -> void:
	var files: Array[GDCBytecodeFile] = []
	for character_name in characters:
		files.append(characters[character_name])
	var resolver := GDCProjectDialogueResolver.new(files)

	var dialogue_identifiers: Dictionary = {}
	for file in files:
		for dialogue in file.dialogues:
			if not dialogue.identifier.strip_edges().is_empty():
				dialogue_identifiers[dialogue.identifier] = true

	for character_name in characters:
		for dialogue_identifier in dialogue_identifiers:
			var resolved := resolver.resolve(character_name, dialogue_identifier)
			if resolved == null:
				continue
			for switch_instruction in _get_switch_instructions(resolved.dialogue.instructions):
				if resolver.resolve(character_name, switch_instruction.dialogue_identifier) == null:
					_report(
						"PRJ006",
						"Switch target dialogue '%s' cannot be resolved for character '%s'." % [switch_instruction.dialogue_identifier, character_name],
						character_name,
						dialogue_identifier
					)


func _get_switch_instructions(
	instructions: Array[GDCBytecodeInstruction]
) -> Array[GDCBytecodeSwitchInstruction]:
	var switches: Array[GDCBytecodeSwitchInstruction] = []
	for instruction in instructions:
		if instruction is GDCBytecodeSwitchInstruction:
			switches.append(instruction)
		elif instruction is GDCBytecodeChoiceInstruction:
			for option in instruction.options:
				switches.append_array(_get_switch_instructions(option.instructions))
	return switches


func _report(
	code: String,
	message: String,
	character_name: String,
	dialogue_identifier: String = ""
) -> void:
	diagnostics.append(
		GDCProjectValidationDiagnostic.new(
			code,
			message,
			character_name,
			dialogue_identifier
		)
	)
