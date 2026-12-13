using Godot;
using GDC.Mono.Bytecode;

namespace GDC.Mono.Runtime;

public partial class GDCInterpreter : Node
{
    private GDCExecutionState _state = new();
    private GDCContext _context = new();
    private GDCBytecodeFile? _file;
    private string _advanceInput = string.Empty;
    private bool _isPaused;
    private GDCExecutionStatus _statusBeforePause;
    private double _remainingPauseSeconds;
    private GDCWaitUnit _timerUnit;
    private double _remainingTimerSeconds;
    private uint _remainingTimerFrames;

    public string? lastError { get; private set; }

    [Signal]
    public delegate void DialogueStartedEventHandler(string identifier);

    [Signal]
    public delegate void DialogueLineRequestedEventHandler(
        string text,
        string speaker,
        bool autoAdvance,
        double autoAdvanceSeconds);

    [Signal]
    public delegate void ChoiceRequestedEventHandler(Godot.Collections.Array<string> options);

    [Signal]
    public delegate void EventRequestedEventHandler(string identifier);

    [Signal]
    public delegate void DialogueFinishedEventHandler(string identifier);

    [Signal]
    public delegate void DialogueStoppedEventHandler(string identifier);

    [Signal]
    public delegate void DialogueAlreadyRunningEventHandler(string attemptedIdentifier);

    [Signal]
    public delegate void ExecutionErrorEventHandler(string message);

    [Signal]
    public delegate void ExecutionWarningEventHandler(string message);

    public void Pause(double duration = 0)
    {
        if (_state.status == GDCExecutionStatus.Stopped || _isPaused)
            return;

        if (!double.IsFinite(duration) || duration < 0)
            throw new ArgumentOutOfRangeException(nameof(duration), "Pause duration must be finite and nonnegative.");

        _statusBeforePause = _state.status;
        _remainingPauseSeconds = duration;
        _isPaused = true;
        _state.status = GDCExecutionStatus.Paused;
    }

    public void Resume()
    {
        if (!_isPaused)
            return;

        _isPaused = false;
        _remainingPauseSeconds = 0;
        _state.status = _statusBeforePause;

        if (_state.status == GDCExecutionStatus.Running)
            ProcessInstructions();
    }

    public void SetAdvanceInput(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (string.IsNullOrWhiteSpace(input))
        {
            _advanceInput = string.Empty;
            return;
        }

        if (!InputMap.HasAction(input))
        {
            RecordError($"Input action '{input}' does not exist in the Input Map.");
            return;
        }

        _advanceInput = input;
    }

    public override void _Process(double delta)
    {
        if (_isPaused)
        {
            if (_remainingPauseSeconds > 0)
            {
                _remainingPauseSeconds -= delta;
                if (_remainingPauseSeconds <= 0)
                    Resume();
            }
            return;
        }

        if (_timerUnit == GDCWaitUnit.Seconds && _state.status == GDCExecutionStatus.WaitingForTimer)
        {
            _remainingTimerSeconds -= delta;

            if (_remainingTimerSeconds <= 0)
                CompleteTimer();
        }
        else if (_timerUnit == GDCWaitUnit.Frames && _state.status == GDCExecutionStatus.WaitingForTimer)
        {
            if (_remainingTimerFrames > 0)
                _remainingTimerFrames--;

            if (_remainingTimerFrames == 0)
                CompleteTimer();
        }

        if (_state.status == GDCExecutionStatus.WaitingForInput &&
            !string.IsNullOrEmpty(_advanceInput) &&
            Input.IsActionJustPressed(_advanceInput))
        {
            Advance();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_isPaused || _state.status != GDCExecutionStatus.WaitingForTimer ||
            _timerUnit != GDCWaitUnit.PhysicsFrames)
        {
            return;
        }

        if (_remainingTimerFrames > 0)
            _remainingTimerFrames--;

        if (_remainingTimerFrames == 0)
            CompleteTimer();
    }

