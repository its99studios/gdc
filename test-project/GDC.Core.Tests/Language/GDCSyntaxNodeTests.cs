using GDC.Core.Language.Syntax;
using Xunit;

namespace GDC.Core.Tests.Language;

public class GDCSyntaxNodeTests
{
	private static readonly GDCSourceLocation LOCATION = new(2, 4);

	[Fact]
	public void FileSyntax_StoresCharacterAndDialogues()
	{
		GDCDialogueSyntax dialogue = new("intro", [], LOCATION);
		GDCFileSyntax file = new("Player", [dialogue], LOCATION);

		Assert.Equal("Player", file.characterName);
		Assert.Same(dialogue, Assert.Single(file.dialogues));
		Assert.Equal(LOCATION, file.location);
	}

	[Fact]
	public void DialogueSyntax_StoresIdentifierAndInstructions()
	{
		GDCSaySyntax say = new("Hello", null, null, LOCATION);
		GDCDialogueSyntax dialogue = new("intro", [say], LOCATION);

		Assert.Equal("intro", dialogue.identifier);
		Assert.Same(say, Assert.Single(dialogue.instructions));
	}

	[Fact]
	public void SaySyntax_StoresOptionalSpeakerAndAutoAdvance()
	{
		GDCSaySyntax say = new("Hello", "Player", 1.5, LOCATION);

		Assert.Equal("Hello", say.text);
		Assert.Equal("Player", say.speakerOverride);
		Assert.Equal(1.5, say.autoAdvance);
	}

	[Fact]
	public void WaitSyntax_StoresSecondsAndFrames()
	{
		GDCWaitSyntax seconds = new(1.5, GDCWaitUnitSyntax.SECONDS, LOCATION);
		GDCWaitSyntax frames = new(3, GDCWaitUnitSyntax.FRAMES, LOCATION);

		Assert.Equal(1.5, seconds.duration);
		Assert.Equal(GDCWaitUnitSyntax.SECONDS, seconds.unit);
		Assert.Equal(3, frames.duration);
		Assert.Equal(GDCWaitUnitSyntax.FRAMES, frames.unit);
	}

	[Fact]
	public void WaitSyntax_RejectsNonIntegerFrameDurations()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() =>
			new GDCWaitSyntax(1.5, GDCWaitUnitSyntax.FRAMES, LOCATION));
	}

	[Fact]
	public void ChoiceSyntax_StoresNestedOptionInstructions()
	{
		GDCSaySyntax say = new("Selected", null, null, LOCATION);
		GDCChoiceOptionSyntax option = new("Option", [say], LOCATION);
		GDCChoiceSyntax choice = new([option], LOCATION);

		Assert.Same(option, Assert.Single(choice.options));
		Assert.Same(say, Assert.Single(option.instructions));
	}

	[Fact]
	public void FileSyntax_PreservesParentCharacterOrder()
	{
		GDCFileSyntax file = new("Player", [], LOCATION, ["base", "shared"]);

		Assert.Equal(new[] { "base", "shared" }, file.parents);
	}

	[Fact]
	public void InstructionSyntaxNodes_PreserveTheirValues()
	{
		GDCSetSpeakerSyntax speaker = new("Player", LOCATION);
		GDCEventSyntax eventSyntax = new("open_door", LOCATION);
		GDCSwitchSyntax switchSyntax = new("next", LOCATION);
		GDCEndSyntax end = new(LOCATION);

		Assert.Equal("Player", speaker.speakerName);
		Assert.Equal("open_door", eventSyntax.eventName);
		Assert.Equal("next", switchSyntax.dialogueIdentifier);
		Assert.Equal(LOCATION, end.location);
	}

	[Fact]
	public void SourceLocation_RejectsInvalidCoordinates()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new GDCSourceLocation(0, 1));
		Assert.Throws<ArgumentOutOfRangeException>(() => new GDCSourceLocation(1, 0));
	}

	[Fact]
	public void FileSyntax_RejectsNullDialogueEntries()
	{
		Assert.Throws<ArgumentException>(() =>
			new GDCFileSyntax("Player", new GDCDialogueSyntax[] { null! }, LOCATION));
	}
}
