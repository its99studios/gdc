@tool
class_name GDCBytecodeLowerer
extends RefCounted


var diagnostics: Array[GDCBytecodeLoweringDiagnostic] = []


func lower(file: GDCFile) -> GDCBytecodeLoweringResult:
	diagnostics.clear()
	var dialogues: Array[GDCBytecodeDialogue] = []

	for dialogue in file.dialogues:
		var instructions := _lower_instructions(dialogue.instructions)
		dialogues.append(
			GDCBytecodeDialogue.new(
				instructions,
				dialogue.identifier,
				dialogue.speaker_override
			)
		)

	return GDCBytecodeLoweringResult.new(dialogues, diagnostics)


func _lower_instructions(
	syntax_instructions: Array[GDCInstruction]
) -> Array[GDCBytecodeInstruction]:
	var instructions: Array[GDCBytecodeInstruction] = []

	for syntax in syntax_instructions:
		if syntax is GDCSayInstruction:
			instructions.append(_lower_say(syntax))
		elif syntax is GDCSetSpeakerInstruction:
			instructions.append(GDCBytecodeSetSpeakerInstruction.new(syntax.speaker))
		elif syntax is GDCWaitInstruction:
			var wait := _lower_wait(syntax)
			if wait != null:
				instructions.append(wait)
		elif syntax is GDCChoiceInstruction:
			instructions.append(_lower_choice(syntax))
		elif syntax is GDCEventInstruction:
			instructions.append(GDCBytecodeEventInstruction.new(syntax.identifier))
		elif syntax is GDCSwitchInstruction:
			instructions.append(GDCBytecodeSwitchInstruction.new(syntax.dialogue_identifier))
		elif syntax is GDCEndInstruction:
			instructions.append(GDCBytecodeEndInstruction.new())
		else:
			var script: Script = syntax.get_script()
			var type_name := script.resource_path.get_file().get_basename() if script != null else "Unknown"
			_report(
				"LWR002",
				"Syntax node '%s' cannot be lowered to bytecode." % type_name,
				GDCSourceLocation.new()
			)

	return instructions


func _lower_say(syntax: GDCSayInstruction) -> GDCBytecodeSayInstruction:
	var instruction := GDCBytecodeSayInstruction.new(
		syntax.text,
		syntax.speaker_override
	)

	if not syntax.has_auto_advance:
		return instruction

	instruction.has_auto_advance = true
	match syntax.auto_advance_unit:
		GDCWaitInstruction.Unit.SECONDS:
			var seconds := PackedFloat32Array([syntax.auto_advance_seconds])[0]
			if not is_finite(seconds):
				_report(
					"LWR003",
					"Automatic advance duration exceeds the range supported by GDCB float32 values.",
					GDCSourceLocation.new()
				)
				instruction.has_auto_advance = false
				return instruction
			instruction.auto_advance_unit = GDCBytecodeWaitInstruction.Unit.SECONDS
			instruction.auto_advance_seconds = seconds
		GDCWaitInstruction.Unit.FRAMES:
			instruction.auto_advance_unit = GDCBytecodeWaitInstruction.Unit.FRAMES
			instruction.auto_advance_frames = int(syntax.auto_advance_seconds)
		GDCWaitInstruction.Unit.PHYSICS_FRAMES:
			instruction.auto_advance_unit = GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES
			instruction.auto_advance_frames = int(syntax.auto_advance_seconds)
		_:
			_report(
				"LWR003",
				"Automatic advance unit is not supported.",
				GDCSourceLocation.new()
			)
			instruction.has_auto_advance = false

	return instruction


func _lower_wait(syntax: GDCWaitInstruction) -> GDCBytecodeWaitInstruction:
	match syntax.unit:
		GDCWaitInstruction.Unit.SECONDS:
			var seconds := PackedFloat32Array([syntax.duration])[0]
			if not is_finite(seconds):
				_report(
					"LWR004",
					"Wait duration exceeds the range supported by GDCB float32 values.",
					GDCSourceLocation.new()
				)
				return null
			return GDCBytecodeWaitInstruction.new(
				GDCBytecodeWaitInstruction.Unit.SECONDS,
				seconds
			)
		GDCWaitInstruction.Unit.FRAMES:
			return GDCBytecodeWaitInstruction.new(
				GDCBytecodeWaitInstruction.Unit.FRAMES,
				0.0,
				int(syntax.duration)
			)
		GDCWaitInstruction.Unit.PHYSICS_FRAMES:
			return GDCBytecodeWaitInstruction.new(
				GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES,
				0.0,
				int(syntax.duration)
			)
		_:
			_report(
				"LWR005",
				"Wait unit is not supported.",
				GDCSourceLocation.new()
			)
			return null


func _lower_choice(syntax: GDCChoiceInstruction) -> GDCBytecodeChoiceInstruction:
	var options: Array[GDCBytecodeChoiceOption] = []

	for option in syntax.options:
		options.append(
			GDCBytecodeChoiceOption.new(
				option.text,
				_lower_instructions(option.instructions)
			)
		)

	return GDCBytecodeChoiceInstruction.new(options)


func _report(code: String, message: String, location: GDCSourceLocation) -> void:
	diagnostics.append(GDCBytecodeLoweringDiagnostic.new(code, message, location))
