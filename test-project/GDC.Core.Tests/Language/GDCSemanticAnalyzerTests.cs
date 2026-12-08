using Xunit;
using GDC.Core.Language;
using GDC.Core.Language.Syntax;

namespace GDC.Core.Tests.Language;

public sealed class GDCSemanticAnalyzerTests
{
	private static readonly GDCSourceLocation _location = new(1, 1);

	[Fact]
	public void AcceptsValidParentAndSwitchReferences()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("base", [new GDCEndSyntax(_location)], _location),
			new GDCDialogueSyntax("child",
			[
				new GDCExtendsSyntax(["base"], _location),
				new GDCSwitchSyntax("base", _location),
				new GDCEndSyntax(_location)
			], _location)
		], _location);

		GDCSemanticResult result = new GDCSemanticAnalyzer().Analyze(file);

		Assert.True(result.is_valid);
	}

	[Fact]
	public void ReportsMissingParentAndSwitchTarget()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCExtendsSyntax(["missing"], _location),
				new GDCSwitchSyntax("also_missing", _location)
			], _location)
		], _location);

		GDCSemanticResult result = new GDCSemanticAnalyzer().Analyze(file);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "SEM004");
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "SEM005");
	}

	[Fact]
	public void ReportsSelfInheritanceAndDuplicateParents()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCExtendsSyntax(["start", "base", "base"], _location)
			], _location),
			new GDCDialogueSyntax("base", [], _location)
		], _location);

		GDCSemanticResult result = new GDCSemanticAnalyzer().Analyze(file);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "SEM002");
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "SEM003");
	}

	[Fact]
	public void ReportsIndirectInheritanceCycles()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("first", [new GDCExtendsSyntax(["second"], _location)], _location),
			new GDCDialogueSyntax("second", [new GDCExtendsSyntax(["third"], _location)], _location),
			new GDCDialogueSyntax("third", [new GDCExtendsSyntax(["first"], _location)], _location)
		], _location);

		GDCSemanticResult result = new GDCSemanticAnalyzer().Analyze(file);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "SEM006");
	}
}
