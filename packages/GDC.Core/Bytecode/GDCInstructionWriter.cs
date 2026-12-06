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

}
