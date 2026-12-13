@tool
class_name GDCBytecodeInstructionWriter
extends RefCounted


func write(
	instruction: GDCBytecodeInstruction,
	string_table: GDCBytecodeStringTable
) -> PackedByteArray:
	var data := PackedByteArray()

	if instruction is GDCBytecodeEndInstruction:
		data.append(GDCBytecodeOpcode.END)
	elif instruction is GDCBytecodeSayInstruction:
		_write_say(data, instruction, string_table)
	elif instruction is GDCBytecodeSetSpeakerInstruction:
		data.append(GDCBytecodeOpcode.SET_SPEAKER)
		data.append_array(GDCLEB128.encode_unsigned(
			string_table.add(GDCBytecodeStringTable.CHARACTER_NAME, instruction.speaker)
		))
	elif instruction is GDCBytecodeWaitInstruction:
		_write_wait(data, instruction)
	elif instruction is GDCBytecodeChoiceInstruction:
		_write_choice(data, instruction, string_table)
	elif instruction is GDCBytecodeEventInstruction:
		data.append(GDCBytecodeOpcode.EVENT)
		data.append_array(GDCLEB128.encode_unsigned(
			string_table.add(GDCBytecodeStringTable.EVENT_NAME, instruction.identifier)
		))
	elif instruction is GDCBytecodeSwitchInstruction:
		data.append(GDCBytecodeOpcode.SWITCH)
		data.append_array(GDCLEB128.encode_unsigned(
			string_table.add(GDCBytecodeStringTable.DIALOGUE_IDENTIFIER, instruction.dialogue_identifier)
		))

	return data


func _write_say(
	data: PackedByteArray,
	instruction: GDCBytecodeSayInstruction,
	string_table: GDCBytecodeStringTable
) -> void:
	var text_index := string_table.add(
		GDCBytecodeStringTable.DIALOGUE_TEXT,
		instruction.text
	)
	var has_speaker := not instruction.speaker_override.is_empty()
	var speaker_index := -1
	if has_speaker:
		speaker_index = string_table.add(
			GDCBytecodeStringTable.CHARACTER_NAME,
			instruction.speaker_override
		)

	var flags := 0
	if instruction.has_auto_advance:
		flags |= 1
		flags |= instruction.auto_advance_unit << 2
	if has_speaker:
		flags |= 1 << 1

	data.append(GDCBytecodeOpcode.SAY)
	data.append_array(GDCLEB128.encode_unsigned(text_index))
	data.append(flags)

	if has_speaker:
		data.append_array(GDCLEB128.encode_unsigned(speaker_index))

	if instruction.has_auto_advance:
		match instruction.auto_advance_unit:
			GDCBytecodeWaitInstruction.Unit.SECONDS:
				_append_float32(data, instruction.auto_advance_seconds)
			GDCBytecodeWaitInstruction.Unit.FRAMES, GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES:
				_append_u32(data, instruction.auto_advance_frames)


func _write_wait(
	data: PackedByteArray,
	instruction: GDCBytecodeWaitInstruction
) -> void:
	data.append(GDCBytecodeOpcode.WAIT)
	data.append(instruction.unit)

	match instruction.unit:
		GDCBytecodeWaitInstruction.Unit.SECONDS:
			_append_float32(data, instruction.seconds)
		GDCBytecodeWaitInstruction.Unit.FRAMES, GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES:
			_append_u32(data, instruction.frames)


func _write_choice(
	data: PackedByteArray,
	instruction: GDCBytecodeChoiceInstruction,
	string_table: GDCBytecodeStringTable
) -> void:
	data.append(GDCBytecodeOpcode.CHOICE)
	data.append_array(GDCLEB128.encode_unsigned(instruction.options.size()))

	for option in instruction.options:
		var text_index := string_table.add(
			GDCBytecodeStringTable.DIALOGUE_TEXT,
			option.text
		)
		data.append_array(GDCLEB128.encode_unsigned(text_index))
		data.append_array(GDCLEB128.encode_unsigned(option.instructions.size()))

		for nested_instruction in option.instructions:
			data.append_array(write(nested_instruction, string_table))


func _append_u32(data: PackedByteArray, value: int) -> void:
	var offset := data.size()
	data.resize(offset + 4)
	data.encode_u32(offset, value)


func _append_float32(data: PackedByteArray, value: float) -> void:
	var offset := data.size()
	data.resize(offset + 4)
	data.encode_float(offset, value)
