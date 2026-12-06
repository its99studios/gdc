namespace GDC.Core.Bytecode;

public class GDCInstructionWriter
{
	public void Write(
		BinaryWriter writer,
		GDCInstruction instruction,
		GDCStringTable stringTable)
	{
		ArgumentNullException.ThrowIfNull(writer);
		ArgumentNullException.ThrowIfNull(instruction);
		ArgumentNullException.ThrowIfNull(stringTable);

		switch (instruction)
		{
			case GDCEndInstruction:
				writer.Write((byte)GDCOpcode.End);
				break;

			case GDCSayInstruction say:
				WriteSay(writer, say, stringTable);
				break;

			case GDCSetSpeakerInstruction setSpeaker:
				WriteSetSpeaker(writer, setSpeaker, stringTable);
				break;

			case GDCWaitInstruction wait:
				WriteWait(writer, wait);
				break;

			case GDCChoiceInstruction choice:
				WriteChoice(writer, choice, stringTable);
				break;

			case GDCEventInstruction eventInstruction:
				WriteEvent(writer, eventInstruction, stringTable);
				break;

			case GDCSwitchInstruction switchInstruction:
				WriteSwitch(writer, switchInstruction, stringTable);
				break;

			case GDCExtendsInstruction extendsInstruction:
				WriteExtends(writer, extendsInstruction, stringTable);
				break;

			default:
				throw new NotSupportedException(
					$"Instruction type '{instruction.GetType().Name}' is not supported.");
		}
	}

	private static void WriteSay(
		BinaryWriter writer,
		GDCSayInstruction instruction,
		GDCStringTable stringTable)
	{
		ulong textIndex = stringTable.Add(
			GDCStringTable.DIALOGUE_TEXT,
			instruction.text);

		bool hasSpeakerOverride = instruction.speaker_override.Length > 0;
		ulong speakerIndex = 0;

		if (hasSpeakerOverride)
		{
			speakerIndex = stringTable.Add(
				GDCStringTable.CHARACTER_NAME,
				instruction.speaker_override);
		}

		byte flags = 0;

		if (instruction.has_auto_advance)
			flags |= 1 << 0;

		if (hasSpeakerOverride)
			flags |= 1 << 1;

		writer.Write((byte)GDCOpcode.Say);
		LEB128.WriteUnsigned(writer, textIndex);
		writer.Write(flags);

		if (hasSpeakerOverride)
			LEB128.WriteUnsigned(writer, speakerIndex);

		if (instruction.has_auto_advance)
			writer.Write(instruction.auto_advance_seconds);
	}

	private static void WriteSetSpeaker(
		BinaryWriter writer,
		GDCSetSpeakerInstruction instruction,
		GDCStringTable stringTable)
	{
		ulong speakerIndex = stringTable.Add(
			GDCStringTable.CHARACTER_NAME,
			instruction.speaker);

		writer.Write((byte)GDCOpcode.SetSpeaker);
		LEB128.WriteUnsigned(writer, speakerIndex);
	}

	private static void WriteEvent(
		BinaryWriter writer,
		GDCEventInstruction instruction,
		GDCStringTable stringTable)
	{
		ulong eventIndex = stringTable.Add(
			GDCStringTable.EVENT_NAME,
			instruction.identifier);

		writer.Write((byte)GDCOpcode.Event);
		LEB128.WriteUnsigned(writer, eventIndex);
	}

	private static void WriteSwitch(
		BinaryWriter writer,
		GDCSwitchInstruction instruction,
		GDCStringTable stringTable)
	{
		ulong dialogueIndex = stringTable.Add(
			GDCStringTable.DIALOGUE_IDENTIFIER,
			instruction.dialogue_identifier);

		writer.Write((byte)GDCOpcode.Switch);
		LEB128.WriteUnsigned(writer, dialogueIndex);
	}

	private static void WriteExtends(
		BinaryWriter writer,
		GDCExtendsInstruction instruction,
		GDCStringTable stringTable)
	{
		writer.Write((byte)GDCOpcode.Extends);
		LEB128.WriteUnsigned(writer, (ulong)instruction.parents.Count);

		foreach (string parent in instruction.parents)
		{
			ulong parentIndex = stringTable.Add(
				GDCStringTable.DIALOGUE_IDENTIFIER,
				parent);

			LEB128.WriteUnsigned(writer, parentIndex);
		}
	}

	private void WriteChoice(
		BinaryWriter writer,
		GDCChoiceInstruction instruction,
		GDCStringTable stringTable)
	{
		writer.Write((byte)GDCOpcode.Choice);
		LEB128.WriteUnsigned(writer, (ulong)instruction.options.Count);

		foreach (GDCChoiceOption option in instruction.options)
		{
			ulong textIndex = stringTable.Add(
				GDCStringTable.DIALOGUE_TEXT,
				option.text);

			LEB128.WriteUnsigned(writer, textIndex);
			LEB128.WriteUnsigned(writer, (ulong)option.instructions.Count);

			foreach (GDCInstruction nestedInstruction in option.instructions)
				Write(writer, nestedInstruction, stringTable);
		}
	}

	private static void WriteWait(
		BinaryWriter writer,
		GDCWaitInstruction instruction)
	{
		writer.Write((byte)GDCOpcode.Wait);
		writer.Write((byte)instruction.unit);

		switch (instruction.unit)
		{
			case GDCWaitUnit.Seconds:
				writer.Write(instruction.seconds);
				break;

			case GDCWaitUnit.Frames:
				writer.Write(instruction.frames);
				break;

			default:
				throw new InvalidOperationException(
					$"Wait unit '{instruction.unit}' is not supported.");
		}
	}
}
