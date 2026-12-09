using GDC.Core.Bytecode;
using GDC.Core.Project;
using Xunit;

namespace GDC.Core.Tests.Project;

public sealed class GDCProjectValidatorTests
{
	[Fact]
	public void Validate_ExistingParentCharacters_ReturnsValidResult()
	{
		GDCBytecodeFile baseCharacter = CreateCharacter("Base", CreateDialogue("start"));
		GDCBytecodeFile sharedCharacter = CreateCharacter("Shared", CreateDialogue("start"));
		GDCBytecodeFile child = CreateCharacter(
			"Child",
			CreateDialogue("start", new GDCExtendsInstruction(["Base", "Shared"])));

		GDCProjectValidationResult result = new GDCProjectValidator()
			.Validate([child, baseCharacter, sharedCharacter]);

		Assert.True(result.is_valid);
		Assert.Empty(result.diagnostics);
	}

	[Fact]
	public void Validate_DuplicateCharacterNames_ReportsDiagnostic()
	{
		GDCBytecodeFile first = CreateCharacter("Player", CreateDialogue("start"));
		GDCBytecodeFile second = CreateCharacter("Player", CreateDialogue("other"));

		GDCProjectValidationResult result = new GDCProjectValidator().Validate([first, second]);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ001");
	}

	[Fact]
	public void Validate_MissingParentCharacter_ReportsDiagnostic()
	{
		GDCBytecodeFile child = CreateCharacter(
			"Child",
			CreateDialogue("start", new GDCExtendsInstruction(["Missing"])));

		GDCProjectValidationResult result = new GDCProjectValidator().Validate([child]);

		Assert.Contains(result.diagnostics, diagnostic =>
			diagnostic.code == "PRJ004" &&
			diagnostic.characterName == "Child" &&
			diagnostic.dialogueIdentifier == "start");
	}

	[Fact]
	public void Validate_DirectInheritanceCycle_ReportsDiagnostic()
	{
		GDCBytecodeFile character = CreateCharacter(
			"Player",
			CreateDialogue("start", new GDCExtendsInstruction(["Player"])));

		GDCProjectValidationResult result = new GDCProjectValidator().Validate([character]);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ005");
	}

	[Fact]
	public void Validate_IndirectInheritanceCycle_ReportsDiagnostic()
	{
		GDCBytecodeFile first = CreateCharacter(
			"First",
			CreateDialogue("start", new GDCExtendsInstruction(["Second"])));
		GDCBytecodeFile second = CreateCharacter(
			"Second",
			CreateDialogue("start", new GDCExtendsInstruction(["Third"])));
		GDCBytecodeFile third = CreateCharacter(
			"Third",
			CreateDialogue("start", new GDCExtendsInstruction(["First"])));

		GDCProjectValidationResult result = new GDCProjectValidator().Validate([first, second, third]);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ005");
	}

	[Fact]
	public void Validate_DifferentDialogueInheritanceChains_DoNotCreateFalseCycle()
	{
		GDCBytecodeFile first = CreateCharacter(
			"First",
			CreateDialogue("opening", new GDCExtendsInstruction(["Second"])));
		GDCBytecodeFile second = CreateCharacter(
			"Second",
			CreateDialogue("ending", new GDCExtendsInstruction(["First"])));

		GDCProjectValidationResult result = new GDCProjectValidator().Validate([first, second]);

		Assert.DoesNotContain(result.diagnostics, diagnostic => diagnostic.code == "PRJ005");
	}

	[Fact]
	public void Validate_DuplicateDialogueIdentifiers_ReportsDiagnostic()
	{
		GDCBytecodeFile character = CreateCharacter(
			"Player",
			CreateDialogue("start"),
			CreateDialogue("start"));

		GDCProjectValidationResult result = new GDCProjectValidator().Validate([character]);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ003");
	}

	[Fact]
	public void Validate_NullFiles_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCProjectValidator().Validate(null!));
	}

	[Fact]
	public void Validate_NullFileEntry_ThrowsArgumentException()
	{
		GDCBytecodeFile?[] files = [null];

		Assert.Throws<ArgumentException>(() => new GDCProjectValidator().Validate(files!));
	}

	private static GDCBytecodeFile CreateCharacter(
		string characterName,
		params GDCBytecodeDialogue[] dialogues) =>
		new(GDCBytecodeVersion.CURRENT, characterName, dialogues);

	private static GDCBytecodeDialogue CreateDialogue(
		string identifier,
		params GDCInstruction[] instructions) =>
		new([.. instructions, new GDCEndInstruction()], identifier);
}
