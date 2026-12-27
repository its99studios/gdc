@tool
class_name GDCInterpreter
extends Node


signal dialogue_started(identifier: String)
signal dialogue_line_requested(text: String, speaker: String, auto_advance: bool, auto_advance_seconds: float)
signal choice_requested(options: Array)
signal event_requested(identifier: String)
signal dialogue_finished(identifier: String)
signal dialogue_stopped(identifier: String)
signal dialogue_already_running(attempted_identifier: String)
signal execution_error(message: String)
signal execution_warning(message: String)


var last_error: String = ""


var _state: GDCExecutionState = GDCExecutionState.new()
var _context: GDCContext = GDCContext.new()
var _file: GDCBytecodeFile
var _advance_input: String = ""
var _is_paused: bool = false
var _status_before_pause: GDCExecutionStatus.Status = GDCExecutionStatus.Status.STOPPED
var _remaining_pause_seconds: float = 0.0
var _timer_unit: GDCBytecodeWaitInstruction.Unit = GDCBytecodeWaitInstruction.Unit.SECONDS
var _remaining_timer_seconds: float = 0.0
var _remaining_timer_frames: int = 0


func pause(duration: float = 0.0) -> void:
	if _state.status == GDCExecutionStatus.Status.STOPPED or _is_paused:
		return
	if not is_finite(duration) or duration < 0.0:
		_record_error("Pause duration must be finite and nonnegative.")
		return

	_status_before_pause = _state.status
	_remaining_pause_seconds = duration
	_is_paused = true
	_state.status = GDCExecutionStatus.Status.PAUSED


func resume() -> void:
	if not _is_paused:
		return

	_is_paused = false
	_remaining_pause_seconds = 0.0
	_state.status = _status_before_pause
	if _state.status == GDCExecutionStatus.Status.RUNNING:
		_process_instructions()


func set_advance_input(input: String) -> void:
	if input.strip_edges().is_empty():
		_advance_input = ""
		return
	if not InputMap.has_action(input):
		_record_error("Input action '%s' does not exist in the Input Map." % input)
		return
	_advance_input = input


func _process(delta: float) -> void:
	if _is_paused:
		if _remaining_pause_seconds > 0.0:
			_remaining_pause_seconds -= delta
			if _remaining_pause_seconds <= 0.0:
				resume()
		return

	if _state.status == GDCExecutionStatus.Status.WAITING_FOR_TIMER:
		match _timer_unit:
			GDCBytecodeWaitInstruction.Unit.SECONDS:
				_remaining_timer_seconds -= delta
				if _remaining_timer_seconds <= 0.0:
					_complete_timer()
			GDCBytecodeWaitInstruction.Unit.FRAMES:
				if _remaining_timer_frames > 0:
					_remaining_timer_frames -= 1
				if _remaining_timer_frames == 0:
					_complete_timer()

	if (
		_state.status == GDCExecutionStatus.Status.WAITING_FOR_INPUT
		and not _advance_input.is_empty()
		and Input.is_action_just_pressed(_advance_input)
	):
		_advance()


func _physics_process(_delta: float) -> void:
	if (
		_is_paused
		or _state.status != GDCExecutionStatus.Status.WAITING_FOR_TIMER
		or _timer_unit != GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES
	):
		return

	if _remaining_timer_frames > 0:
		_remaining_timer_frames -= 1
	if _remaining_timer_frames == 0:
		_complete_timer()


func stop() -> void:
	if _state.status == GDCExecutionStatus.Status.STOPPED:
		return

	var identifier := _state.current_dialogue.identifier if _state.current_dialogue != null else ""
	_clear_execution()
	_state.status = GDCExecutionStatus.Status.STOPPED
	dialogue_stopped.emit(identifier)
	dialogue_finished.emit(identifier)


func advance() -> void:
	_advance()


func select_choice(index: int) -> void:
	if _state.status != GDCExecutionStatus.Status.WAITING_FOR_CHOICE:
		_record_warning("Cannot select a choice because the interpreter is not waiting for one.")
		return
	if index < 0 or index >= _state.available_choices.size():
		_record_error("Choice index '%d' is outside the available range." % index)
		return

	var selected_choice := _state.available_choices[index]
	_state.available_choices.clear()
	_state.status = GDCExecutionStatus.Status.RUNNING
	_state.push_frame(GDCExecutionFrame.new(selected_choice.instructions))
	_process_instructions()


func start(file: GDCBytecodeFile, dialogue: String) -> void:
	if _state.status != GDCExecutionStatus.Status.STOPPED:
		dialogue_already_running.emit(dialogue)
		return
	if file == null:
		_record_error("Cannot start a dialogue with a null bytecode file.")
		return
	if dialogue.strip_edges().is_empty():
		_record_error("Cannot start a dialogue with an empty identifier.")
		return

	var selected_dialogue: GDCBytecodeDialogue
	for candidate in file.dialogues:
		if candidate.identifier == dialogue:
			selected_dialogue = candidate
			break

	if selected_dialogue == null:
		_record_error("Dialogue '%s' was not found in bytecode file for '%s'." % [dialogue, file.character_name])
		return

	last_error = ""
	_remaining_timer_seconds = 0.0
	_remaining_timer_frames = 0
	_remaining_pause_seconds = 0.0
	_is_paused = false

	_file = file
	_state = GDCExecutionState.new()
	_state.current_dialogue = selected_dialogue
	_state.current_speaker = (
		selected_dialogue.speaker_override
		if not selected_dialogue.speaker_override.strip_edges().is_empty()
		else file.character_name
	)
	_state.status = GDCExecutionStatus.Status.RUNNING
	_context = GDCContext.new(file.character_name, selected_dialogue.identifier)
	_state.push_frame(GDCExecutionFrame.new(selected_dialogue.instructions))

	dialogue_started.emit(selected_dialogue.identifier)
	_process_instructions()


