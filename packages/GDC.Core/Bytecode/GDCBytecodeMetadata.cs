namespace GDC.Core.Bytecode;

public class GDCBytecodeMetadata
{
	public ulong dialogueCount { get; }
	public ulong instructionDataLength { get; }
	public ulong characterNameStringIndex { get; }
	public IReadOnlyList<ulong> parentCharacterStringIndices { get; }

	public GDCBytecodeMetadata(
		ulong dialogueCount,
		ulong instructionDataLength,
		ulong characterNameStringIndex,
		IEnumerable<ulong>? parentCharacterStringIndices = null)
	{
		this.dialogueCount = dialogueCount;
		this.instructionDataLength = instructionDataLength;
		this.characterNameStringIndex = characterNameStringIndex;
		this.parentCharacterStringIndices = Array.AsReadOnly(parentCharacterStringIndices?.ToArray() ?? []);
	}

	public void Write(BinaryWriter writer)
	{
		ArgumentNullException.ThrowIfNull(writer);

		LEB128.WriteUnsigned(writer, dialogueCount);
		LEB128.WriteUnsigned(writer, instructionDataLength);
		LEB128.WriteUnsigned(writer, characterNameStringIndex);
		LEB128.WriteUnsigned(writer, (ulong)parentCharacterStringIndices.Count);
		foreach (ulong parentIndex in parentCharacterStringIndices)
			LEB128.WriteUnsigned(writer, parentIndex);
	}

	public static GDCBytecodeMetadata Read(BinaryReader reader)
	{
		ArgumentNullException.ThrowIfNull(reader);

		ulong dialogueCount = LEB128.ReadUnsigned(reader);
		ulong instructionDataLength = LEB128.ReadUnsigned(reader);
		ulong characterNameStringIndex = LEB128.ReadUnsigned(reader);
		ulong parentCount = LEB128.ReadUnsigned(reader);
		if (parentCount > int.MaxValue)
			throw new InvalidDataException("The parent character count exceeds the supported limit.");

		List<ulong> parentIndices = new((int)parentCount);
		for (ulong i = 0; i < parentCount; i++)
			parentIndices.Add(LEB128.ReadUnsigned(reader));

		return new GDCBytecodeMetadata(
			dialogueCount,
			instructionDataLength,
			characterNameStringIndex,
			parentIndices);
	}
}