    public void Stop()
    {
        if (_state.status == GDCExecutionStatus.Stopped)
            return;

        string identifier = _state.currentDialogue?.identifier ?? string.Empty;

        _state.executionStack.Clear();
        _state.availableChoices.Clear();
        _isPaused = false;
        _remainingPauseSeconds = 0;
        _remainingTimerSeconds = 0;
        _remainingTimerFrames = 0;
        _state.status = GDCExecutionStatus.Stopped;

        EmitSignal(SignalName.DialogueStopped, identifier);
        EmitSignal(SignalName.DialogueFinished, identifier);
    }

    private void Advance()
    {
        if (_state.status != GDCExecutionStatus.WaitingForInput)
            return;

        _state.status = GDCExecutionStatus.Running;
        ProcessInstructions();
    }

    public void SelectChoice(int index)
    {
        if (_state.status != GDCExecutionStatus.WaitingForChoice)
        {
            RecordWarning("Cannot select a choice because the interpreter is not waiting for one.");
            return;
        }

        if (index < 0 || index >= _state.availableChoices.Count)
        {
            RecordError($"Choice index '{index}' is outside the available range.");
            return;
        }

        GDCChoiceOption selectedChoice = _state.availableChoices[index];
        _state.availableChoices.Clear();
        _state.status = GDCExecutionStatus.Running;
        _state.PushFrame(new GDCExecutionFrame(selectedChoice.instructions));
        ProcessInstructions();
    }

    public void Start(GDCBytecodeFile? file, string dialogue)
    {
        if (_state.status != GDCExecutionStatus.Stopped)
        {
            EmitSignal(SignalName.DialogueAlreadyRunning, dialogue ?? string.Empty);
            return;
        }

        if (file is null)
        {
            RecordError("Cannot start a dialogue with a null bytecode file.");
            return;
        }

        if (string.IsNullOrWhiteSpace(dialogue))
        {
            RecordError("Cannot start a dialogue with an empty identifier.");
            return;
        }

        GDCBytecodeDialogue? selectedDialogue = file.dialogues.FirstOrDefault(
            candidate => string.Equals(candidate.identifier, dialogue, StringComparison.Ordinal));

        if (selectedDialogue is null)
        {
            RecordError($"Dialogue '{dialogue}' was not found in bytecode file for '{file.characterName}'.");
            return;
        }

        lastError = null;
        _remainingTimerSeconds = 0;
        _remainingTimerFrames = 0;
        _remainingPauseSeconds = 0;
        _isPaused = false;

        _file = file;
        _state = new GDCExecutionState
        {
            currentDialogue = selectedDialogue,
            currentSpeaker = selectedDialogue.speakerOverride ?? file.characterName,
            status = GDCExecutionStatus.Running
        };
        _context = new GDCContext(file.characterName, selectedDialogue.identifier);
        _state.PushFrame(new GDCExecutionFrame(selectedDialogue.instructions));

        EmitSignal(SignalName.DialogueStarted, selectedDialogue.identifier);
        ProcessInstructions();
    }

    private void ProcessInstructions()
    {
        while (_state.status == GDCExecutionStatus.Running)
        {
            GDCExecutionFrame? frame = _state.GetCurrentFrame();

            if (frame is null || frame.isFinished)
            {
                _state.PopFrame();

                if (_state.isFinished)
                    FinishDialogue();

                continue;
            }

            GDCInstruction? instruction = frame.GetNextInstruction();

            if (instruction is not null)
                ExecuteInstruction(instruction);
        }
    }

