namespace GDC.Core.Bytecode;

public class GDCBytecodeMetadata
{
	public ulong dialogueCount { get; }
	public ulong instructionDataLength { get; }

	public GDCBytecodeMetadata(ulong dialogueCount, ulong instructionDataLength)
	{
		this.dialogueCount = dialogueCount;
		this.instructionDataLength = instructionDataLength;
	}

	public void Write(BinaryWriter writer)
	{
		ArgumentNullException.ThrowIfNull(writer);

		LEB128.WriteUnsigned(writer, dialogueCount);
		LEB128.WriteUnsigned(writer, instructionDataLength);
	}

	public static GDCBytecodeMetadata Read(BinaryReader reader)
	{
		ArgumentNullException.ThrowIfNull(reader);

		ulong dialogueCount = LEB128.ReadUnsigned(reader);
		ulong instructionDataLength = LEB128.ReadUnsigned(reader);

		return new GDCBytecodeMetadata(dialogueCount, instructionDataLength);
	}
}
