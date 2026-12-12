using Godot;

namespace GDC.Mono.Runtime;

public partial class GDCInterpreter : Node
{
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
    public delegate void ExecutionErrorEventHandler(string message);
}
