using GDC.Mono.Bytecode;
using GDC.Mono.Language;
using GDC.Mono.Language.Syntax;
using Xunit;

namespace GDC.Mono.Tests.Language;

public sealed class GDCBytecodeLowererTests
{
	private static readonly GDCSourceLocation _location = new(1, 1);

	[Fact]
	public void Lower_MapsEveryTopLevelInstruction()
	{
		GDCFileSyntax file = new(
			"Player",
			[
				new GDCDialogueSyntax("start",
				[
					new GDCSaySyntax("Hello", "Guide", 1.5, _location),
					new GDCSetSpeakerSyntax("Player", _location),
					new GDCWaitSyntax(2.5, GDCWaitUnitSyntax.SECONDS, _location),
					new GDCWaitSyntax(12, GDCWaitUnitSyntax.FRAMES, _location),
					new GDCEventSyntax("door_opened", _location),
					new GDCSwitchSyntax("next", _location),
					new GDCEndSyntax(_location)
				], _location, "Narrator"),
				new GDCDialogueSyntax("next", [new GDCEndSyntax(_location)], _location)
			],
			_location,
			["base", "shared"]);

		GDCBytecodeLoweringResult result = new GDCBytecodeLowerer().Lower(file);

		Assert.True(result.is_valid);
		Assert.Equal(2, result.dialogues.Count);
		Assert.Equal("Narrator", result.dialogues[0].speakerOverride);
		GDCInstruction[] instructions = result.dialogues[0].instructions.ToArray();
		Assert.Collection(instructions,
			instruction =>
			{
				GDCSayInstruction say = Assert.IsType<GDCSayInstruction>(instruction);
				Assert.Equal("Hello", say.text);
				Assert.Equal("Guide", say.speaker_override);
				Assert.True(say.has_auto_advance);
				Assert.Equal(1.5f, say.auto_advance_seconds);
			},
			instruction => Assert.Equal("Player", Assert.IsType<GDCSetSpeakerInstruction>(instruction).speaker),
			instruction =>
			{
				GDCWaitInstruction wait = Assert.IsType<GDCWaitInstruction>(instruction);
				Assert.Equal(GDCWaitUnit.Seconds, wait.unit);
				Assert.Equal(2.5f, wait.seconds);
			},
			instruction =>
			{
				GDCWaitInstruction wait = Assert.IsType<GDCWaitInstruction>(instruction);
				Assert.Equal(GDCWaitUnit.Frames, wait.unit);
				Assert.Equal(12u, wait.frames);
			},
			instruction => Assert.Equal("door_opened", Assert.IsType<GDCEventInstruction>(instruction).identifier),
			instruction => Assert.Equal("next", Assert.IsType<GDCSwitchInstruction>(instruction).dialogue_identifier),
			instruction => Assert.IsType<GDCEndInstruction>(instruction));
	}

	[Fact]
	public void Lower_MapsFrameBasedAutoAdvance()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCSaySyntax("Process", null, 60, _location, GDCWaitUnitSyntax.FRAMES),
				new GDCSaySyntax("Physics", null, 30, _location, GDCWaitUnitSyntax.PHYSICS_FRAMES)
			], _location)
		], _location);

		GDCBytecodeLoweringResult result = new GDCBytecodeLowerer().Lower(file);
		Assert.True(result.is_valid);
		GDCSayInstruction[] says = result.dialogues[0].instructions.Cast<GDCSayInstruction>().ToArray();
		Assert.Collection(says,
			say => { Assert.Equal(GDCWaitUnit.Frames, say.auto_advance_unit); Assert.Equal(60u, say.auto_advance_frames); },
			say => { Assert.Equal(GDCWaitUnit.PhysicsFrames, say.auto_advance_unit); Assert.Equal(30u, say.auto_advance_frames); });
	}

	[Fact]
	public void Lower_MapsPhysicsFrameWait()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCWaitSyntax(3, GDCWaitUnitSyntax.PHYSICS_FRAMES, _location)
			], _location)
		], _location);

		GDCBytecodeLoweringResult result = new GDCBytecodeLowerer().Lower(file);

		Assert.True(result.is_valid);
		GDCWaitInstruction wait = Assert.IsType<GDCWaitInstruction>(
			Assert.Single(result.dialogues[0].instructions));
		Assert.Equal(GDCWaitUnit.PhysicsFrames, wait.unit);
		Assert.Equal(3u, wait.frames);
	}

	[Fact]
	public void Lower_MapsNestedChoicesRecursively()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCChoiceSyntax(
				[
					new GDCChoiceOptionSyntax("First",
					[
						new GDCSaySyntax("Inside", null, null, _location),
						new GDCChoiceSyntax(
						[
							new GDCChoiceOptionSyntax("Nested", [new GDCEventSyntax("selected", _location)], _location)
						], _location)
					], _location),
					new GDCChoiceOptionSyntax("Second", [new GDCWaitSyntax(3, GDCWaitUnitSyntax.FRAMES, _location)], _location)
				], _location),
				new GDCEndSyntax(_location)
			], _location)
		], _location);

		GDCBytecodeLoweringResult result = new GDCBytecodeLowerer().Lower(file);

		Assert.True(result.is_valid);
		Assert.Equal(2, result.dialogues[0].instructions.Count);
		GDCChoiceInstruction choice = Assert.IsType<GDCChoiceInstruction>(result.dialogues[0].instructions[0]);
		Assert.Equal(2, choice.options.Count);
		Assert.IsType<GDCSayInstruction>(choice.options[0].instructions[0]);
		GDCChoiceInstruction nested = Assert.IsType<GDCChoiceInstruction>(choice.options[0].instructions[1]);
		Assert.Equal("selected", Assert.IsType<GDCEventInstruction>(Assert.Single(nested.options[0].instructions)).identifier);
		Assert.Equal(3u, Assert.IsType<GDCWaitInstruction>(Assert.Single(choice.options[1].instructions)).frames);
	}

	[Fact]
	public void Lower_ReportsFloat32OverflowForAutoAdvanceAndWait()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCSaySyntax("Hello", null, double.MaxValue, _location),
				new GDCWaitSyntax(double.MaxValue, GDCWaitUnitSyntax.SECONDS, _location)
			], _location)
		], _location);

		GDCBytecodeLoweringResult result = new GDCBytecodeLowerer().Lower(file);

		Assert.False(result.is_valid);
		Assert.Equal(2, result.diagnostics.Count);
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "LWR003");
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "LWR004");
	}

	[Fact]
	public void Lower_MapsEndInsideChoiceOption()
	{
		GDCFileSyntax file = new("Player",
		[
			new GDCDialogueSyntax("start",
			[
				new GDCChoiceSyntax(
				[
					new GDCChoiceOptionSyntax("Finish", [new GDCEndSyntax(_location)], _location)
				], _location)
			], _location)
		], _location);

		GDCBytecodeLoweringResult result = new GDCBytecodeLowerer().Lower(file);

		Assert.True(result.is_valid);
		GDCChoiceInstruction choice = Assert.IsType<GDCChoiceInstruction>(
			Assert.Single(result.dialogues[0].instructions));
		Assert.IsType<GDCEndInstruction>(Assert.Single(choice.options[0].instructions));
	}

	[Fact]
	public void Lower_NullFile_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCBytecodeLowerer().Lower(null!));
	}
}
