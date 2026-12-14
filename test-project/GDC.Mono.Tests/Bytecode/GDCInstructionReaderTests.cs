using GDC.Mono.Bytecode;
using Xunit;

namespace GDC.Mono.Tests.Bytecode;

public class GDCInstructionReaderTests
{
	[Fact]
	public void Read_EndInstruction_RestoresEnd()
	{
		AssertInstruction([0x00], [], instruction => Assert.IsType<GDCEndInstruction>(instruction));
	}

	[Fact]
	public void Read_SayInstruction_RestoresText()
	{
		AssertInstruction(
			[0x01, 0x00, 0x00],
			[(GDCStringTable.DIALOGUE_TEXT, "Hello")],
			instruction => Assert.Equal("Hello", Assert.IsType<GDCSayInstruction>(instruction).text));
	}

	[Fact]
	public void Read_SayInstruction_RestoresOptionalSpeakerAndAutoAdvance()
	{
		AssertInstruction(
			[0x01, 0x00, 0x03, 0x01, .. BitConverter.GetBytes(1.5f)],
			[(GDCStringTable.DIALOGUE_TEXT, "Hello"), (GDCStringTable.CHARACTER_NAME, "Troy")],
			instruction =>
			{
				GDCSayInstruction say = Assert.IsType<GDCSayInstruction>(instruction);
				Assert.Equal("Hello", say.text);
				Assert.Equal("Troy", say.speaker_override);
				Assert.True(say.has_auto_advance);
				Assert.Equal(1.5f, say.auto_advance_seconds);
			});
	}

	[Theory]
	[InlineData(GDCWaitUnit.Frames)]
	[InlineData(GDCWaitUnit.PhysicsFrames)]
	public void Read_SayInstruction_RestoresFrameBasedAutoAdvance(GDCWaitUnit unit)
	{
		byte flags = (byte)(1 | ((byte)unit << 2));
		AssertInstruction(
			[0x01, 0x00, flags, .. BitConverter.GetBytes(60u)],
			[(GDCStringTable.DIALOGUE_TEXT, "Hello")],
			instruction =>
			{
				GDCSayInstruction say = Assert.IsType<GDCSayInstruction>(instruction);
				Assert.True(say.has_auto_advance);
				Assert.Equal(unit, say.auto_advance_unit);
				Assert.Equal(60u, say.auto_advance_frames);
			});
	}

	[Fact]
	public void Read_SetSpeakerInstruction_RestoresSpeaker()
	{
		AssertInstruction(
			[0x02, 0x00],
			[(GDCStringTable.CHARACTER_NAME, "Troy")],
			instruction => Assert.Equal("Troy", Assert.IsType<GDCSetSpeakerInstruction>(instruction).speaker));
	}

	[Fact]
	public void Read_WaitSecondsInstruction_RestoresDuration()
	{
		AssertInstruction(
			[0x03, (byte)GDCWaitUnit.Seconds, .. BitConverter.GetBytes(1.5f)],
			[],
			instruction =>
			{
				GDCWaitInstruction wait = Assert.IsType<GDCWaitInstruction>(instruction);
				Assert.Equal(GDCWaitUnit.Seconds, wait.unit);
				Assert.Equal(1.5f, wait.seconds);
			});
	}

	[Fact]
	public void Read_WaitFramesInstruction_RestoresDuration()
	{
		AssertInstruction(
			[0x03, (byte)GDCWaitUnit.Frames, .. BitConverter.GetBytes(3u)],
			[],
			instruction =>
			{
				GDCWaitInstruction wait = Assert.IsType<GDCWaitInstruction>(instruction);
				Assert.Equal(GDCWaitUnit.Frames, wait.unit);
				Assert.Equal(3u, wait.frames);
			});
	}

	[Fact]
	public void Read_WaitPhysicsFramesInstruction_RestoresDuration()
	{
		AssertInstruction(
			[0x03, (byte)GDCWaitUnit.PhysicsFrames, .. BitConverter.GetBytes(3u)],
			[],
			instruction =>
			{
				GDCWaitInstruction wait = Assert.IsType<GDCWaitInstruction>(instruction);
				Assert.Equal(GDCWaitUnit.PhysicsFrames, wait.unit);
				Assert.Equal(3u, wait.frames);
			});
	}

