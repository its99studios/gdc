namespace GDC.Mono.Bytecode;

public class GDCDialogueDirectory
{
	private readonly List<GDCDialogueDirectoryEntry> _entries = [];
	private readonly IReadOnlyList<GDCDialogueDirectoryEntry> _readOnlyEntries;

	public GDCDialogueDirectory()
	{
		_readOnlyEntries = _entries.AsReadOnly();
	}

	public int count => _entries.Count;
	public IReadOnlyList<GDCDialogueDirectoryEntry> entries => _readOnlyEntries;

	public GDCDialogueDirectoryEntry Add(
		ulong dialogueIdentifierStringIndex,
		ulong instructionOffset,
		ulong instructionLength,
		ulong speakerOverrideStringIndexPlusOne = 0)
	{
		GDCDialogueDirectoryEntry entry = new(
			(ulong)_entries.Count,
			dialogueIdentifierStringIndex,
			speakerOverrideStringIndexPlusOne,
			instructionOffset,
			instructionLength);
		_entries.Add(entry);
		return entry;
	}

	public GDCDialogueDirectoryEntry Add(ulong instructionOffset, ulong instructionLength) =>
		Add(0, instructionOffset, instructionLength);

	public void Write(BinaryWriter writer)
	{
		ArgumentNullException.ThrowIfNull(writer);
		foreach (GDCDialogueDirectoryEntry entry in _entries)
			entry.Write(writer);
	}

	public static GDCDialogueDirectory Read(BinaryReader reader, ulong dialogueCount)
	{
		ArgumentNullException.ThrowIfNull(reader);
		if (dialogueCount > int.MaxValue)
			throw new InvalidDataException("The dialogue count exceeds the supported directory size.");

		GDCDialogueDirectory directory = new();
		for (ulong i = 0; i < dialogueCount; i++)
		{
			ulong dialogueId = LEB128.ReadUnsigned(reader);
			ulong dialogueIdentifierStringIndex = LEB128.ReadUnsigned(reader);
			ulong speakerOverrideStringIndexPlusOne = LEB128.ReadUnsigned(reader);
			ulong instructionOffset = LEB128.ReadUnsigned(reader);
			ulong instructionLength = LEB128.ReadUnsigned(reader);

			if (dialogueId != i)
				throw new InvalidDataException("Dialogue directory IDs must be sequential and in declaration order.");

			directory.Add(dialogueIdentifierStringIndex, instructionOffset, instructionLength, speakerOverrideStringIndexPlusOne);
		}
		return directory;
	}

	public sealed class GDCDialogueDirectoryEntry
	{
		public ulong dialogueId { get; }
		public ulong dialogueIdentifierStringIndex { get; }
		public ulong speakerOverrideStringIndexPlusOne { get; }
		public ulong instructionOffset { get; }
		public ulong instructionLength { get; }

		internal GDCDialogueDirectoryEntry(
			ulong dialogueId,
			ulong dialogueIdentifierStringIndex,
			ulong speakerOverrideStringIndexPlusOne,
			ulong instructionOffset,
			ulong instructionLength)
		{
			this.dialogueId = dialogueId;
			this.dialogueIdentifierStringIndex = dialogueIdentifierStringIndex;
			this.speakerOverrideStringIndexPlusOne = speakerOverrideStringIndexPlusOne;
			this.instructionOffset = instructionOffset;
			this.instructionLength = instructionLength;
		}

		internal void Write(BinaryWriter writer)
		{
			LEB128.WriteUnsigned(writer, dialogueId);
			LEB128.WriteUnsigned(writer, dialogueIdentifierStringIndex);
			LEB128.WriteUnsigned(writer, speakerOverrideStringIndexPlusOne);
			LEB128.WriteUnsigned(writer, instructionOffset);
			LEB128.WriteUnsigned(writer, instructionLength);
		}
	}
}
