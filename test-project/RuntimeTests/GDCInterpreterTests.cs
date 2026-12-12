using Godot;
using GDC.Mono.Bytecode;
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

        GDCBytecodeFile file = CreateFile("intro", "other");
        interpreter.Start(file, "intro");
        interpreter.Start(file, "other");

        AssertThat(attemptedIdentifier).IsEqual("other");
        AssertThat(errorMessage).IsNull();

        interpreter.Free();
    }

    private static GDCBytecodeFile CreateFile(params string[] dialogueIdentifiers)
    {
        return new GDCBytecodeFile(
            bytecodeVersion: 1,
            characterName: "TestCharacter",
            dialogues: dialogueIdentifiers.Select(
                identifier => new GDCBytecodeDialogue([], identifier)));
    }
}
