using GDC.Core.Bytecode;
using Xunit;

namespace GDC.Core.Tests.Bytecode;

public class GDCBytecodeReaderTests
{
	[Fact]
	public void Read_EmptyFile_ReturnsFileWithNoDialogues()
	{
		using MemoryStream stream = new();
		new GDCBytecodeWriter().Write(stream, "Alex", [], GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		Assert.Equal(GDCBytecodeVersion.CURRENT, file.bytecodeVersion);
		Assert.Equal("Alex", file.characterName);
		Assert.Empty(file.dialogues);
		Assert.True(stream.CanRead);
	}

	[Fact]
	public void Read_OneDialogue_ReconstructsInstructionsAndStringReferences()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new(
		[
			new GDCSayInstruction("Hello"),
			new GDCEndInstruction()
		], "greeting", "An arbitrary speaker name");
		new GDCBytecodeWriter().Write(stream, "Alex", [dialogue], GDCBytecodeVersion.CURRENT, ["BaseDialogue", "SharedDialogue"]);
		// The dialogue-level override is independent of character identity.
		// It deliberately stores an arbitrary display name.
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		Assert.Equal(GDCBytecodeVersion.CURRENT, file.bytecodeVersion);
		Assert.Equal(new[] { "BaseDialogue", "SharedDialogue" }, file.parents);
		GDCBytecodeDialogue result = Assert.Single(file.dialogues);
		Assert.Equal("greeting", result.identifier);
		Assert.Equal("An arbitrary speaker name", result.speakerOverride);
		Assert.Collection(
			result.instructions,
			instruction =>
			{
				GDCSayInstruction say = Assert.IsType<GDCSayInstruction>(instruction);
				Assert.Equal("Hello", say.text);
			},
			instruction => Assert.IsType<GDCEndInstruction>(instruction));
	}

	[Fact]
	public void Read_MultipleDialogues_UsesDirectoryRanges()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue first = new([new GDCEndInstruction()]);
		GDCBytecodeDialogue second = new(
		[
			new GDCSayInstruction("Second"),
			new GDCEndInstruction()
		]);
		new GDCBytecodeWriter().Write(stream, "Alex", [first, second], GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		Assert.Equal(2, file.dialogues.Count);
		Assert.IsType<GDCEndInstruction>(Assert.Single(file.dialogues[0].instructions));
		Assert.Collection(
			file.dialogues[1].instructions,
			instruction => Assert.Equal("Second", Assert.IsType<GDCSayInstruction>(instruction).text),
			instruction => Assert.IsType<GDCEndInstruction>(instruction));
	}

