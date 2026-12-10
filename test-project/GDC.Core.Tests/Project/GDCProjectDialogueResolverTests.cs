using GDC.Core.Bytecode;
using GDC.Core.Project;
using Xunit;

namespace GDC.Core.Tests.Project;

public sealed class GDCProjectDialogueResolverTests
{
	[Fact]
	public void Resolve_OwnDialogue_TakesPrecedenceOverParentDialogue()
	{
		GDCBytecodeFile parent = CreateCharacter("Parent", [CreateDialogue("greeting", "Parent version")]);
		GDCBytecodeFile child = CreateCharacter("Child", [CreateDialogue("greeting", "Child version")], "Parent");

		GDCResolvedDialogue result = Assert.IsType<GDCResolvedDialogue>(
			new GDCProjectDialogueResolver([parent, child]).Resolve("Child", "greeting"));

		Assert.Equal("Child", result.sourceCharacterName);
		Assert.Equal("Child", result.speakerName);
		Assert.Equal("Child version", GetSayText(result.dialogue));
	}

	[Fact]
	public void Resolve_InheritedDialogue_UsesRequestedCharacterAsDefaultSpeaker()
	{
		GDCBytecodeFile parent = CreateCharacter("Parent", [CreateDialogue("greeting", "Hello")]);
		GDCBytecodeFile child = CreateCharacter("Child", [], "Parent");

		GDCResolvedDialogue result = Assert.IsType<GDCResolvedDialogue>(
			new GDCProjectDialogueResolver([parent, child]).Resolve("Child", "greeting"));

		Assert.Equal("Child", result.requestedCharacterName);
		Assert.Equal("Parent", result.sourceCharacterName);
		Assert.Equal("Child", result.speakerName);
		Assert.Equal("Hello", GetSayText(result.dialogue));
	}

	[Fact]
	public void Resolve_InheritedDialogue_PreservesExplicitSpeakerOverride()
	{
		GDCBytecodeFile parent = CreateCharacter("Parent", [CreateDialogue("greeting", "Hello", "The Narrator")]);
		GDCBytecodeFile child = CreateCharacter("Child", [], "Parent");

		GDCResolvedDialogue result = Assert.IsType<GDCResolvedDialogue>(
			new GDCProjectDialogueResolver([parent, child]).Resolve("Child", "greeting"));

		Assert.Equal("The Narrator", result.speakerName);
	}

	[Fact]
	public void Resolve_ParentCollision_UsesFirstListedParent()
	{
		GDCBytecodeFile first = CreateCharacter("First", [CreateDialogue("greeting", "First parent")]);
		GDCBytecodeFile second = CreateCharacter("Second", [CreateDialogue("greeting", "Second parent")]);
		GDCBytecodeFile child = CreateCharacter("Child", [], "First", "Second");

		GDCResolvedDialogue result = Assert.IsType<GDCResolvedDialogue>(
			new GDCProjectDialogueResolver([child, first, second]).Resolve("Child", "greeting"));

		Assert.Equal("First", result.sourceCharacterName);
		Assert.Equal("First parent", GetSayText(result.dialogue));
	}

	[Fact]
	public void Resolve_ParentTraversal_IsDepthFirstAndLeftToRight()
	{
		GDCBytecodeFile grandparent = CreateCharacter("Grandparent", [CreateDialogue("greeting", "Grandparent")]);
		GDCBytecodeFile parentA = CreateCharacter("ParentA", [], "Grandparent");
		GDCBytecodeFile parentB = CreateCharacter("ParentB", [CreateDialogue("greeting", "ParentB")]);
		GDCBytecodeFile child = CreateCharacter("Child", [], "ParentA", "ParentB");

		GDCResolvedDialogue result = Assert.IsType<GDCResolvedDialogue>(
			new GDCProjectDialogueResolver([child, parentA, parentB, grandparent]).Resolve("Child", "greeting"));

		Assert.Equal("Grandparent", result.sourceCharacterName);
		Assert.Equal("Grandparent", GetSayText(result.dialogue));
	}

	[Fact]
	public void Resolve_MissingDialogue_ReturnsNull()
	{
		GDCProjectDialogueResolver resolver = new([CreateCharacter("Player", [])]);
		Assert.Null(resolver.Resolve("Player", "missing"));
	}

	[Fact]
	public void Resolve_UnknownCharacter_ReturnsNull()
	{
		GDCProjectDialogueResolver resolver = new([CreateCharacter("Player", [])]);
		Assert.Null(resolver.Resolve("Unknown", "start"));
	}

	[Fact]
	public void Resolve_CyclicInheritance_DoesNotRecurseForever()
	{
		GDCBytecodeFile first = CreateCharacter("First", [], "Second");
		GDCBytecodeFile second = CreateCharacter("Second", [], "First");
		GDCProjectDialogueResolver resolver = new([first, second]);

		Assert.Null(resolver.Resolve("First", "missing"));
	}

	[Fact]
	public void Constructor_DuplicateCharacterNames_ThrowsArgumentException()
	{
		Assert.Throws<ArgumentException>(() => new GDCProjectDialogueResolver([
			CreateCharacter("Player", []),
			CreateCharacter("Player", [])
		]));
	}

	[Fact]
	public void Constructor_NullFileEntry_ThrowsArgumentException()
	{
		GDCBytecodeFile?[] files = [null];
		Assert.Throws<ArgumentException>(() => new GDCProjectDialogueResolver(files!));
	}

	private static GDCBytecodeFile CreateCharacter(
		string name,
		IEnumerable<GDCBytecodeDialogue> dialogues,
		params string[] parents) =>
		new(GDCBytecodeVersion.CURRENT, name, dialogues, parents);

	private static GDCBytecodeDialogue CreateDialogue(
		string identifier,
		string text,
		string? speakerOverride = null) =>
		new([new GDCSayInstruction(text), new GDCEndInstruction()], identifier, speakerOverride);

	private static string GetSayText(GDCBytecodeDialogue dialogue) =>
		Assert.IsType<GDCSayInstruction>(dialogue.instructions[0]).text;
}