    private void ExecuteInstruction(GDCInstruction instruction)
    {
        switch (instruction)
        {
            case GDCSayInstruction say:
                string speaker = string.IsNullOrEmpty(say.speaker_override)
                    ? _state.currentSpeaker
                    : say.speaker_override;

                EmitSignal(
                    SignalName.DialogueLineRequested,
                    say.text,
                    speaker,
                    say.has_auto_advance,
                    say.has_auto_advance && say.auto_advance_unit == GDCWaitUnit.Seconds
                        ? say.auto_advance_seconds
                        : 0.0);

                if (say.has_auto_advance)
                    BeginTimer(say.auto_advance_unit, say.auto_advance_seconds, say.auto_advance_frames);
                else
                    _state.status = GDCExecutionStatus.WaitingForInput;
                break;

            case GDCWaitInstruction wait:
                BeginTimer(wait.unit, wait.seconds, wait.frames);
                break;

            case GDCSwitchInstruction switchInstruction:
                GDCBytecodeDialogue? targetDialogue = _file?.dialogues.FirstOrDefault(
                    candidate => string.Equals(
                        candidate.identifier,
                        switchInstruction.dialogue_identifier,
                        StringComparison.Ordinal));

                if (targetDialogue is null)
                {
                    RecordError(
                        $"Dialogue '{switchInstruction.dialogue_identifier}' was not found in bytecode file for '{_file?.characterName ?? string.Empty}'.");
                    StopWithError();
                    break;
                }

                _state.executionStack.Clear();
                _state.availableChoices.Clear();
                _state.currentDialogue = targetDialogue;
                _state.currentSpeaker = targetDialogue.speakerOverride ?? _file!.characterName;
                _context.dialogueId = targetDialogue.identifier;
                _remainingTimerSeconds = 0;
                _remainingTimerFrames = 0;
                _state.PushFrame(new GDCExecutionFrame(targetDialogue.instructions));
                break;

            case GDCSetSpeakerInstruction setSpeaker:
                _state.currentSpeaker = setSpeaker.speaker;
                break;

            case GDCChoiceInstruction choice:
                _state.availableChoices = [.. choice.options];
                _state.status = GDCExecutionStatus.WaitingForChoice;
                EmitSignal(
                    SignalName.ChoiceRequested,
                    new Godot.Collections.Array<string>(
                        choice.options.Select(option => option.text)));
                break;

            case GDCEventInstruction eventInstruction:
                EmitSignal(SignalName.EventRequested, eventInstruction.identifier);
                break;

            case GDCEndInstruction:
                FinishDialogue();
                break;

            default:
                RecordError($"Unsupported instruction type: {instruction.GetType().Name}.");
                StopWithError();
                break;
        }
    }

    private void BeginTimer(GDCWaitUnit unit, double seconds, uint frames)
    {
        _timerUnit = unit;
        _remainingTimerSeconds = seconds;
        _remainingTimerFrames = frames;
        _state.status = GDCExecutionStatus.WaitingForTimer;

        if ((unit == GDCWaitUnit.Seconds && seconds <= 0) ||
            (unit != GDCWaitUnit.Seconds && frames == 0))
            CompleteTimer();
    }

    private void CompleteTimer()
    {
        if (_state.status != GDCExecutionStatus.WaitingForTimer)
            return;

        _remainingTimerSeconds = 0;
        _remainingTimerFrames = 0;
        _state.status = GDCExecutionStatus.Running;
        ProcessInstructions();
    }

    private void FinishDialogue()
    {
        string identifier = _state.currentDialogue?.identifier ?? string.Empty;

        _state.executionStack.Clear();
        _state.availableChoices.Clear();
        _isPaused = false;
        _remainingPauseSeconds = 0;
        _remainingTimerSeconds = 0;
        _remainingTimerFrames = 0;
        _state.status = GDCExecutionStatus.Stopped;
        EmitSignal(SignalName.DialogueFinished, identifier);
    }

    private void RecordError(string message)
    {
        lastError = message;
        GD.PushError(message);
        EmitSignal(SignalName.ExecutionError, message);
    }

    private void RecordWarning(string message)
    {
        GD.PushWarning(message);
        EmitSignal(SignalName.ExecutionWarning, message);
    }

    public string? StopWithError()
    {
        string? error = lastError;

        if (_state.status == GDCExecutionStatus.Stopped)
            return error;

        _state.executionStack.Clear();
        _state.availableChoices.Clear();
        _isPaused = false;
        _remainingPauseSeconds = 0;
        _remainingTimerSeconds = 0;
        _remainingTimerFrames = 0;
        _state.status = GDCExecutionStatus.Stopped;
        EmitSignal(SignalName.DialogueFinished, _state.currentDialogue?.identifier ?? string.Empty);

        return error;
    }
}
