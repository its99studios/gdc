using Godot;
using GDC.Mono.Bytecode;
using GDC.Mono.Language;
using GDC.Mono.Project;
using GDC.Mono.Runtime;
using GdUnit4;
using static GdUnit4.Assertions;

namespace GDC.Mono.Godot.Tests;

[TestSuite]
public sealed class GDCInterpreterTests
{
    [TestCase]
    [RequireGodotRuntime]
    public void CanInstantiateInterpreterNode()
    {
        GDCInterpreter interpreter = new();

        AssertThat(interpreter).IsNotNull();

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Start_WithExistingDialogue_EmitsDialogueStarted()
    {
        GDCInterpreter interpreter = new();
        string? startedIdentifier = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueStarted,
            Callable.From<string>(identifier => startedIdentifier = identifier));

        interpreter.Start(CreateFile("intro"), "intro");

        AssertThat(startedIdentifier).IsEqual("intro");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Start_WithNullFile_EmitsExecutionError()
    {
        GDCInterpreter interpreter = new();
        string? errorMessage = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.ExecutionError,
            Callable.From<string>(message => errorMessage = message));

        interpreter.Start(null, "intro");

        AssertThat(errorMessage).IsNotNull();
        AssertThat(errorMessage).IsEqual("Cannot start a dialogue with a null bytecode file.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Start_WithMissingDialogue_EmitsExecutionError()
    {
        GDCInterpreter interpreter = new();
        string? errorMessage = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.ExecutionError,
            Callable.From<string>(message => errorMessage = message));

        interpreter.Start(CreateFile("intro"), "missing");

        AssertThat(errorMessage).IsEqual(
            "Dialogue 'missing' was not found in bytecode file for 'TestCharacter'.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Start_WhileDialogueIsRunning_EmitsDialogueAlreadyRunning()
    {
        GDCInterpreter interpreter = new();
        string? attemptedIdentifier = null;
        string? errorMessage = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueAlreadyRunning,
            Callable.From<string>(identifier => attemptedIdentifier = identifier));
        interpreter.Connect(
            GDCInterpreter.SignalName.ExecutionError,
            Callable.From<string>(message => errorMessage = message));

        GDCBytecodeFile file = new(
            bytecodeVersion: 1,
            characterName: "TestCharacter",
            dialogues:
            [
                new GDCBytecodeDialogue([new GDCSayInstruction("Hello!")], "intro"),
                new GDCBytecodeDialogue([new GDCSayInstruction("Goodbye!")], "other")
            ]);
        interpreter.Start(file, "intro");
        interpreter.Start(file, "other");

        AssertThat(attemptedIdentifier).IsEqual("other");
        AssertThat(errorMessage).IsNull();

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Start_WithSayInstruction_EmitsDialogueLine()
    {
        GDCInterpreter interpreter = new();
        string? text = null;
        string? speaker = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (line, lineSpeaker, _, _) =>
                {
                    text = line;
                    speaker = lineSpeaker;
                }));

        interpreter.Start(
            CreateFileWithInstructions(new GDCSayInstruction("Hello!")),
            "intro");

        AssertThat(text).IsEqual("Hello!");
        AssertThat(speaker).IsEqual("TestCharacter");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void SetAdvanceInput_WithUnknownAction_EmitsExecutionError()
    {
        GDCInterpreter interpreter = new();
        string? errorMessage = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.ExecutionError,
            Callable.From<string>(message => errorMessage = message));

        interpreter.SetAdvanceInput("gdc_missing_test_action");

        AssertThat(errorMessage).IsEqual(
            "Input action 'gdc_missing_test_action' does not exist in the Input Map.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Advance_WhenCalled_ContinuesDialogue()
    {
        GDCInterpreter interpreter = new();
        List<string> lines = [];

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lines.Add(text)));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCSayInstruction("First line."),
                new GDCSayInstruction("Second line.")),
            "intro");

        interpreter.Advance();

        AssertThat(lines).ContainsExactly("First line.", "Second line.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void AdvanceInput_WhenPressed_ContinuesDialogue()
    {
        const string action = "gdc_test_advance_input";

        if (InputMap.HasAction(action))
            InputMap.EraseAction(action);

        InputMap.AddAction(action);

        GDCInterpreter interpreter = new();
        List<string> lines = [];

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lines.Add(text)));