	[Fact]
	public void Read_ChoiceInstruction_RestoresNestedInstructions()
	{
		AssertInstruction(
			[
				0x04, 0x01, 0x00, 0x02,
				0x01, 0x01, 0x00,
				0x03, (byte)GDCWaitUnit.Seconds, .. BitConverter.GetBytes(1.5f)
			],
			[(GDCStringTable.DIALOGUE_TEXT, "Choose"), (GDCStringTable.DIALOGUE_TEXT, "Selected")],
			instruction =>
			{
				GDCChoiceInstruction choice = Assert.IsType<GDCChoiceInstruction>(instruction);
				Assert.Single(choice.options);
				Assert.Equal("Choose", choice.options[0].text);
				Assert.Collection(
					choice.options[0].instructions,
					nested => Assert.Equal("Selected", Assert.IsType<GDCSayInstruction>(nested).text),
					nested => Assert.Equal(1.5f, Assert.IsType<GDCWaitInstruction>(nested).seconds));
			});
	}

	[Fact]
	public void Read_EventInstruction_RestoresIdentifier()
	{
		AssertInstruction(
			[0x05, 0x00],
			[(GDCStringTable.EVENT_NAME, "open_door")],
			instruction => Assert.Equal("open_door", Assert.IsType<GDCEventInstruction>(instruction).identifier));
	}

	[Fact]
	public void Read_SwitchInstruction_RestoresDialogueIdentifier()
	{
		AssertInstruction(
			[0x06, 0x00],
			[(GDCStringTable.DIALOGUE_IDENTIFIER, "chapter_two")],
			instruction => Assert.Equal("chapter_two", Assert.IsType<GDCSwitchInstruction>(instruction).dialogue_identifier));
	}

	[Fact]
	public void Read_RejectsUnknownOpcode()
	{
		Assert.Throws<InvalidDataException>(() => Read([0xFF], []));
	}

	[Fact]
	public void Read_RejectsUnknownSayFlags()
	{
		Assert.Throws<InvalidDataException>(() =>
			Read([0x01, 0x00, 0x80], [(GDCStringTable.DIALOGUE_TEXT, "Hello")]));
	}

	[Fact]
	public void Read_RejectsStringWithWrongType()
	{
		Assert.Throws<InvalidDataException>(() =>
			Read([0x01, 0x00, 0x00], [(GDCStringTable.CHARACTER_NAME, "Hello")]));
	}

	[Fact]
	public void Read_RejectsUnknownStringIndex()
	{
		Assert.Throws<InvalidDataException>(() =>
			Read([0x01, 0x01, 0x00], [(GDCStringTable.DIALOGUE_TEXT, "Hello")]));
	}

	[Fact]
	public void Read_EndInsideChoiceOption_RestoresEnd()
	{
		IReadOnlyList<GDCInstruction> instructions = Read(
			[0x04, 0x01, 0x00, 0x01, 0x00],
			[(GDCStringTable.DIALOGUE_TEXT, "Option")]);

		GDCChoiceInstruction choice = Assert.IsType<GDCChoiceInstruction>(Assert.Single(instructions));
		Assert.IsType<GDCEndInstruction>(Assert.Single(choice.options[0].instructions));
	}

	[Fact]
	public void Read_RejectsUnknownWaitUnit()
	{
		Assert.Throws<InvalidDataException>(() => Read([0x03, 0x03], []));
	}

	[Fact]
	public void Read_RejectsInstructionThatCrossesDeclaredDialogueBoundary()
	{
		byte[] data = [0x03, (byte)GDCWaitUnit.Seconds, .. BitConverter.GetBytes(1.0f)];
		Assert.Throws<InvalidDataException>(() => Read(data, [], 2));
	}

	[Fact]
	public void Read_RejectsIncompleteInstructionData()
	{
		Assert.Throws<EndOfStreamException>(() => Read([0x00], [], 2));
	}