func _advance() -> void:
	if _state.status != GDCExecutionStatus.Status.WAITING_FOR_INPUT:
		return
	_state.status = GDCExecutionStatus.Status.RUNNING
	_process_instructions()


func _process_instructions() -> void:
	while _state.status == GDCExecutionStatus.Status.RUNNING:
		var frame := _state.get_current_frame()
		if frame == null or frame.is_finished:
			_state.pop_frame()
			if _state.is_finished:
				_finish_dialogue()
			continue

		var instruction := frame.get_next_instruction()
		if instruction != null:
			_execute_instruction(instruction)


func _execute_instruction(instruction: GDCBytecodeInstruction) -> void:
	if instruction is GDCBytecodeSayInstruction:
		var say: GDCBytecodeSayInstruction = instruction
		var speaker := say.speaker_override if not say.speaker_override.is_empty() else _state.current_speaker
		var auto_advance_seconds := (
			say.auto_advance_seconds
			if say.has_auto_advance and say.auto_advance_unit == GDCBytecodeWaitInstruction.Unit.SECONDS
			else 0.0
		)
		dialogue_line_requested.emit(
			say.text,
			speaker,
			say.has_auto_advance,
			auto_advance_seconds
		)
		if say.has_auto_advance:
			_begin_timer(say.auto_advance_unit, say.auto_advance_seconds, say.auto_advance_frames)
		else:
			_state.status = GDCExecutionStatus.Status.WAITING_FOR_INPUT
	elif instruction is GDCBytecodeWaitInstruction:
		var wait: GDCBytecodeWaitInstruction = instruction
		_begin_timer(wait.unit, wait.seconds, wait.frames)
	elif instruction is GDCBytecodeSwitchInstruction:
		_execute_switch(instruction)
	elif instruction is GDCBytecodeSetSpeakerInstruction:
		_state.current_speaker = instruction.speaker
	elif instruction is GDCBytecodeChoiceInstruction:
		var choice: GDCBytecodeChoiceInstruction = instruction
		_state.available_choices = choice.options.duplicate()
		_state.status = GDCExecutionStatus.Status.WAITING_FOR_CHOICE
		var option_texts: Array[String] = []
		for option in choice.options:
			option_texts.append(option.text)
		choice_requested.emit(option_texts)
	elif instruction is GDCBytecodeEventInstruction:
		event_requested.emit(instruction.identifier)
	elif instruction is GDCBytecodeEndInstruction:
		_finish_dialogue()
	else:
		_record_error("Unsupported instruction type: %s." % instruction.get_script().resource_path.get_file().get_basename())
		stop_with_error()


func _execute_switch(switch_instruction: GDCBytecodeSwitchInstruction) -> void:
	var target_dialogue: GDCBytecodeDialogue
	if _file != null:
		for candidate in _file.dialogues:
			if candidate.identifier == switch_instruction.dialogue_identifier:
				target_dialogue = candidate
				break

	if target_dialogue == null:
		_record_error(
			"Dialogue '%s' was not found in bytecode file for '%s'."
			% [switch_instruction.dialogue_identifier, _file.character_name if _file != null else ""]
		)
		stop_with_error()
		return

	_state.execution_stack.clear()
	_state.available_choices.clear()
	_state.current_dialogue = target_dialogue
	_state.current_speaker = (
		target_dialogue.speaker_override
		if not target_dialogue.speaker_override.strip_edges().is_empty()
		else _file.character_name
	)
	_context.dialogue_id = target_dialogue.identifier
	_remaining_timer_seconds = 0.0
	_remaining_timer_frames = 0
	_state.push_frame(GDCExecutionFrame.new(target_dialogue.instructions))


func _begin_timer(
	unit: GDCBytecodeWaitInstruction.Unit,
	seconds: float,
	frames: int
) -> void:
	_timer_unit = unit
	_remaining_timer_seconds = seconds
	_remaining_timer_frames = frames
	_state.status = GDCExecutionStatus.Status.WAITING_FOR_TIMER

	if (
		(unit == GDCBytecodeWaitInstruction.Unit.SECONDS and seconds <= 0.0)
		or (unit != GDCBytecodeWaitInstruction.Unit.SECONDS and frames == 0)
	):
		_complete_timer()


func _complete_timer() -> void:
	if _state.status != GDCExecutionStatus.Status.WAITING_FOR_TIMER:
		return
	_remaining_timer_seconds = 0.0
	_remaining_timer_frames = 0
	_state.status = GDCExecutionStatus.Status.RUNNING
	_process_instructions()


func _finish_dialogue() -> void:
	var identifier := _state.current_dialogue.identifier if _state.current_dialogue != null else ""
	_clear_execution()
	_state.status = GDCExecutionStatus.Status.STOPPED
	dialogue_finished.emit(identifier)


func _clear_execution() -> void:
	_state.execution_stack.clear()
	_state.available_choices.clear()
	_is_paused = false
	_remaining_pause_seconds = 0.0
	_remaining_timer_seconds = 0.0
	_remaining_timer_frames = 0


func _record_error(message: String) -> void:
	last_error = message
	push_error(message)
	execution_error.emit(message)


func _record_warning(message: String) -> void:
	push_warning(message)
	execution_warning.emit(message)


func stop_with_error() -> String:
	var error := last_error
	if _state.status == GDCExecutionStatus.Status.STOPPED:
		return error

	var identifier := _state.current_dialogue.identifier if _state.current_dialogue != null else ""
	_clear_execution()
	_state.status = GDCExecutionStatus.Status.STOPPED
	dialogue_finished.emit(identifier)
	return error
