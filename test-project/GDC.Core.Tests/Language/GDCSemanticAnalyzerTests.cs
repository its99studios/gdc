using Xunit;
using GDC.Core.Language;
using GDC.Core.Language.Syntax;

namespace GDC.Core.Tests.Language;

public sealed class GDCSemanticAnalyzerTests
{
	private static readonly GDCSourceLocation _location = new(1, 1);

	[Fact]
	public void AcceptsParentCharacterReferencesAndValidSwitchReferences()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCExtendsSyntax(["BaseCharacter", "OtherCharacter"], _location),
				new GDCSwitchSyntax("start", _location),
				new GDCEndSyntax(_location)
			], _location)
		], _location);

		GDCSemanticResult result = new GDCSemanticAnalyzer().Analyze(file);

		Assert.True(result.is_valid);
	}

	[Fact]
	public void DoesNotRequireParentCharactersToBePresentDuringSingleFileCompilation()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCExtendsSyntax(["CharacterFromAnotherFile"], _location)
			], _location)
		], _location);

		GDCSemanticResult result = new GDCSemanticAnalyzer().Analyze(file);

		Assert.True(result.is_valid);
		Assert.DoesNotContain(result.diagnostics, diagnostic => diagnostic.code == "SEM004");
	}

	[Fact]
	public void ReportsMissingSwitchTarget()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCSwitchSyntax("also_missing", _location)
			], _location)
		], _location);

		GDCSemanticResult result = new GDCSemanticAnalyzer().Analyze(file);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "SEM005");
	}

	[Fact]
	public void ReportsSelfInheritanceAndDuplicateParents()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCExtendsSyntax(["Player", "BaseCharacter", "BaseCharacter"], _location)
			], _location)
		], _location);

		GDCSemanticResult result = new GDCSemanticAnalyzer().Analyze(file);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "SEM002");
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "SEM003");
	}

	[Fact]
	public void ReportsDuplicateDialogueIdentifiers()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start", [], _location),
			new GDCDialogueSyntax("start", [], _location)
		], _location);

		GDCSemanticResult result = new GDCSemanticAnalyzer().Analyze(file);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "SEM001");
	}
}