	[Fact]
	public void Read_Choice_ReconstructsNestedInstructions()
	{
		using MemoryStream stream = new();
		GDCChoiceInstruction choice = new(
		[
			new GDCChoiceOption("Continue", [new GDCSayInstruction("Nested")])
		]);
		new GDCBytecodeWriter().Write(
			stream,
			"Alex",
			[new GDCBytecodeDialogue([choice, new GDCEndInstruction()])],
			GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		GDCChoiceInstruction result = Assert.IsType<GDCChoiceInstruction>(
			Assert.IsType<GDCBytecodeDialogue>(Assert.Single(file.dialogues)).instructions[0]);
		GDCChoiceOption option = Assert.Single(result.options);
		Assert.Equal("Continue", option.text);
		Assert.Equal("Nested", Assert.IsType<GDCSayInstruction>(Assert.Single(option.instructions)).text);
	}

	[Fact]
	public void Read_AllInstructionTypes_ReconstructsCompleteDialogue()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new(
		[
			new GDCSetSpeakerInstruction("Alex"),
			new GDCSayInstruction("Hello")
			{
				speaker_override = "Morgan",
				has_auto_advance = true,
				auto_advance_seconds = 2.5f
			},
			new GDCWaitInstruction(1.25f),
			new GDCWaitInstruction(45u),
			new GDCChoiceInstruction(
			[
				new GDCChoiceOption(
					"Continue",
					[new GDCSetSpeakerInstruction("Alex"), new GDCSayInstruction("Nested dialogue")]),
				new GDCChoiceOption("Leave", [new GDCEventInstruction("LeaveEvent")])
			]),
			new GDCEventInstruction("OpenDoor"),
			new GDCSwitchInstruction("NextDialogue"),
			new GDCEndInstruction()
		], "all_instructions", "Any arbitrary display name");

		new GDCBytecodeWriter().Write(stream, "Alex", [dialogue], GDCBytecodeVersion.CURRENT, ["BaseDialogue", "SharedDialogue"]);
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		Assert.Equal(GDCBytecodeVersion.CURRENT, file.bytecodeVersion);
		Assert.Equal(new[] { "BaseDialogue", "SharedDialogue" }, file.parents);
		GDCBytecodeDialogue result = Assert.Single(file.dialogues);
		Assert.Equal("Any arbitrary display name", result.speakerOverride);
		Assert.Collection(
			result.instructions,
			instruction => Assert.Equal(
				"Alex",
				Assert.IsType<GDCSetSpeakerInstruction>(instruction).speaker),
			instruction =>
			{
				GDCSayInstruction say = Assert.IsType<GDCSayInstruction>(instruction);
				Assert.Equal("Hello", say.text);
				Assert.Equal("Morgan", say.speaker_override);
				Assert.True(say.has_auto_advance);
				Assert.Equal(2.5f, say.auto_advance_seconds);
			},
			instruction =>
			{
				GDCWaitInstruction wait = Assert.IsType<GDCWaitInstruction>(instruction);
				Assert.Equal(GDCWaitUnit.Seconds, wait.unit);
				Assert.Equal(1.25f, wait.seconds);
			},
			instruction =>
			{
				GDCWaitInstruction wait = Assert.IsType<GDCWaitInstruction>(instruction);
				Assert.Equal(GDCWaitUnit.Frames, wait.unit);
				Assert.Equal(45u, wait.frames);
			},
			instruction =>
			{
				GDCChoiceInstruction choice = Assert.IsType<GDCChoiceInstruction>(instruction);
				Assert.Equal(2, choice.options.Count);
				Assert.Equal("Continue", choice.options[0].text);
				Assert.Collection(
					choice.options[0].instructions,
					nested => Assert.Equal(
						"Alex",
						Assert.IsType<GDCSetSpeakerInstruction>(nested).speaker),
					nested => Assert.Equal(
						"Nested dialogue",
						Assert.IsType<GDCSayInstruction>(nested).text));
				Assert.Equal("Leave", choice.options[1].text);
				Assert.Equal(
					"LeaveEvent",
					Assert.IsType<GDCEventInstruction>(Assert.Single(choice.options[1].instructions)).identifier);
			},
			instruction => Assert.Equal(
				"OpenDoor",
				Assert.IsType<GDCEventInstruction>(instruction).identifier),
			instruction => Assert.Equal(
				"NextDialogue",
				Assert.IsType<GDCSwitchInstruction>(instruction).dialogue_identifier),
			instruction => Assert.IsType<GDCEndInstruction>(instruction));
	}

