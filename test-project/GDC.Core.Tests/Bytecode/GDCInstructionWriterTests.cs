using GDC.Core.Bytecode;
using Xunit;

namespace GDC.Core.Tests.Bytecode;

public class GDCInstructionWriterTests
{
	[Fact]
	public void Write_EndInstruction_WritesEndOpcode()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		instructionWriter.Write(binaryWriter, new GDCEndInstruction(), stringTable);

		Assert.Equal([(byte)GDCOpcode.End], stream.ToArray());
	}

	[Fact]
	public void Write_SayInstruction_WritesTextIndexAndNoFlags()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		GDCSayInstruction instruction = new("Hello");

		instructionWriter.Write(binaryWriter, instruction, stringTable);

		Assert.Equal([(byte)GDCOpcode.Say, 0x00, 0x00], stream.ToArray());
		Assert.Equal(1, stringTable.count);
	}

	[Fact]
	public void Write_SayInstructionWithSpeaker_WritesSpeakerIndexAndFlag()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		GDCSayInstruction instruction = new("Hello", "Troy");

		instructionWriter.Write(binaryWriter, instruction, stringTable);

		Assert.Equal([(byte)GDCOpcode.Say, 0x00, 0x02, 0x01], stream.ToArray());
		Assert.Equal(2, stringTable.count);
	}

	[Fact]
	public void Write_SayInstructionWithAutoAdvance_WritesDurationAndFlag()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		GDCSayInstruction instruction = new("Hello")
		{
			has_auto_advance = true,
			auto_advance_seconds = 1.5f
		};

		instructionWriter.Write(binaryWriter, instruction, stringTable);

		byte[] expected = [(byte)GDCOpcode.Say, 0x00, 0x01, .. BitConverter.GetBytes(1.5f)];
		Assert.Equal(expected, stream.ToArray());
	}

	[Fact]
	public void Write_SayInstructionWithBothOptionalFields_WritesBothFields()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		GDCSayInstruction instruction = new("Hello", "Troy")
		{
			has_auto_advance = true,
			auto_advance_seconds = 2.5f
		};

		instructionWriter.Write(binaryWriter, instruction, stringTable);

		byte[] expected = [
			(byte)GDCOpcode.Say,
			0x00,
			0x03,
			0x01,
			.. BitConverter.GetBytes(2.5f)
		];
		Assert.Equal(expected, stream.ToArray());
	}

	[Fact]
	public void Write_SetSpeakerInstruction_WritesCharacterNameIndex()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		GDCSetSpeakerInstruction instruction = new("Troy");

		instructionWriter.Write(binaryWriter, instruction, stringTable);

		Assert.Equal([(byte)GDCOpcode.SetSpeaker, 0x00], stream.ToArray());
		Assert.Equal(1, stringTable.count);
	}

	[Fact]
	public void Write_SetSpeakerInstruction_ReusesExistingCharacterNameIndex()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		stringTable.Add(GDCStringTable.CHARACTER_NAME, "Troy");
		GDCSetSpeakerInstruction instruction = new("Troy");

		instructionWriter.Write(binaryWriter, instruction, stringTable);

		Assert.Equal([(byte)GDCOpcode.SetSpeaker, 0x00], stream.ToArray());
		Assert.Equal(1, stringTable.count);
	}

	[Fact]
	public void Write_WaitSecondsInstruction_WritesFloat32Duration()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		instructionWriter.Write(binaryWriter, new GDCWaitInstruction(1.5f), stringTable);

		byte[] expected = [
			(byte)GDCOpcode.Wait,
			(byte)GDCWaitUnit.Seconds,
			.. BitConverter.GetBytes(1.5f)
		];
		Assert.Equal(expected, stream.ToArray());
	}

	[Fact]
	public void Write_WaitFramesInstruction_WritesUInt32Duration()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		instructionWriter.Write(binaryWriter, new GDCWaitInstruction(3u), stringTable);

		byte[] expected = [
			(byte)GDCOpcode.Wait,
			(byte)GDCWaitUnit.Frames,
			.. BitConverter.GetBytes(3u)
		];
		Assert.Equal(expected, stream.ToArray());
	}

	[Fact]
	public void Write_WaitZeroFramesInstruction_WritesZeroDuration()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		instructionWriter.Write(binaryWriter, new GDCWaitInstruction(0u), stringTable);

		byte[] expected = [
			(byte)GDCOpcode.Wait,
			(byte)GDCWaitUnit.Frames,
			0x00, 0x00, 0x00, 0x00
		];
		Assert.Equal(expected, stream.ToArray());
	}

	[Fact]
	public void Write_ChoiceInstruction_WritesOptionAndNestedInstructionCounts()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		GDCChoiceInstruction instruction = new(
		[
			new GDCChoiceOption(
				"Choose me",
				[
					new GDCSayInstruction("Selected"),
					new GDCWaitInstruction(1.5f)
				])
		]);

		instructionWriter.Write(binaryWriter, instruction, stringTable);

		byte[] expected = [
			(byte)GDCOpcode.Choice,
			0x01,
			0x00,
			0x02,
			(byte)GDCOpcode.Say,
			0x01,
			0x00,
			(byte)GDCOpcode.Wait,
			(byte)GDCWaitUnit.Seconds,
			.. BitConverter.GetBytes(1.5f)
		];

		Assert.Equal(expected, stream.ToArray());
		Assert.Equal(2, stringTable.count);
	}

	[Fact]
	public void Write_ChoiceInstructionWithNoOptions_WritesZeroOptionCount()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		instructionWriter.Write(binaryWriter, new GDCChoiceInstruction(), stringTable);

		Assert.Equal([(byte)GDCOpcode.Choice, 0x00], stream.ToArray());
		Assert.Equal(0, stringTable.count);
	}

	[Fact]
	public void Write_EventInstruction_WritesEventNameIndex()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		instructionWriter.Write(binaryWriter, new GDCEventInstruction("open_door"), stringTable);

		Assert.Equal([(byte)GDCOpcode.Event, 0x00], stream.ToArray());
		Assert.Equal(1, stringTable.count);
	}

	[Fact]
	public void Write_EventInstruction_ReusesExistingEventNameIndex()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		stringTable.Add(GDCStringTable.EVENT_NAME, "open_door");

		instructionWriter.Write(binaryWriter, new GDCEventInstruction("open_door"), stringTable);

		Assert.Equal([(byte)GDCOpcode.Event, 0x00], stream.ToArray());
		Assert.Equal(1, stringTable.count);
	}

	[Fact]
	public void Write_SwitchInstruction_WritesDialogueIdentifierIndex()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		instructionWriter.Write(binaryWriter, new GDCSwitchInstruction("chapter_two"), stringTable);

		Assert.Equal([(byte)GDCOpcode.Switch, 0x00], stream.ToArray());
		Assert.Equal(1, stringTable.count);
	}

	[Fact]
	public void Write_SwitchInstruction_ReusesExistingDialogueIdentifierIndex()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		stringTable.Add(GDCStringTable.DIALOGUE_IDENTIFIER, "chapter_two");

		instructionWriter.Write(binaryWriter, new GDCSwitchInstruction("chapter_two"), stringTable);

		Assert.Equal([(byte)GDCOpcode.Switch, 0x00], stream.ToArray());
		Assert.Equal(1, stringTable.count);
	}

	[Fact]
	public void Write_ExtendsInstruction_WritesMultipleParentIndicesInOrder()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		instructionWriter.Write(
			binaryWriter,
			new GDCExtendsInstruction(["base_dialogue", "shared_dialogue"]),
			stringTable);

		Assert.Equal(
			[(byte)GDCOpcode.Extends, 0x02, 0x00, 0x01],
			stream.ToArray());
		Assert.Equal(2, stringTable.count);
	}

	[Fact]
	public void Write_ExtendsInstructionWithNoParents_WritesZeroParentCount()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		instructionWriter.Write(binaryWriter, new GDCExtendsInstruction(), stringTable);

		Assert.Equal([(byte)GDCOpcode.Extends, 0x00], stream.ToArray());
		Assert.Equal(0, stringTable.count);
	}

	[Fact]
	public void Write_ExtendsInstruction_ReusesDialogueIdentifierIndices()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();
		stringTable.Add(GDCStringTable.DIALOGUE_IDENTIFIER, "base_dialogue");

		instructionWriter.Write(
			binaryWriter,
			new GDCExtendsInstruction(["base_dialogue", "shared_dialogue"]),
			stringTable);

		Assert.Equal(
			[(byte)GDCOpcode.Extends, 0x02, 0x00, 0x01],
			stream.ToArray());
		Assert.Equal(2, stringTable.count);
	}

	[Fact]
	public void Write_UnsupportedInstruction_ThrowsNotSupportedExceptionWithoutWriting()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();
		GDCStringTable stringTable = new();

		Assert.Throws<NotSupportedException>(() =>
			instructionWriter.Write(binaryWriter, new UnsupportedInstruction(), stringTable));

		Assert.Empty(stream.ToArray());
	}

	[Fact]
	public void Write_NullWriter_ThrowsArgumentNullException()
	{
		GDCInstructionWriter instructionWriter = new();

		Assert.Throws<ArgumentNullException>(() =>
			instructionWriter.Write(null!, new GDCEndInstruction(), new GDCStringTable()));
	}

	[Fact]
	public void Write_NullInstruction_ThrowsArgumentNullException()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();

		Assert.Throws<ArgumentNullException>(() =>
			instructionWriter.Write(binaryWriter, null!, new GDCStringTable()));
	}

	[Fact]
	public void Write_NullStringTable_ThrowsArgumentNullException()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();

		Assert.Throws<ArgumentNullException>(() =>
			instructionWriter.Write(binaryWriter, new GDCEndInstruction(), null!));
	}

	private sealed class UnsupportedInstruction : GDCInstruction
	{
	}
}
