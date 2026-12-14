using GDC.Mono.Bytecode;
using Xunit;

namespace GDC.Mono.Tests.Bytecode;

public class GDCBytecodeWriterTests
{
	[Fact]
	public void Write_EmptyDialogueCollection_WritesValidEmptyFile()
	{
		using MemoryStream stream = new();

		new GDCBytecodeWriter().Write(stream, "Alex", [], GDCBytecodeVersion.CURRENT);

		Assert.True(stream.CanWrite);
		Assert.True(stream.Length > 19);

		stream.Position = 0;
		using BinaryReader reader = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
		GDCBytecodeHeader header = GDCBytecodeHeader.Read(reader);
		GDCBytecodeMetadata metadata = GDCBytecodeMetadata.Read(reader);

		Assert.Equal(GDCBytecodeVersion.CURRENT, header.bytecodeVersion);
		Assert.True(header.payloadLength > 3);
		Assert.Equal(0UL, metadata.dialogueCount);
		Assert.Equal(0UL, metadata.instructionDataLength);
		Assert.Equal(0UL, metadata.characterNameStringIndex);
		GDCStringTable stringTable = GDCStringTable.Read(reader);
		Assert.Equal(1, stringTable.count);
		Assert.Equal("Alex", stringTable.Get(0));
		Assert.Equal(GDCStringTable.CHARACTER_NAME, stringTable.GetStringType(0));
		Assert.Equal(stream.Length, stream.Position);
	}

	[Fact]
	public void Write_OneDialogue_WritesHeaderDirectoryStringTableAndInstructionsInOrder()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new(
		[
			new GDCSayInstruction("Hello"),
			new GDCEndInstruction()
		]);

		new GDCBytecodeWriter().Write(stream, "Alex", [dialogue], GDCBytecodeVersion.CURRENT);

		stream.Position = 0;
		using BinaryReader reader = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);

		GDCBytecodeHeader header = GDCBytecodeHeader.Read(reader);
		GDCBytecodeMetadata metadata = GDCBytecodeMetadata.Read(reader);
		GDCDialogueDirectory directory = GDCDialogueDirectory.Read(reader, metadata.dialogueCount);

		Assert.Equal(GDCBytecodeVersion.CURRENT, header.bytecodeVersion);
		Assert.Equal(stream.Length - 16, header.payloadLength);
		Assert.Equal(1UL, metadata.dialogueCount);
		Assert.Equal(4UL, metadata.instructionDataLength);
		Assert.Equal(0UL, metadata.characterNameStringIndex);

		GDCDialogueDirectory.GDCDialogueDirectoryEntry entry = Assert.Single(directory.entries);
		Assert.Equal(0UL, entry.dialogueId);
		Assert.Equal(1UL, entry.dialogueIdentifierStringIndex);
		Assert.Equal(0UL, entry.instructionOffset);
		Assert.Equal(4UL, entry.instructionLength);

		GDCStringTable stringTable = GDCStringTable.Read(reader);
		Assert.Equal("Alex", stringTable.Get(0));
		Assert.Equal(GDCStringTable.CHARACTER_NAME, stringTable.GetStringType(0));

		Assert.Equal((byte)GDCOpcode.Say, reader.ReadByte());
		Assert.Equal(0x02, reader.ReadByte());
		Assert.Equal(0x00, reader.ReadByte());
		Assert.Equal((byte)GDCOpcode.End, reader.ReadByte());
		Assert.Equal(stream.Length, stream.Position);
	}

	[Fact]
	public void Write_MultipleDialogues_UsesInstructionOffsetsRelativeToInstructionSection()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue first = new([new GDCEndInstruction()]);
		GDCBytecodeDialogue second = new([new GDCSayInstruction("Second"), new GDCEndInstruction()]);

		new GDCBytecodeWriter().Write(stream, "Alex", [first, second], GDCBytecodeVersion.CURRENT);

		stream.Position = 16;
		using BinaryReader reader = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
		GDCBytecodeMetadata metadata = GDCBytecodeMetadata.Read(reader);
		GDCDialogueDirectory directory = GDCDialogueDirectory.Read(reader, metadata.dialogueCount);

		Assert.Equal(2UL, metadata.dialogueCount);
		Assert.Equal(5UL, metadata.instructionDataLength);
		Assert.Collection(
			directory.entries,
			entry =>
			{
				Assert.Equal(0UL, entry.dialogueId);
				Assert.Equal(0UL, entry.instructionOffset);
				Assert.Equal(1UL, entry.instructionLength);
			},
			entry =>
			{
				Assert.Equal(1UL, entry.dialogueId);
				Assert.Equal(2UL, entry.dialogueIdentifierStringIndex);
				Assert.Equal(1UL, entry.instructionOffset);
				Assert.Equal(4UL, entry.instructionLength);
			});
	}


	[Fact]
	public void Write_EmptyCharacterName_ThrowsArgumentException()
	{
		using MemoryStream stream = new();

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeWriter().Write(stream, " ", [], GDCBytecodeVersion.CURRENT));
	}

	[Fact]
	public void Write_UnsupportedBytecodeVersion_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new();

		Assert.Throws<InvalidDataException>(() =>
			new GDCBytecodeWriter().Write(stream, "Alex", [], GDCBytecodeVersion.CURRENT + 1));
	}

	[Fact]
	public void Write_EndInsideChoiceOption_RoundTripsThroughReader()
	{
		using MemoryStream stream = new();
		GDCChoiceInstruction choice = new(
		[
			new GDCChoiceOption("Invalid option", [new GDCEndInstruction()])
		]);
		GDCBytecodeDialogue dialogue = new([choice, new GDCEndInstruction()]);

		new GDCBytecodeWriter().Write(stream, "Alex", [dialogue], GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeFile restored = new GDCBytecodeReader().Read(stream);
		GDCChoiceInstruction restoredChoice = Assert.IsType<GDCChoiceInstruction>(restored.dialogues[0].instructions[0]);
		Assert.IsType<GDCEndInstruction>(Assert.Single(restoredChoice.options[0].instructions));
	}

	[Fact]
	public void Write_DialogueWithoutEnd_ThrowsArgumentException()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new([new GDCSayInstruction("Hello")]);

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeWriter().Write(stream, "Alex", [dialogue], GDCBytecodeVersion.CURRENT));
	}

	[Fact]
	public void Write_EmptyDialogue_ThrowsArgumentException()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new([]);

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeWriter().Write(stream, "Alex", [dialogue], GDCBytecodeVersion.CURRENT));
	}

	[Fact]
	public void Write_EndBeforeLastInstruction_ThrowsArgumentException()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new(
		[
			new GDCEndInstruction(),
			new GDCSayInstruction("After end"),
			new GDCEndInstruction()
		]);

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeWriter().Write(stream, "Alex", [dialogue], GDCBytecodeVersion.CURRENT));
	}

	[Fact]
	public void Write_NullStream_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() =>
			new GDCBytecodeWriter().Write(null!, "Alex", [], GDCBytecodeVersion.CURRENT));
	}

	[Fact]
	public void Write_NullDialogues_ThrowsArgumentNullException()
	{
		using MemoryStream stream = new();

		Assert.Throws<ArgumentNullException>(() =>
			new GDCBytecodeWriter().Write(stream, "Alex", null!, GDCBytecodeVersion.CURRENT));
	}

	[Fact]
	public void Write_ReadOnlyStream_ThrowsArgumentException()
	{
		using MemoryStream source = new();
		using MemoryStream stream = new(source.ToArray(), writable: false);

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeWriter().Write(stream, "Alex", [], GDCBytecodeVersion.CURRENT));
	}
}
