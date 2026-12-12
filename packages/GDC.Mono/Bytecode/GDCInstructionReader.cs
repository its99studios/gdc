namespace GDC.Mono.Bytecode;

public class GDCInstructionReader
{
	public IReadOnlyList<GDCInstruction> Read(
		BinaryReader reader,
		GDCStringTable stringTable,
		ulong instructionDataLength)
	{
		ArgumentNullException.ThrowIfNull(reader);
		ArgumentNullException.ThrowIfNull(stringTable);

		Stream stream = reader.BaseStream;

		if (!stream.CanRead || !stream.CanSeek)
			throw new ArgumentException("The instruction stream must be readable and seekable.", nameof(reader));

		if (instructionDataLength > long.MaxValue)
			throw new InvalidDataException("The instruction data exceeds the supported length.");

		long startPosition = stream.Position;
		long endPosition;

		try
		{
			endPosition = checked(startPosition + (long)instructionDataLength);
		}
		catch (OverflowException exception)
		{
			throw new InvalidDataException("The instruction data length exceeds the stream range.", exception);
		}

		if (endPosition > stream.Length)
			throw new EndOfStreamException("The instruction data is incomplete.");

		List<GDCInstruction> instructions = [];

		while (stream.Position < endPosition)
			instructions.Add(ReadInstruction(reader, stringTable));

		if (stream.Position != endPosition)
			throw new InvalidDataException("An instruction extends beyond its dialogue's instruction data.");

		return instructions;
	}

	private static GDCInstruction ReadInstruction(
		BinaryReader reader,
		GDCStringTable stringTable)
	{
		GDCOpcode opcode = (GDCOpcode)reader.ReadByte();

		return opcode switch
		{
			GDCOpcode.End => new GDCEndInstruction(),
			GDCOpcode.Say => ReadSay(reader, stringTable),
			GDCOpcode.SetSpeaker => ReadSetSpeaker(reader, stringTable),
			GDCOpcode.Wait => ReadWait(reader),
			GDCOpcode.Choice => ReadChoice(reader, stringTable),
			GDCOpcode.Event => ReadEvent(reader, stringTable),
			GDCOpcode.Switch => ReadSwitch(reader, stringTable),
			_ => throw new InvalidDataException($"Unknown instruction opcode: 0x{(byte)opcode:X2}.")
		};
	}

	private static GDCSayInstruction ReadSay(
		BinaryReader reader,
		GDCStringTable stringTable)
	{
		string text = ReadString(reader, stringTable, GDCStringTable.DIALOGUE_TEXT);
		byte flags = reader.ReadByte();

		if ((flags & 0xF0) != 0)
			throw new InvalidDataException($"The Say instruction contains unknown flags: 0x{flags:X2}.");

		string speakerOverride = (flags & (1 << 1)) != 0
			? ReadString(reader, stringTable, GDCStringTable.CHARACTER_NAME)
			: string.Empty;

		bool hasAutoAdvance = (flags & (1 << 0)) != 0;
		GDCWaitUnit autoAdvanceUnit = (GDCWaitUnit)((flags >> 2) & 0x03);

		if (!hasAutoAdvance && autoAdvanceUnit != GDCWaitUnit.Seconds)
			throw new InvalidDataException("The Say instruction specifies an auto-advance unit without an auto-advance duration.");
		if (autoAdvanceUnit is not (GDCWaitUnit.Seconds or GDCWaitUnit.Frames or GDCWaitUnit.PhysicsFrames))
			throw new InvalidDataException($"Unknown Say auto-advance time unit: 0x{(byte)autoAdvanceUnit:X2}.");

		float autoAdvanceSeconds = 0.0f;
		uint autoAdvanceFrames = 0;
		if (hasAutoAdvance)
		{
			if (autoAdvanceUnit == GDCWaitUnit.Seconds)
			{
				autoAdvanceSeconds = reader.ReadSingle();
				if (!float.IsFinite(autoAdvanceSeconds) || autoAdvanceSeconds < 0.0f)
					throw new InvalidDataException("The Say instruction contains an invalid auto-advance duration.");
			}
			else
				autoAdvanceFrames = reader.ReadUInt32();
		}

		return new GDCSayInstruction(text, speakerOverride)
		{
			has_auto_advance = hasAutoAdvance,
			auto_advance_unit = autoAdvanceUnit,
			auto_advance_seconds = autoAdvanceSeconds,
			auto_advance_frames = autoAdvanceFrames
		};
	}

