namespace GDC.Core.Bytecode;

public class GDCDialogueDirectory
{
	private readonly List<GDCDialogueDirectoryEntry> _entries = [];

	public int count => _entries.Count;
	public IReadOnlyList<GDCDialogueDirectoryEntry> entries => _entries;

	public GDCDialogueDirectoryEntry Add(ulong instructionOffset, ulong instructionLength)
	{
		GDCDialogueDirectoryEntry entry = new((ulong)_entries.Count, instructionOffset, instructionLength);
		_entries.Add(entry);
		return entry;
	}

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
			ulong instructionOffset = LEB128.ReadUnsigned(reader);
			ulong instructionLength = LEB128.ReadUnsigned(reader);

			if (dialogueId != i)
				throw new InvalidDataException("Dialogue directory IDs must be sequential and in declaration order.");

			directory.Add(instructionOffset, instructionLength);
		}

		return directory;
	}

	public sealed class GDCDialogueDirectoryEntry
	{
		public ulong dialogueId { get; }
		public ulong instructionOffset { get; }
		public ulong instructionLength { get; }

		internal GDCDialogueDirectoryEntry(ulong dialogueId, ulong instructionOffset, ulong instructionLength)
		{
			this.dialogueId = dialogueId;
			this.instructionOffset = instructionOffset;
			this.instructionLength = instructionLength;
		}

		internal void Write(BinaryWriter writer)
		{
			LEB128.WriteUnsigned(writer, dialogueId);
			LEB128.WriteUnsigned(writer, instructionOffset);
			LEB128.WriteUnsigned(writer, instructionLength);
		}
	}
}