        interpreter.SetAdvanceInput(action);
        interpreter.Start(
            CreateFileWithInstructions(
                new GDCSayInstruction("First line."),
                new GDCSayInstruction("Second line.")),
            "intro");

        Input.ActionPress(action);
        interpreter._Process(0);
        Input.ActionRelease(action);

        AssertThat(lines).ContainsExactly("First line.", "Second line.");

        interpreter.Free();
        InputMap.EraseAction(action);
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Wait_Seconds_ResumesAfterDuration()
    {
        GDCInterpreter interpreter = new();
        string? lineText = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lineText = text));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCWaitInstruction(1.0f),
                new GDCSayInstruction("After wait.")),
            "intro");

        AssertThat(lineText).IsNull();

        interpreter._Process(0.5);
        AssertThat(lineText).IsNull();

        interpreter._Process(0.5);
        AssertThat(lineText).IsEqual("After wait.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Wait_Frames_ResumesAfterFrameCount()
    {
        GDCInterpreter interpreter = new();
        string? lineText = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lineText = text));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCWaitInstruction(2),
                new GDCSayInstruction("After frames.")),
            "intro");

        interpreter._Process(1.0 / 60.0);
        AssertThat(lineText).IsNull();

        interpreter._Process(1.0 / 60.0);
        AssertThat(lineText).IsEqual("After frames.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Wait_PhysicsFrames_ResumesAfterPhysicsFrameCount()
    {
        GDCInterpreter interpreter = new();
        string? lineText = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lineText = text));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCWaitInstruction(2, GDCWaitUnit.PhysicsFrames),
                new GDCSayInstruction("After physics frames.")),
            "intro");

        interpreter._PhysicsProcess(1.0 / 60.0);
        AssertThat(lineText).IsNull();

        interpreter._PhysicsProcess(1.0 / 60.0);
        AssertThat(lineText).IsEqual("After physics frames.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Say_WithTimedAutoAdvance_EmitsLineAndContinuesAutomatically()
    {
        GDCInterpreter interpreter = new();
        string? lineText = null;
        double autoAdvanceSeconds = 0;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, autoAdvance, seconds) =>
                {
                    if (autoAdvance)
                        autoAdvanceSeconds = seconds;
                    else
                        lineText = text;
                }));

        GDCSayInstruction firstLine = new("First line.")
        {
            has_auto_advance = true,
            auto_advance_unit = GDCWaitUnit.Seconds,
            auto_advance_seconds = 1.0f
        };

        interpreter.Start(
            CreateFileWithInstructions(
                firstLine,
                new GDCSayInstruction("Second line.")),
            "intro");

        AssertThat(autoAdvanceSeconds).IsEqual(1.0);
        AssertThat(lineText).IsNull();

        interpreter._Process(1.0);

        AssertThat(lineText).IsEqual("Second line.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void SetSpeaker_BeforeSay_UsesUpdatedSpeaker()
    {
        GDCInterpreter interpreter = new();
        string? speaker = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (_, lineSpeaker, _, _) => speaker = lineSpeaker));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCSetSpeakerInstruction("Narrator"),
                new GDCSayInstruction("Hello!")),
            "intro");

        AssertThat(speaker).IsEqual("Narrator");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Say_WithSpeakerOverride_DoesNotChangePersistentSpeaker()
    {
        const string action = "gdc_test_speaker_override";
        if (InputMap.HasAction(action))
            InputMap.EraseAction(action);
        InputMap.AddAction(action);

        GDCInterpreter interpreter = new();
        List<string> speakers = [];

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (_, speaker, _, _) => speakers.Add(speaker)));

        interpreter.SetAdvanceInput(action);
        interpreter.Start(
            CreateFileWithInstructions(
                new GDCSetSpeakerInstruction("PersistentSpeaker"),
                new GDCSayInstruction("One-line override.", "TemporarySpeaker"),
                new GDCSayInstruction("Back to the persistent speaker.")),
            "intro");

        AssertThat(speakers).ContainsExactly("TemporarySpeaker");

        Input.ActionPress(action);
        interpreter._Process(0);
        Input.ActionRelease(action);

        AssertThat(speakers).ContainsExactly(
            "TemporarySpeaker",
            "PersistentSpeaker");

        interpreter.Free();
        InputMap.EraseAction(action);
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Event_BeforeSay_EmitsEventAndContinuesExecution()
    {
        GDCInterpreter interpreter = new();
        string? eventIdentifier = null;
        string? lineText = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.EventRequested,
            Callable.From<string>(identifier => eventIdentifier = identifier));
        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lineText = text));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCEventInstruction("door_opened"),
                new GDCSayInstruction("The door opens.")),
            "intro");

        AssertThat(eventIdentifier).IsEqual("door_opened");
        AssertThat(lineText).IsEqual("The door opens.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Choice_EmitsOptionsAndWaitsForSelection()
    {
        GDCInterpreter interpreter = new();
        List<string> options = [];

        interpreter.Connect(
            GDCInterpreter.SignalName.ChoiceRequested,
            Callable.From<global::Godot.Collections.Array<string>>(
                values => options.AddRange(values)));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCChoiceInstruction(
                [
                    new GDCChoiceOption("First"),
                    new GDCChoiceOption("Second")
                ])),
            "intro");

        AssertThat(options).ContainsExactly("First", "Second");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void SelectChoice_ExecutesSelectedOptionAndResumesParentDialogue()
    {
        GDCInterpreter interpreter = new();
        string? eventIdentifier = null;
        string? lineText = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.EventRequested,
            Callable.From<string>(identifier => eventIdentifier = identifier));
        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lineText = text));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCChoiceInstruction(
                [
                    new GDCChoiceOption(
                        "First",
                        [new GDCEventInstruction("first_selected")]),
                    new GDCChoiceOption(
                        "Second",
                        [new GDCEventInstruction("second_selected")])
                ]),
                new GDCSayInstruction("Parent continues.")),
            "intro");

        interpreter.SelectChoice(1);

        AssertThat(eventIdentifier).IsEqual("second_selected");
        AssertThat(lineText).IsEqual("Parent continues.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void SelectChoice_WhenNotWaitingForChoice_EmitsExecutionWarning()
    {
        GDCInterpreter interpreter = new();
        string? warningMessage = null;
        string? errorMessage = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.ExecutionWarning,
            Callable.From<string>(message => warningMessage = message));
        interpreter.Connect(
            GDCInterpreter.SignalName.ExecutionError,
            Callable.From<string>(message => errorMessage = message));

        interpreter.SelectChoice(0);

        AssertThat(warningMessage).IsEqual(
            "Cannot select a choice because the interpreter is not waiting for one.");
        AssertThat(errorMessage).IsNull();

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void SelectChoice_WithInvalidIndex_EmitsExecutionErrorAndKeepsWaiting()
    {
        GDCInterpreter interpreter = new();
        string? errorMessage = null;
        string? eventIdentifier = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.ExecutionError,
            Callable.From<string>(message => errorMessage = message));
        interpreter.Connect(
            GDCInterpreter.SignalName.EventRequested,
            Callable.From<string>(identifier => eventIdentifier = identifier));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCChoiceInstruction(
                [
                    new GDCChoiceOption(
                        "Only option",
                        [new GDCEventInstruction("selected")])
                ])),
            "intro");

        interpreter.SelectChoice(1);

        AssertThat(errorMessage).IsEqual(
            "Choice index '1' is outside the available range.");
        AssertThat(eventIdentifier).IsNull();

        interpreter.SelectChoice(0);

        AssertThat(eventIdentifier).IsEqual("selected");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Switch_ExecutesTargetAndAbandonsCurrentDialogue()
    {
        GDCInterpreter interpreter = new();
        List<string> lines = [];

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lines.Add(text)));

        GDCBytecodeFile file = new(
            bytecodeVersion: 1,
            characterName: "TestCharacter",
            dialogues:
            [
                new GDCBytecodeDialogue(
                    [
                        new GDCSwitchInstruction("target"),
                        new GDCSayInstruction("Old dialogue continues.")
                    ],
                    "intro"),
                new GDCBytecodeDialogue(
                    [new GDCSayInstruction("Target dialogue.")],
                    "target")
            ]);

        interpreter.Start(file, "intro");

        AssertThat(lines).ContainsExactly("Target dialogue.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Switch_WithoutSpeakerOverride_ResetsSpeakerToCharacter()
    {
        GDCInterpreter interpreter = new();
        string? speaker = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (_, lineSpeaker, _, _) => speaker = lineSpeaker));

        GDCBytecodeFile file = new(
            bytecodeVersion: 1,
            characterName: "TestCharacter",
            dialogues:
            [
                new GDCBytecodeDialogue(
                    [
                        new GDCSetSpeakerInstruction("TemporarySpeaker"),
                        new GDCSwitchInstruction("target")
                    ],
                    "intro"),
                new GDCBytecodeDialogue(
                    [new GDCSayInstruction("Target dialogue.")],
                    "target")
            ]);

        interpreter.Start(file, "intro");

        AssertThat(speaker).IsEqual("TestCharacter");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Switch_WithSpeakerOverride_UsesTargetSpeaker()
    {
        GDCInterpreter interpreter = new();
        string? speaker = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (_, lineSpeaker, _, _) => speaker = lineSpeaker));

        GDCBytecodeFile file = new(
            bytecodeVersion: 1,
            characterName: "TestCharacter",
            dialogues:
            [
                new GDCBytecodeDialogue(
                    [new GDCSwitchInstruction("target")],
                    "intro"),
                new GDCBytecodeDialogue(
                    [new GDCSayInstruction("Target dialogue.")],
                    "target",
                    "TargetSpeaker")
            ]);

        interpreter.Start(file, "intro");

        AssertThat(speaker).IsEqual("TargetSpeaker");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Switch_WithMissingTarget_EmitsExecutionErrorAndFinishes()
    {
        GDCInterpreter interpreter = new();
        string? errorMessage = null;
        string? finishedIdentifier = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.ExecutionError,
            Callable.From<string>(message => errorMessage = message));
        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueFinished,
            Callable.From<string>(identifier => finishedIdentifier = identifier));

        interpreter.Start(
            CreateFileWithInstructions(new GDCSwitchInstruction("missing")),
            "intro");

        AssertThat(errorMessage).IsEqual(
            "Dialogue 'missing' was not found in bytecode file for 'TestCharacter'.");
        AssertThat(finishedIdentifier).IsEqual("intro");

        interpreter.Free();
    }


    [TestCase]
    [RequireGodotRuntime]
    public void Pause_Indefinitely_PreservesWaitingForInputUntilResumed()
    {
        const string action = "gdc_test_pause_input";
        if (InputMap.HasAction(action))
            InputMap.EraseAction(action);
        InputMap.AddAction(action);

        GDCInterpreter interpreter = new();
        List<string> lines = [];

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lines.Add(text)));

        interpreter.SetAdvanceInput(action);
        interpreter.Start(
            CreateFileWithInstructions(
                new GDCSayInstruction("First line."),
                new GDCSayInstruction("Second line.")),
            "intro");

        interpreter.Pause();
        Input.ActionPress(action);
        interpreter._Process(10);
        Input.ActionRelease(action);
        AssertThat(lines).ContainsExactly("First line.");

        interpreter.Resume();
        Input.ActionPress(action);
        interpreter._Process(0);
        Input.ActionRelease(action);
        AssertThat(lines).ContainsExactly("First line.", "Second line.");

        interpreter.Free();
        InputMap.EraseAction(action);
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Pause_WithInvalidDuration_EmitsErrorAndKeepsDialogueActive()
    {
        const string action = "gdc_test_invalid_pause_input";
        if (InputMap.HasAction(action))
            InputMap.EraseAction(action);
        InputMap.AddAction(action);

        GDCInterpreter interpreter = new();
        List<string> lines = [];
        string? errorMessage = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>((text, _, _, _) => lines.Add(text)));
        interpreter.Connect(
            GDCInterpreter.SignalName.ExecutionError,
            Callable.From<string>(message => errorMessage = message));

        interpreter.SetAdvanceInput(action);
        interpreter.Start(
            CreateFileWithInstructions(
                new GDCSayInstruction("First line."),
                new GDCSayInstruction("Second line.")),
            "intro");

        interpreter.Pause(-1.0);

        AssertThat(errorMessage).IsEqual("Pause duration must be finite and nonnegative.");
        AssertThat(lines).ContainsExactly("First line.");

        Input.ActionPress(action);
        interpreter._Process(0);
        Input.ActionRelease(action);

        AssertThat(lines).ContainsExactly("First line.", "Second line.");

        interpreter.Free();
        InputMap.EraseAction(action);
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Pause_WithDuration_AutoResumes()
    {
        const string action = "gdc_test_timed_pause_input";
        if (InputMap.HasAction(action))
            InputMap.EraseAction(action);
        InputMap.AddAction(action);

        GDCInterpreter interpreter = new();
        List<string> lines = [];

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lines.Add(text)));

        interpreter.SetAdvanceInput(action);
        interpreter.Start(
            CreateFileWithInstructions(
                new GDCSayInstruction("First line."),
                new GDCSayInstruction("Second line.")),
            "intro");

        interpreter.Pause(1.0);
        interpreter._Process(0.5);
        Input.ActionPress(action);
        interpreter._Process(0);
        Input.ActionRelease(action);
        AssertThat(lines).ContainsExactly("First line.");

        interpreter._Process(0.5);
        Input.ActionPress(action);
        interpreter._Process(0);
        Input.ActionRelease(action);
        AssertThat(lines).ContainsExactly("First line.", "Second line.");

        interpreter.Free();
        InputMap.EraseAction(action);
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Pause_PreservesRemainingDialogueTimer()
    {
        GDCInterpreter interpreter = new();
        string? lineText = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lineText = text));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCWaitInstruction(2.0f),
                new GDCSayInstruction("After wait.")),
            "intro");

        interpreter._Process(0.5);
        interpreter.Pause();
        interpreter._Process(10);
        AssertThat(lineText).IsNull();

        interpreter.Resume();
        interpreter._Process(1.49);
        AssertThat(lineText).IsNull();

        interpreter._Process(0.02);
        AssertThat(lineText).IsEqual("After wait.");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Stop_WhileWaitingForInput_EmitsStoppedAndFinished()
    {
        GDCInterpreter interpreter = new();
        string? stoppedIdentifier = null;
        string? finishedIdentifier = null;
        int finishedCount = 0;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueStopped,
            Callable.From<string>(identifier => stoppedIdentifier = identifier));
        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueFinished,
            Callable.From<string>(identifier =>
            {
                finishedIdentifier = identifier;
                finishedCount++;
            }));

        interpreter.Start(
            CreateFileWithInstructions(new GDCSayInstruction("Waiting.")),
            "intro");
        interpreter.Stop();

        AssertThat(stoppedIdentifier).IsEqual("intro");
        AssertThat(finishedIdentifier).IsEqual("intro");
        AssertThat(finishedCount).IsEqual(1);

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Stop_DuringTimer_CancelsRemainingExecution()
    {
        GDCInterpreter interpreter = new();
        string? lineText = null;
        int finishedCount = 0;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lineText = text));
        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueFinished,
            Callable.From<string>(_ => finishedCount++));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCWaitInstruction(2.0f),
                new GDCSayInstruction("Must not appear.")),
            "intro");
        interpreter.Stop();
        interpreter._Process(10);

        AssertThat(lineText).IsNull();
        AssertThat(finishedCount).IsEqual(1);

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Stop_WhenAlreadyStopped_DoesNotEmitSignals()
    {
        GDCInterpreter interpreter = new();
        int stoppedCount = 0;
        int finishedCount = 0;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueStopped,
            Callable.From<string>(_ => stoppedCount++));
        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueFinished,
            Callable.From<string>(_ => finishedCount++));

        interpreter.Stop();

        AssertThat(stoppedCount).IsEqual(0);
        AssertThat(finishedCount).IsEqual(0);

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void StopWithError_ReturnsMostRecentErrorAndFinishes()
    {
        GDCInterpreter interpreter = new();
        string? finishedIdentifier = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueFinished,
            Callable.From<string>(identifier => finishedIdentifier = identifier));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCChoiceInstruction(
                [
                    new GDCChoiceOption("Only option")
                ])),
            "intro");

        interpreter.SelectChoice(4);
        const string expectedError = "Choice index '4' is outside the available range.";
        string? error = interpreter.StopWithError();

        AssertThat(error).IsEqual(expectedError);
        AssertThat(interpreter.lastError).IsEqual(expectedError);
        AssertThat(finishedIdentifier).IsEqual("intro");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void Start_NewDialogue_ClearsPreviousError()
    {
        GDCInterpreter interpreter = new();

        interpreter.SetAdvanceInput("gdc_missing_test_action");
        AssertThat(interpreter.lastError).IsNotNull();

        interpreter.Start(
            CreateFileWithInstructions(new GDCSayInstruction("Hello!")),
            "intro");

        AssertThat(interpreter.lastError).IsNull();

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void SelectChoice_WithEndInstruction_FinishesDialogueImmediately()
    {
        GDCInterpreter interpreter = new();
        string? finishedIdentifier = null;
        string? lineText = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueFinished,
            Callable.From<string>(identifier => finishedIdentifier = identifier));
        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueLineRequested,
            Callable.From<string, string, bool, double>(
                (text, _, _, _) => lineText = text));

        interpreter.Start(
            CreateFileWithInstructions(
                new GDCChoiceInstruction(
                [
                    new GDCChoiceOption(
                        "Finish",
                        [
                            new GDCEndInstruction(),
                            new GDCSayInstruction("This must never appear.")
                        ])
                ]),
                new GDCSayInstruction("Parent dialogue must not continue.")),
            "intro");

        interpreter.SelectChoice(0);

        AssertThat(finishedIdentifier).IsEqual("intro");
        AssertThat(lineText).IsNull();

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void End_EmitsDialogueFinished()
    {
        GDCInterpreter interpreter = new();
        string? finishedIdentifier = null;

        interpreter.Connect(
            GDCInterpreter.SignalName.DialogueFinished,
            Callable.From<string>(identifier => finishedIdentifier = identifier));

        interpreter.Start(
            CreateFileWithInstructions(new GDCEndInstruction()),
            "intro");

        AssertThat(finishedIdentifier).IsEqual("intro");

        interpreter.Free();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void BytecodeInterop_NativeAndMonoWritersProduceIdenticalPortableFiles()
    {
        string nativeFixturePath = ProjectSettings.GlobalizePath("res://.godot/gdc-native-to-mono.gdcb");
        string monoFixturePath = ProjectSettings.GlobalizePath("res://.godot/gdc-mono-to-native.gdcb");
        AssertThat(File.Exists(nativeFixturePath)).IsTrue();

        byte[] nativeBytes = File.ReadAllBytes(nativeFixturePath);
        using MemoryStream nativeStream = new(nativeBytes, writable: false);
        GDCBytecodeFile nativeFile = new GDCBytecodeReader().Read(nativeStream);

        AssertThat(nativeFile.characterName).IsEqual("Player");
        AssertThat(nativeFile.parents).ContainsExactly("Base", "Shared");
        GDCBytecodeDialogue nativeDialogue = nativeFile.dialogues[0];
        AssertThat(nativeDialogue.identifier).IsEqual("intro");
        AssertThat(nativeDialogue.speakerOverride).IsEqual("Narrator");
        GDCSayInstruction nativeSay = (GDCSayInstruction)nativeDialogue.instructions[1];
        AssertThat(nativeSay.text).IsEqual("Hello");
        AssertThat(nativeSay.speaker_override).IsEqual("Morgan");
        AssertThat(nativeSay.has_auto_advance).IsTrue();
        AssertThat(nativeSay.auto_advance_unit).IsEqual(GDCWaitUnit.PhysicsFrames);
        AssertThat(nativeSay.auto_advance_frames).IsEqual(5u);
        AssertThat(nativeDialogue.instructions[2] is GDCWaitInstruction).IsTrue();
        AssertThat(((GDCWaitInstruction)nativeDialogue.instructions[2]).unit).IsEqual(GDCWaitUnit.Seconds);
        AssertThat(((GDCWaitInstruction)nativeDialogue.instructions[3]).unit).IsEqual(GDCWaitUnit.Frames);
        AssertThat(((GDCWaitInstruction)nativeDialogue.instructions[4]).unit).IsEqual(GDCWaitUnit.PhysicsFrames);
        GDCChoiceInstruction nativeChoice = (GDCChoiceInstruction)nativeDialogue.instructions[5];
        AssertThat(nativeChoice.options[0].instructions[1] is GDCEndInstruction).IsTrue();

        GDCBytecodeDialogue dialogue = new(
        [
            new GDCSetSpeakerInstruction("Player"),
            new GDCSayInstruction("Hello", "Morgan")
            {
                has_auto_advance = true,
                auto_advance_unit = GDCWaitUnit.PhysicsFrames,
                auto_advance_frames = 5
            },
            new GDCWaitInstruction(1.5f),
            new GDCWaitInstruction(12u),
            new GDCWaitInstruction(7u, GDCWaitUnit.PhysicsFrames),
            new GDCChoiceInstruction(
            [
                new GDCChoiceOption("Proceed",
                [
                    new GDCSayInstruction("Nested line"),
                    new GDCEndInstruction()
                ]),
                new GDCChoiceOption("Leave", [new GDCEventInstruction("LeaveEvent")])
            ]),
            new GDCEventInstruction("OpenDoor"),
            new GDCSwitchInstruction("next"),
            new GDCEndInstruction()
        ], "intro", "Narrator");

        using MemoryStream monoStream = new();
        new GDCBytecodeWriter().Write(
            monoStream,
            "Player",
            [dialogue],
            GDCBytecodeVersion.CURRENT,
            ["Base", "Shared"]);
        byte[] monoBytes = monoStream.ToArray();

        AssertThat(monoBytes).IsEqual(nativeBytes);
        Directory.CreateDirectory(Path.GetDirectoryName(monoFixturePath)!);
        File.WriteAllBytes(monoFixturePath, monoBytes);
    }

    [TestCase]
    [RequireGodotRuntime]
    public void ProjectCompilation_LoadingAndExecution_WorkEndToEnd()
    {
        string projectRoot = ProjectSettings.GlobalizePath("res://");
        string fixtureDirectoryName = $"gdc_project_integration_{Guid.NewGuid():N}";
        string fixtureDirectory = Path.Combine(projectRoot, fixtureDirectoryName);
        string sourcePath = Path.Combine(fixtureDirectory, "Characters", "Player.gdc2");
        string bytecodePath = Path.Combine(
            projectRoot,
            ".godot",
            "gdc",
            fixtureDirectoryName,
            "Characters",
            "Player.gdcb");

        GDC.ClearCache();

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.WriteAllText(
                sourcePath,
                """
character Player
dialogue intro:
	choice:
		"Finish":
			end
			say "This must never execute."
	end
""");

            GDCProjectCompilationResult compilation =
                new GDCProjectCompiler().Compile(projectRoot);

            AssertThat(compilation.is_valid).IsTrue();
            AssertThat(compilation.compiledFiles).Contains(bytecodePath);
            AssertThat(File.Exists(bytecodePath)).IsTrue();

            string resourcePath = $"res://{fixtureDirectoryName}/Characters/Player.gdc2";
            GDCLoadResult loadResult = GDC.Load(resourcePath);

            AssertThat(loadResult.is_valid).IsTrue();
            AssertThat(loadResult.bytecodeFile).IsNotNull();

            GDCInterpreter interpreter = new();
            List<string> choices = [];
            List<string> lines = [];
            string? finishedIdentifier = null;

            interpreter.Connect(
                GDCInterpreter.SignalName.ChoiceRequested,
                Callable.From<global::Godot.Collections.Array<string>>(
                    values => choices.AddRange(values)));
            interpreter.Connect(
                GDCInterpreter.SignalName.DialogueLineRequested,
                Callable.From<string, string, bool, double>(
                    (text, _, _, _) => lines.Add(text)));
            interpreter.Connect(
                GDCInterpreter.SignalName.DialogueFinished,
                Callable.From<string>(identifier => finishedIdentifier = identifier));

            interpreter.Start(loadResult.bytecodeFile, "intro");

            AssertThat(choices).ContainsExactly("Finish");
            interpreter.SelectChoice(0);
            AssertThat(lines).IsEmpty();
            AssertThat(finishedIdentifier).IsEqual("intro");

            interpreter.Free();
        }
        finally
        {
            GDC.ClearCache();

            if (Directory.Exists(fixtureDirectory))
                Directory.Delete(fixtureDirectory, recursive: true);

            if (File.Exists(bytecodePath))
                File.Delete(bytecodePath);
        }
    }

    private static GDCBytecodeFile CreateFile(params string[] dialogueIdentifiers)
    {
        return new GDCBytecodeFile(
            bytecodeVersion: 1,
            characterName: "TestCharacter",
            dialogues: dialogueIdentifiers.Select(
                identifier => new GDCBytecodeDialogue([], identifier)));
    }

    private static GDCBytecodeFile CreateFileWithInstructions(params GDCInstruction[] instructions)
    {
        return new GDCBytecodeFile(
            bytecodeVersion: 1,
            characterName: "TestCharacter",
            dialogues: [new GDCBytecodeDialogue(instructions, "intro")]);
    }
}
