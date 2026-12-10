using GDC.Core.Bytecode;
using GDC.Core.Project;
using Xunit;

namespace GDC.Core.Tests.Project;

public sealed class GDCProjectValidatorTests
{
	[Fact]
	public void Validate_ExistingParentCharacters_ReturnsValidResult()
	{
		GDCBytecodeFile baseCharacter = CreateCharacter("Base");
		GDCBytecodeFile sharedCharacter = CreateCharacter("Shared");
		GDCBytecodeFile child = CreateCharacter("Child", "Base", "Shared");

		GDCProjectValidationResult result = new GDCProjectValidator().Validate([child, baseCharacter, sharedCharacter]);

		Assert.True(result.is_valid);
		Assert.Empty(result.diagnostics);
	}

	[Fact]
	public void Validate_DuplicateCharacterNames_ReportsDiagnostic()
	{
		GDCProjectValidationResult result = new GDCProjectValidator().Validate([
			CreateCharacter("Player"),
			CreateCharacter("Player")
		]);
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ001");
	}

	[Fact]
	public void Validate_MissingParentCharacter_ReportsDiagnostic()
	{
		GDCProjectValidationResult result = new GDCProjectValidator().Validate([CreateCharacter("Child", "Missing")]);
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ004" && diagnostic.characterName == "Child");
	}

	[Fact]
	public void Validate_DirectInheritanceCycle_ReportsDiagnostic()
	{
		GDCProjectValidationResult result = new GDCProjectValidator().Validate([CreateCharacter("Player", "Player")]);
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ005");
	}

	[Fact]
	public void Validate_IndirectInheritanceCycle_ReportsDiagnostic()
	{
		GDCProjectValidationResult result = new GDCProjectValidator().Validate([
			CreateCharacter("First", "Second"),
			CreateCharacter("Second", "Third"),
			CreateCharacter("Third", "First")
		]);
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ005");
	}

	[Fact]
	public void Validate_DifferentDialogueListsDoNotAffectCharacterInheritanceCycleDetection()
	{
		GDCProjectValidationResult result = new GDCProjectValidator().Validate([
			CreateCharacter("First", "Second"),
			CreateCharacter("Second")
		]);
		Assert.DoesNotContain(result.diagnostics, diagnostic => diagnostic.code == "PRJ005");
	}

	[Fact]
	public void Validate_MissingSwitchTarget_ReportsDiagnostic()
	{
		GDCBytecodeFile character = new(
			GDCBytecodeVersion.CURRENT,
			"Player",
			[CreateDialogue("start", new GDCSwitchInstruction("missing"))]);

		GDCProjectValidationResult result = new GDCProjectValidator().Validate([character]);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ006");
	}

	[Fact]
	public void Validate_InheritedSwitchTarget_ResolvesSuccessfully()
	{
		GDCBytecodeFile parent = new(
			GDCBytecodeVersion.CURRENT,
			"Parent",
			[
				CreateDialogue("start", new GDCSwitchInstruction("target")),
				CreateDialogue("target")
			]);
		GDCBytecodeFile child = new(GDCBytecodeVersion.CURRENT, "Child", [], ["Parent"]);

		GDCProjectValidationResult result = new GDCProjectValidator().Validate([child, parent]);

		Assert.DoesNotContain(result.diagnostics, diagnostic => diagnostic.code == "PRJ006");
	}

	[Fact]
	public void Validate_DuplicateDialogueIdentifiers_ReportsDiagnostic()
	{
		GDCBytecodeDialogue dialogue = CreateDialogue("start");
		GDCBytecodeFile character = new(GDCBytecodeVersion.CURRENT, "Player", [dialogue, CreateDialogue("start")]);
		GDCProjectValidationResult result = new GDCProjectValidator().Validate([character]);
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PRJ003");
	}

	[Fact]
	public void Validate_NullFiles_ThrowsArgumentNullException() =>
		Assert.Throws<ArgumentNullException>(() => new GDCProjectValidator().Validate(null!));

	[Fact]
	public void Validate_NullFileEntry_ThrowsArgumentException()
	{
		GDCBytecodeFile?[] files = [null];
		Assert.Throws<ArgumentException>(() => new GDCProjectValidator().Validate(files!));
	}

	private static GDCBytecodeFile CreateCharacter(string name, params string[] parents) =>
		new(GDCBytecodeVersion.CURRENT, name, [CreateDialogue("start")], parents);

	private static GDCBytecodeDialogue CreateDialogue(
		string identifier,
		params GDCInstruction[] instructions) =>
		new([.. instructions, new GDCEndInstruction()], identifier);
}
