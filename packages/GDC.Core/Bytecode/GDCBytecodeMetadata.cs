namespace GDC.Core.Bytecode;

public class GDCBytecodeMetadata
{
	public ulong dialogueCount { get; }
	public ulong instructionDataLength { get; }
	public ulong characterNameStringIndex { get; }

	public GDCBytecodeMetadata(
		ulong dialogueCount,
		ulong instructionDataLength,
		ulong characterNameStringIndex)
	{
		this.dialogueCount = dialogueCount;
		this.instructionDataLength = instructionDataLength;
		this.characterNameStringIndex = characterNameStringIndex;
	}

	public void Write(BinaryWriter writer)
	{
		ArgumentNullException.ThrowIfNull(writer);

		LEB128.WriteUnsigned(writer, dialogueCount);
		LEB128.WriteUnsigned(writer, instructionDataLength);
		LEB128.WriteUnsigned(writer, characterNameStringIndex);
	}

	public static GDCBytecodeMetadata Read(BinaryReader reader)
	{
		ArgumentNullException.ThrowIfNull(reader);

		ulong dialogueCount = LEB128.ReadUnsigned(reader);
		ulong instructionDataLength = LEB128.ReadUnsigned(reader);
		ulong characterNameStringIndex = LEB128.ReadUnsigned(reader);

		return new GDCBytecodeMetadata(
			dialogueCount,
			instructionDataLength,
			characterNameStringIndex);
	}
}
