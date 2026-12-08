using Xunit;
using GDC.Core.Language;
using GDC.Core.Language.Syntax;

namespace GDC.Core.Tests.Language;

public sealed class GDCParserTests
{
	[Fact]
	public void ParsesBasicDialogueAndAttachedAutoAdvance()
	{
		const string source = "character Player\n\ndialogue greeting:\n\tsay \"Hello!\"\n\tautoadvance 1.5\n\tspeaker Player\n\twait 3f\n\tend\n";

		GDCParseResult result = new GDCParser().Parse(source);

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		GDCDialogueSyntax dialogue = Assert.Single(result.file!.dialogues);
		Assert.Equal("greeting", dialogue.identifier);
		Assert.Equal(4, dialogue.instructions.Count);
		GDCSaySyntax say = Assert.IsType<GDCSaySyntax>(dialogue.instructions[0]);
		Assert.Equal("Hello!", say.text);
		Assert.Equal(1.5, say.autoAdvance);
		Assert.IsType<GDCSetSpeakerSyntax>(dialogue.instructions[1]);
		GDCWaitSyntax wait = Assert.IsType<GDCWaitSyntax>(dialogue.instructions[2]);
		Assert.Equal(GDCWaitUnitSyntax.FRAMES, wait.unit);
		Assert.Equal(3, wait.duration);
		Assert.IsType<GDCEndSyntax>(dialogue.instructions[3]);
	}

	[Fact]
	public void ParsesSpeakerPrefixedSay()
	{
		GDCParseResult result = new GDCParser().Parse(
			"character Player\ndialogue greeting:\n\tspeaker Player say \"Hello!\"\n\tend\n");

		Assert.True(result.is_valid);
		GDCSaySyntax say = Assert.IsType<GDCSaySyntax>(result.file!.dialogues[0].instructions[0]);
		Assert.Equal("Player", say.speakerOverride);
		Assert.Equal("Hello!", say.text);
	}

	[Fact]
	public void ParsesNestedChoicesAndMultipleParents()
	{
		const string source =
			"character Player\n" +
			"dialogue greeting:\n" +
			"\textends first, second\n" +
			"\tchoice:\n" +
			"\t\t\"Fight!\":\n" +
			"\t\t\tevent begin_fight\n" +
			"\t\t\"Leave\":\n" +
			"\t\t\tsay \"Goodbye.\"\n" +
			"\tend\n";

		GDCParseResult result = new GDCParser().Parse(source);

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		IReadOnlyList<GDCInstructionSyntax> instructions = result.file!.dialogues[0].instructions;
		GDCExtendsSyntax extends = Assert.IsType<GDCExtendsSyntax>(instructions[0]);
		Assert.Equal(new[] { "first", "second" }, extends.parentIdentifiers);
		GDCChoiceSyntax choice = Assert.IsType<GDCChoiceSyntax>(instructions[1]);
		Assert.Equal(2, choice.options.Count);
		Assert.IsType<GDCEventSyntax>(choice.options[0].instructions[0]);
		Assert.IsType<GDCSaySyntax>(choice.options[1].instructions[0]);
	}

	[Fact]
	public void ReportsMissingEnd()
	{
		GDCParseResult result = new GDCParser().Parse("character Player\ndialogue greeting:\n\tsay \"Hello\"\n");

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PAR004");
		Assert.False(result.is_valid);
	}

	[Fact]
	public void ReportsDuplicateDialogueIdentifiers()
	{
		GDCParseResult result = new GDCParser().Parse(
			"character Player\ndialogue greeting:\n\tend\ndialogue greeting:\n\tend\n");

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PAR003");
	}
}
