using GDC.Mono.Bytecode;
using Xunit;
using GDC.Mono.Language;
using GDC.Mono.Language.Syntax;

namespace GDC.Mono.Tests.Language;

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

	[Theory]
	[InlineData("autoadvance 1.5", GDCWaitUnitSyntax.SECONDS, 1.5)]
	[InlineData("autoadvance 60f", GDCWaitUnitSyntax.FRAMES, 60)]
	[InlineData("autoadvance 60pf", GDCWaitUnitSyntax.PHYSICS_FRAMES, 60)]
	public void ParsesAutoAdvanceUnits(string command, GDCWaitUnitSyntax expectedUnit, double expectedDuration)
	{
		GDCParseResult result = new GDCParser().Parse(
			$"character Player\ndialogue greeting:\n\tsay \"Hello!\"\n\t{command}\n\tend\n");

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		GDCSaySyntax say = Assert.IsType<GDCSaySyntax>(result.file!.dialogues[0].instructions[0]);
		Assert.Equal(expectedUnit, say.autoAdvanceUnit);
		Assert.Equal(expectedDuration, say.autoAdvance);
	}

	[Fact]
	public void ParsesPhysicsFrameWait()
	{
		GDCParseResult result = new GDCParser().Parse(
			"character Player\ndialogue greeting:\n\twait 3pf\n\tend\n");

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		IReadOnlyList<GDCInstructionSyntax> instructions = result.file!.dialogues[0].instructions;
		GDCWaitSyntax wait = Assert.IsType<GDCWaitSyntax>(instructions[0]);
		Assert.IsType<GDCEndSyntax>(instructions[1]);
		Assert.Equal(2, instructions.Count);
		Assert.Equal(GDCWaitUnitSyntax.PHYSICS_FRAMES, wait.unit);
		Assert.Equal(3, wait.duration);
	}

	[Fact]
	public void ParsesUnsuffixedWaitAsSecondsAndLowersItAsSeconds()
	{
		GDCParseResult result = new GDCParser().Parse(
			"character Player\ndialogue greeting:\n\twait 2.5\n\tend\n");

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		GDCWaitSyntax wait = Assert.IsType<GDCWaitSyntax>(result.file!.dialogues[0].instructions[0]);
		Assert.Equal(GDCWaitUnitSyntax.SECONDS, wait.unit);
		Assert.Equal(2.5, wait.duration);

		GDCBytecodeLoweringResult lowering = new GDCBytecodeLowerer().Lower(result.file);

		Assert.True(lowering.is_valid, string.Join(Environment.NewLine, lowering.diagnostics.Select(d => d.message)));
		GDCWaitInstruction bytecodeWait = Assert.IsType<GDCWaitInstruction>(
			lowering.dialogues[0].instructions[0]);
		Assert.IsType<GDCEndInstruction>(lowering.dialogues[0].instructions[1]);
		Assert.Equal(GDCWaitUnit.Seconds, bytecodeWait.unit);
		Assert.Equal(2.5f, bytecodeWait.seconds);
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
			"extends first, second\n" +
			"character Player\n" +
			"dialogue greeting as Narrator:\n" +
			"\tchoice:\n" +
			"\t\t\"Fight!\":\n" +
			"\t\t\tevent begin_fight\n" +
			"\t\t\"Leave\":\n" +
			"\t\t\tsay \"Goodbye.\"\n" +
			"\tend\n";

		GDCParseResult result = new GDCParser().Parse(source);

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		Assert.Equal(new[] { "first", "second" }, result.file!.parents);
		GDCDialogueSyntax dialogue = Assert.Single(result.file.dialogues);
		Assert.Equal("Narrator", dialogue.speakerOverride);
		IReadOnlyList<GDCInstructionSyntax> instructions = dialogue.instructions;
		GDCChoiceSyntax choice = Assert.IsType<GDCChoiceSyntax>(instructions[0]);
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

	[Fact]
	public void RecoversFromUnexpectedTopLevelContentAndParsesFollowingDialogue()
	{
		const string source = """
character Player
unexpected_content
dialogue greeting:
	end
""";

		GDCParseResult result = new GDCParser().Parse(source);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PAR002");
		Assert.Single(result.file!.dialogues);
		Assert.Equal("greeting", result.file.dialogues[0].identifier);
	}

	[Fact]
	public void RecoversFromMalformedChoiceOptionAndParsesFollowingOption()
	{
		const string source = """
character Player
dialogue greeting:
	choice:
		invalid_option
		"Continue":
			say "Hello"
	end
""";

		GDCParseResult result = new GDCParser().Parse(source);

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "PAR014");
		GDCChoiceSyntax choice = Assert.IsType<GDCChoiceSyntax>(
			result.file!.dialogues[0].instructions[0]);
		GDCChoiceOptionSyntax option = Assert.Single(choice.options);
		Assert.Equal("Continue", option.text);
		Assert.IsType<GDCSaySyntax>(Assert.Single(option.instructions));
	}

	[Fact]
	public void ParsesEndInsideChoiceOption()
	{
		const string source = """
character Player
dialogue greeting:
	choice:
		"Continue":
			end
			say "Unreachable"
	end
""";

		GDCParseResult result = new GDCParser().Parse(source);

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		GDCChoiceSyntax choice = Assert.IsType<GDCChoiceSyntax>(
			result.file!.dialogues[0].instructions[0]);
		GDCChoiceOptionSyntax option = Assert.Single(choice.options);
		Assert.Collection(option.instructions,
			instruction => Assert.IsType<GDCEndSyntax>(instruction),
			instruction => Assert.IsType<GDCSaySyntax>(instruction));
		Assert.IsType<GDCEndSyntax>(result.file.dialogues[0].instructions[^1]);
	}
}
