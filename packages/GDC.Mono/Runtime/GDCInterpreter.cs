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
    private Godot.Timer? _waitTimer;
    private Godot.Timer? _pauseTimer;
    private double _remainingTimerDuration;
    private int _timerGeneration;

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

    public void Start(GDCBytecodeFile? file, string dialogue)
    {
        if (_state.status != GDCExecutionStatus.Stopped)
        {
            EmitSignal(SignalName.DialogueAlreadyRunning, dialogue ?? string.Empty);
            return;
        }

        if (file is null)
        {
            EmitSignal(SignalName.ExecutionError, "Cannot start a dialogue with a null bytecode file.");
            return;
        }

        if (string.IsNullOrWhiteSpace(dialogue))
        {
            EmitSignal(SignalName.ExecutionError, "Cannot start a dialogue with an empty identifier.");
            return;
        }

        GDCBytecodeDialogue? selectedDialogue = file.dialogues.FirstOrDefault(
            candidate => string.Equals(candidate.identifier, dialogue, StringComparison.Ordinal));

        if (selectedDialogue is null)
        {
            EmitSignal(
                SignalName.ExecutionError,
                $"Dialogue '{dialogue}' was not found in bytecode file for '{file.characterName}'.");
            return;
        }

        _timerGeneration++;
        _waitTimer?.Stop();
        _pauseTimer?.Stop();
        _waitTimer = null;
        _pauseTimer = null;
        _remainingTimerDuration = 0;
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
    }
}
