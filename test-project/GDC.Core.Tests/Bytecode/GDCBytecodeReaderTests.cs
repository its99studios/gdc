using GDC.Core.Bytecode;
using Xunit;

namespace GDC.Core.Tests.Bytecode;

public class GDCBytecodeReaderTests
{
	[Fact]
	public void Read_EmptyFile_ReturnsFileWithNoDialogues()
	{
		using MemoryStream stream = new();
		new GDCBytecodeWriter().Write(stream, [], GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		Assert.Equal(GDCBytecodeVersion.CURRENT, file.bytecodeVersion);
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
		]);
		new GDCBytecodeWriter().Write(stream, [dialogue], GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		Assert.Equal(GDCBytecodeVersion.CURRENT, file.bytecodeVersion);
		GDCBytecodeDialogue result = Assert.Single(file.dialogues);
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
		new GDCBytecodeWriter().Write(stream, [first, second], 1);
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
			[new GDCBytecodeDialogue([choice, new GDCEndInstruction()])],
			1);
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		GDCChoiceInstruction result = Assert.IsType<GDCChoiceInstruction>(
			Assert.IsType<GDCBytecodeDialogue>(Assert.Single(file.dialogues)).instructions[0]);
		GDCChoiceOption option = Assert.Single(result.options);
		Assert.Equal("Continue", option.text);
		Assert.Equal("Nested", Assert.IsType<GDCSayInstruction>(Assert.Single(option.instructions)).text);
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
		new GDCBytecodeWriter().Write(source, [], 1);
		byte[] bytes = source.ToArray()[..^1];
		using MemoryStream stream = new(bytes);

		Assert.Throws<EndOfStreamException>(() => new GDCBytecodeReader().Read(stream));
	}

	[Fact]
	public void Read_TrailingFileData_ThrowsInvalidDataException()
	{
		using MemoryStream source = new();
		new GDCBytecodeWriter().Write(source, [], 1);
		byte[] bytes = [.. source.ToArray(), 0xFF];
		using MemoryStream stream = new(bytes);

		Assert.Throws<InvalidDataException>(() => new GDCBytecodeReader().Read(stream));
	}


	[Fact]
	public void Read_EmptyDialogue_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new();
		byte[] payload = [0x01, 0x00, 0x00, 0x00, 0x00, 0x00];

		using (BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true))
		{
			new GDCBytecodeHeader(1, payload.Length).Write(writer);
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
		new GDCBytecodeWriter().Write(stream, [dialogue], 1);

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
}