	private static GDCSetSpeakerInstruction ReadSetSpeaker(
		BinaryReader reader,
		GDCStringTable stringTable)
	{
		return new GDCSetSpeakerInstruction(
			ReadString(reader, stringTable, GDCStringTable.CHARACTER_NAME));
	}

	private static GDCWaitInstruction ReadWait(BinaryReader reader)
	{
		GDCWaitUnit unit = (GDCWaitUnit)reader.ReadByte();

		return unit switch
		{
			GDCWaitUnit.Seconds => ReadWaitSeconds(reader),
			GDCWaitUnit.Frames => new GDCWaitInstruction(reader.ReadUInt32()),
			GDCWaitUnit.PhysicsFrames => new GDCWaitInstruction(reader.ReadUInt32(), GDCWaitUnit.PhysicsFrames),
			_ => throw new InvalidDataException($"Unknown Wait time unit: 0x{(byte)unit:X2}.")
		};
	}

	private static GDCWaitInstruction ReadWaitSeconds(BinaryReader reader)
	{
		float seconds = reader.ReadSingle();

		if (!float.IsFinite(seconds) || seconds < 0.0f)
			throw new InvalidDataException("The Wait instruction contains an invalid duration.");

		return new GDCWaitInstruction(seconds);
	}

	private static GDCChoiceInstruction ReadChoice(
		BinaryReader reader,
		GDCStringTable stringTable)
	{
		ulong optionCount = LEB128.ReadUnsigned(reader);

		if (optionCount > int.MaxValue)
			throw new InvalidDataException("The Choice instruction contains too many options.");

		List<GDCChoiceOption> options = new((int)optionCount);

		for (ulong i = 0; i < optionCount; i++)
		{
			string text = ReadString(reader, stringTable, GDCStringTable.DIALOGUE_TEXT);
			ulong instructionCount = LEB128.ReadUnsigned(reader);

			if (instructionCount > int.MaxValue)
				throw new InvalidDataException("A Choice option contains too many instructions.");

			List<GDCInstruction> nestedInstructions = new((int)instructionCount);

			for (ulong j = 0; j < instructionCount; j++)
			{
				GDCInstruction instruction = ReadInstruction(reader, stringTable);

				if (instruction is GDCEndInstruction)
					throw new InvalidDataException("End instructions are not allowed inside Choice options.");

				nestedInstructions.Add(instruction);
			}

			options.Add(new GDCChoiceOption(text, nestedInstructions));
		}

		return new GDCChoiceInstruction(options);
	}

	private static GDCEventInstruction ReadEvent(
		BinaryReader reader,
		GDCStringTable stringTable)
	{
		return new GDCEventInstruction(
			ReadString(reader, stringTable, GDCStringTable.EVENT_NAME));
	}

	private static GDCSwitchInstruction ReadSwitch(
		BinaryReader reader,
		GDCStringTable stringTable)
	{
		return new GDCSwitchInstruction(
			ReadString(reader, stringTable, GDCStringTable.DIALOGUE_IDENTIFIER));
	}

	private static string ReadString(
		BinaryReader reader,
		GDCStringTable stringTable,
		byte expectedType)
	{
		ulong index = LEB128.ReadUnsigned(reader);

		string value;
		byte actualType;

		try
		{
			value = stringTable.Get(index);
			actualType = stringTable.GetStringType(index);
		}
		catch (ArgumentOutOfRangeException exception)
		{
			throw new InvalidDataException($"The instruction references an unknown string index: {index}.", exception);
		}

		if (actualType != expectedType)
			throw new InvalidDataException(
				$"String index {index} has type 0x{actualType:X2}; expected 0x{expectedType:X2}.");

		return value;
	}
}
