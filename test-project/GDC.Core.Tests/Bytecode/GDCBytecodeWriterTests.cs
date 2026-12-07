using GDC.Core.Bytecode;
using Xunit;

namespace GDC.Core.Tests.Bytecode;

public class GDCBytecodeWriterTests
{
	[Fact]
	public void Write_EmptyDialogueCollection_WritesValidEmptyFile()
	{
		using MemoryStream stream = new();

		new GDCBytecodeWriter().Write(stream, [], 1);

		Assert.True(stream.CanWrite);
		Assert.Equal(19, stream.Length);

		stream.Position = 0;
		using BinaryReader reader = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
		GDCBytecodeHeader header = GDCBytecodeHeader.Read(reader);
		GDCBytecodeMetadata metadata = GDCBytecodeMetadata.Read(reader);

		Assert.Equal(1, header.bytecodeVersion);
		Assert.Equal(3, header.payloadLength);
		Assert.Equal(0UL, metadata.dialogueCount);
		Assert.Equal(0UL, metadata.instructionDataLength);
		Assert.Equal((byte)0x00, reader.ReadByte());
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

		new GDCBytecodeWriter().Write(stream, [dialogue], GDCBytecodeVersion.CURRENT);

		stream.Position = 0;
		using BinaryReader reader = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);

		GDCBytecodeHeader header = GDCBytecodeHeader.Read(reader);
		GDCBytecodeMetadata metadata = GDCBytecodeMetadata.Read(reader);
		GDCDialogueDirectory directory = GDCDialogueDirectory.Read(reader, metadata.dialogueCount);

		Assert.Equal(GDCBytecodeVersion.CURRENT, header.bytecodeVersion);
		Assert.Equal(stream.Length - 16, header.payloadLength);
		Assert.Equal(1UL, metadata.dialogueCount);
		Assert.Equal(4UL, metadata.instructionDataLength);

		GDCDialogueDirectory.GDCDialogueDirectoryEntry entry = Assert.Single(directory.entries);
		Assert.Equal(0UL, entry.dialogueId);
		Assert.Equal(0UL, entry.instructionOffset);
		Assert.Equal(4UL, entry.instructionLength);

		Assert.Equal((byte)0x01, reader.ReadByte());
		Assert.Equal(GDCStringTable.DIALOGUE_TEXT, reader.ReadByte());
		Assert.Equal((byte)0x05, reader.ReadByte());
		Assert.Equal("Hello", System.Text.Encoding.UTF8.GetString(reader.ReadBytes(5)));

		Assert.Equal((byte)GDCOpcode.Say, reader.ReadByte());
		Assert.Equal(0x00, reader.ReadByte());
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

		new GDCBytecodeWriter().Write(stream, [first, second], 1);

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
				Assert.Equal(1UL, entry.instructionOffset);
				Assert.Equal(4UL, entry.instructionLength);
			});
	}


	[Fact]
	public void Write_UnsupportedBytecodeVersion_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new();

		Assert.Throws<InvalidDataException>(() =>
			new GDCBytecodeWriter().Write(stream, [], GDCBytecodeVersion.CURRENT + 1));
	}

	[Fact]
	public void Write_EndInsideChoiceOption_ThrowsArgumentException()
	{
		using MemoryStream stream = new();
		GDCChoiceInstruction choice = new(
		[
			new GDCChoiceOption("Invalid option", [new GDCEndInstruction()])
		]);
		GDCBytecodeDialogue dialogue = new([choice, new GDCEndInstruction()]);

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeWriter().Write(stream, [dialogue], GDCBytecodeVersion.CURRENT));
	}

	[Fact]
	public void Write_DialogueWithoutEnd_ThrowsArgumentException()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new([new GDCSayInstruction("Hello")]);

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeWriter().Write(stream, [dialogue], 1));
	}

	[Fact]
	public void Write_EmptyDialogue_ThrowsArgumentException()
	{
		using MemoryStream stream = new();
		GDCBytecodeDialogue dialogue = new([]);

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeWriter().Write(stream, [dialogue], 1));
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
			new GDCBytecodeWriter().Write(stream, [dialogue], 1));
	}

	[Fact]
	public void Write_NullStream_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() =>
			new GDCBytecodeWriter().Write(null!, [], 1));
	}

	[Fact]
	public void Write_NullDialogues_ThrowsArgumentNullException()
	{
		using MemoryStream stream = new();

		Assert.Throws<ArgumentNullException>(() =>
			new GDCBytecodeWriter().Write(stream, null!, 1));
	}

	[Fact]
	public void Write_ReadOnlyStream_ThrowsArgumentException()
	{
		using MemoryStream source = new();
		using MemoryStream stream = new(source.ToArray(), writable: false);

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeWriter().Write(stream, [], 1));
	}
}
