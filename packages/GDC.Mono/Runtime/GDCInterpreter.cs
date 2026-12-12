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
}