	[Fact]
	public void Read_CharacterNameIndexOutsideStringTable_ThrowsInvalidDataException()
	{
		using MemoryStream source = new();
		new GDCBytecodeWriter().Write(source, "Alex", [], GDCBytecodeVersion.CURRENT);
		byte[] bytes = source.ToArray();
		bytes[18] = 0x7F;
		using MemoryStream malformed = new(bytes);

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(malformed));
	}

	[Fact]
	public void Read_CharacterNameIndexWithWrongStringType_ThrowsInvalidDataException()
	{
		using MemoryStream source = new();
		new GDCBytecodeWriter().Write(
			source,
			"Alex",
			[new GDCBytecodeDialogue([new GDCSayInstruction("Hello"), new GDCEndInstruction()])],
			GDCBytecodeVersion.CURRENT);
		byte[] bytes = source.ToArray();
		bytes[18] = 0x01;
		using MemoryStream malformed = new(bytes);

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(malformed));
	}

	[Fact]
	public void Read_InvalidSignature_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new(new byte[19]);

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(stream));
	}

	[Fact]
	public void Read_TruncatedPayload_ThrowsEndOfStreamException()
	{
		using MemoryStream source = new();
		new GDCBytecodeWriter().Write(source, "Alex", [], GDCBytecodeVersion.CURRENT);
		byte[] bytes = source.ToArray()[..^1];
		using MemoryStream stream = new(bytes);

		Assert.Throws<EndOfStreamException>(() => new GDCBytecodeReader().Read(stream));
	}

	[Fact]
	public void Read_TrailingFileData_ThrowsInvalidDataException()
	{
		using MemoryStream source = new();
		new GDCBytecodeWriter().Write(source, "Alex", [], GDCBytecodeVersion.CURRENT);
		byte[] bytes = [.. source.ToArray(), 0xFF];
		using MemoryStream stream = new(bytes);

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(stream));
	}


	[Fact]
	public void Read_OverlappingDialogueRanges_ThrowsInvalidDataException()
	{
		byte[] bytes = CreateTwoDialogueFile();
		// The second entry's instruction offset is at byte 28.
		bytes[28] = 0x00;
		using MemoryStream stream = new(bytes);

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(stream));
	}

	[Fact]
	public void Read_GappedDialogueRanges_ThrowsInvalidDataException()
	{
		byte[] bytes = CreateTwoDialogueFile();
		bytes[28] = 0x02;
		using MemoryStream stream = new(bytes);

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(stream));
	}

	[Fact]
	public void Read_DialogueRangeBeyondInstructionData_ThrowsInvalidDataException()
	{
		byte[] bytes = CreateTwoDialogueFile();
		// The second dialogue begins at offset 1; increase its length from 1 to 2.
		bytes[29] = 0x02;
		using MemoryStream stream = new(bytes);

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(stream));
	}

	private static byte[] CreateTwoDialogueFile()
	{
		using MemoryStream stream = new();
		new GDCBytecodeWriter().Write(
			stream,
			"Alex",
			[
				new GDCBytecodeDialogue([new GDCEndInstruction()]),
				new GDCBytecodeDialogue([new GDCEndInstruction()])
			],
			GDCBytecodeVersion.CURRENT);
		return stream.ToArray();
	}

	[Fact]
	public void Read_RejectsNegativeHeaderVersion()
	{
		using MemoryStream stream = CreateFileWithHeader(-1, 0);
		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(stream));
	}

	[Fact]
	public void Read_RejectsPayloadLengthBeyondSupportedSize()
	{
		using MemoryStream stream = CreateFileWithHeader(GDCBytecodeVersion.CURRENT, (long)int.MaxValue + 1);
		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(stream));
	}

	private static MemoryStream CreateFileWithHeader(int bytecodeVersion, long payloadLength)
	{
		MemoryStream stream = new();
		using (BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true))
		{
			writer.Write(System.Text.Encoding.ASCII.GetBytes(GDCBytecodeHeader.MAGIC_SIGNATURE));
			writer.Write(bytecodeVersion);
			writer.Write(payloadLength);
		}
		stream.Position = 0;
		return stream;
	}

	[Fact]
	public void Read_EmptyDialogue_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new();
		byte[] payload = [0x01, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x02, 0x01, 0x01, 0x41, 0x03, 0x05, 0x73, 0x74, 0x61, 0x72, 0x74];

		using (BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true))
		{
			new GDCBytecodeHeader(GDCBytecodeVersion.CURRENT, payload.Length).Write(writer);
			writer.Write(payload);
		}

		stream.Position = 0;

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(stream));
	}

	[Fact]
	public void Read_EndBeforeLastInstruction_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new(
		[
			new GDCSayInstruction("Before"),
			new GDCEndInstruction()
		]);
		new GDCBytecodeWriter().Write(stream, "Alex", [dialogue], GDCBytecodeVersion.CURRENT);

		byte[] bytes = stream.ToArray();
		// The dialogue's first opcode is at the final byte of the header plus
		// metadata, directory, and string-table sections. Replacing it with End
		// makes the remaining instruction bytes occur after the terminator.
		// The reader must reject this malformed dialogue.
		int instructionStart = bytes.Length - 4;
		bytes[instructionStart] = (byte)GDCOpcode.End;
		using MemoryStream malformed = new(bytes);

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(malformed));
	}

	[Fact]
	public void Read_NullStream_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCBytecodeReader().Read(null!));
	}

	[Fact]
	public void Read_UnreadableStream_ThrowsArgumentException()
	{
		using MemoryStream source = new();
		using MemoryStream stream = new(source.ToArray(), writable: false);

		// A read-only MemoryStream is readable, so use a write-only stream instead.
		using MemoryStream destination = new();
		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeReader().Read(new WriteOnlyStream()));
	}

	private sealed class WriteOnlyStream : MemoryStream
	{
		public override bool CanRead => false;
	}
	[Fact]
	public void Read_ReturnedDialogueCollectionsCannotBeModifiedThroughExposedInterfaces()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new([new GDCEndInstruction()], "greeting");
		new GDCBytecodeWriter().Write(stream, "Alex", [dialogue], GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);
		GDCBytecodeDialogue result = Assert.Single(file.dialogues);

		Assert.IsNotType<List<GDCBytecodeDialogue>>(file.dialogues);
		Assert.IsNotType<List<GDCInstruction>>(result.instructions);
		Assert.Single(result.instructions);
	}

}