	[Fact]
	public void Read_RejectsInstructionThatExceedsDialogueLength()
	{
		Assert.Throws<EndOfStreamException>(() => Read([0x03, (byte)GDCWaitUnit.Seconds], []));
	}

	[Fact]
	public void Read_RejectsNegativeSayAutoAdvanceDuration()
	{
		Assert.Throws<InvalidDataException>(() => Read(
			[0x01, 0x00, 0x01, .. BitConverter.GetBytes(-1.0f)],
			[(GDCStringTable.DIALOGUE_TEXT, "Hello")]));
	}

	[Fact]
	public void Read_RejectsNonFiniteSayAutoAdvanceDuration()
	{
		Assert.Throws<InvalidDataException>(() => Read(
			[0x01, 0x00, 0x01, .. BitConverter.GetBytes(float.NaN)],
			[(GDCStringTable.DIALOGUE_TEXT, "Hello")]));
	}

	[Fact]
	public void Read_RejectsNegativeWaitDuration()
	{
		Assert.Throws<InvalidDataException>(() => Read(
			[0x03, (byte)GDCWaitUnit.Seconds, .. BitConverter.GetBytes(-0.5f)], []));
	}

	[Fact]
	public void Read_RejectsNonFiniteWaitDuration()
	{
		Assert.Throws<InvalidDataException>(() => Read(
			[0x03, (byte)GDCWaitUnit.Seconds, .. BitConverter.GetBytes(float.PositiveInfinity)], []));
	}

	[Fact]
	public void Read_RejectsChoiceOptionCountBeyondSupportedSize()
	{
		Assert.Throws<InvalidDataException>(() => Read(
			[0x04, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x01], []));
	}

	[Fact]
	public void Read_RejectsChoiceInstructionCountBeyondSupportedSize()
	{
		Assert.Throws<InvalidDataException>(() => Read(
			[0x04, 0x01, 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x01],
			[(GDCStringTable.DIALOGUE_TEXT, "Option")]));
	}

	[Fact]
	public void Read_NestedEndInsideChoice_RestoresEnd()
	{
		IReadOnlyList<GDCInstruction> instructions = Read(
			[0x04, 0x01, 0x00, 0x01, 0x04, 0x01, 0x01, 0x01, 0x00],
			[(GDCStringTable.DIALOGUE_TEXT, "Outer"), (GDCStringTable.DIALOGUE_TEXT, "Inner")]);

		GDCChoiceInstruction outerChoice = Assert.IsType<GDCChoiceInstruction>(Assert.Single(instructions));
		GDCChoiceInstruction innerChoice = Assert.IsType<GDCChoiceInstruction>(Assert.Single(outerChoice.options[0].instructions));
		Assert.IsType<GDCEndInstruction>(Assert.Single(innerChoice.options[0].instructions));
	}

	[Fact]
	public void Read_WhenReaderIsNull_ThrowsArgumentNullException()
	{
		GDCStringTable stringTable = new();
		Assert.Throws<ArgumentNullException>(() => new GDCInstructionReader().Read(null!, stringTable, 0));
	}

	[Fact]
	public void Read_WhenStringTableIsNull_ThrowsArgumentNullException()
	{
		using MemoryStream stream = new();
		using BinaryReader reader = new(stream);
		Assert.Throws<ArgumentNullException>(() => new GDCInstructionReader().Read(reader, null!, 0));
	}

	private static void AssertInstruction(
		byte[] instructionData,
		(byte stringType, string value)[] strings,
		Action<GDCInstruction> assertion)
	{
		IReadOnlyList<GDCInstruction> instructions = Read(instructionData, strings);

		var instruction = Assert.Single(instructions);
		assertion(instruction);
	}

	private static IReadOnlyList<GDCInstruction> Read(
		byte[] instructionData,
		(byte stringType, string value)[] strings,
		ulong? declaredLength = null)
	{
		GDCStringTable stringTable = new();

		foreach ((byte stringType, string value) in strings)
			stringTable.Add(stringType, value);

		using MemoryStream stream = new(instructionData);
		using BinaryReader reader = new(stream);

		return new GDCInstructionReader().Read(
			reader,
			stringTable,
			declaredLength ?? (ulong)instructionData.Length);
	}
}
