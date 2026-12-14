namespace GDC.Mono.Bytecode;

public class GDCBytecodeReader
{
	public GDCBytecodeFile Read(Stream stream)
	{
		ArgumentNullException.ThrowIfNull(stream);

		if (!stream.CanRead)
			throw new ArgumentException("The source stream must be readable.", nameof(stream));

		using BinaryReader reader = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
		GDCBytecodeHeader header = GDCBytecodeHeader.Read(reader);
		GDCBytecodeCompatibility.Validate(header.bytecodeVersion);

		if (header.payloadLength > int.MaxValue)
			throw new InvalidDataException("The bytecode payload exceeds the supported size.");

		byte[] payload = reader.ReadBytes((int)header.payloadLength);

		if (payload.LongLength != header.payloadLength)
			throw new EndOfStreamException("The bytecode payload is incomplete.");

		if (stream.ReadByte() != -1)
			throw new InvalidDataException("The bytecode file contains data after its declared payload.");

		using MemoryStream payloadStream = new(payload, writable: false);
		using BinaryReader payloadReader = new(payloadStream, System.Text.Encoding.UTF8, leaveOpen: true);

		GDCBytecodeMetadata metadata = GDCBytecodeMetadata.Read(payloadReader);
		GDCDialogueDirectory directory = GDCDialogueDirectory.Read(payloadReader, metadata.dialogueCount);
		GDCStringTable stringTable = GDCStringTable.Read(payloadReader);

		if (metadata.characterNameStringIndex >= (ulong)stringTable.count)
			throw new InvalidDataException("The character name string index is outside the string table.");

		if (stringTable.GetStringType(metadata.characterNameStringIndex) != GDCStringTable.CHARACTER_NAME)
			throw new InvalidDataException("The character name string index does not reference a character name.");

		string characterName = stringTable.Get(metadata.characterNameStringIndex);

		if (string.IsNullOrWhiteSpace(characterName))
			throw new InvalidDataException("The character name cannot be empty.");

		List<string> parents = [];
		HashSet<string> uniqueParents = new(StringComparer.Ordinal);
		foreach (ulong parentIndex in metadata.parentCharacterStringIndices)
		{
			if (parentIndex >= (ulong)stringTable.count ||
				stringTable.GetStringType(parentIndex) != GDCStringTable.CHARACTER_NAME)
				throw new InvalidDataException("A parent character index does not reference a character name.");
			string parentName = stringTable.Get(parentIndex);
			if (string.IsNullOrWhiteSpace(parentName) || !uniqueParents.Add(parentName))
				throw new InvalidDataException("Parent character names must be non-empty and unique.");
			parents.Add(parentName);
		}

		if (metadata.instructionDataLength > int.MaxValue)
			throw new InvalidDataException("The instruction data exceeds the supported size.");

		byte[] instructionData = payloadReader.ReadBytes((int)metadata.instructionDataLength);

		if ((ulong)instructionData.Length != metadata.instructionDataLength)
			throw new EndOfStreamException("The instruction data is incomplete.");

		if (payloadStream.Position != payloadStream.Length)
			throw new InvalidDataException("The bytecode payload contains unexpected trailing data.");

		List<GDCBytecodeDialogue> dialogues = new(directory.count);
		ulong expectedOffset = 0;

		foreach (GDCDialogueDirectory.GDCDialogueDirectoryEntry entry in directory.entries)
		{
			if (entry.dialogueIdentifierStringIndex >= (ulong)stringTable.count)
				throw new InvalidDataException("A dialogue identifier string index is outside the string table.");

			if (stringTable.GetStringType(entry.dialogueIdentifierStringIndex) != GDCStringTable.DIALOGUE_IDENTIFIER)
				throw new InvalidDataException("A dialogue identifier index does not reference a dialogue identifier.");

			string dialogueIdentifier = stringTable.Get(entry.dialogueIdentifierStringIndex);

			if (string.IsNullOrWhiteSpace(dialogueIdentifier))
				throw new InvalidDataException("Dialogue identifiers cannot be empty.");

			string? speakerOverride = null;
			if (entry.speakerOverrideStringIndexPlusOne > 0)
			{
				ulong speakerIndex = entry.speakerOverrideStringIndexPlusOne - 1;
				if (speakerIndex >= (ulong)stringTable.count ||
					stringTable.GetStringType(speakerIndex) != GDCStringTable.GENERAL_STRING)
					throw new InvalidDataException("A dialogue speaker override index does not reference a general string.");
				speakerOverride = stringTable.Get(speakerIndex);
				if (string.IsNullOrWhiteSpace(speakerOverride))
					throw new InvalidDataException("Dialogue speaker overrides cannot be empty.");
			}

			if (entry.instructionOffset != expectedOffset)
				throw new InvalidDataException("Dialogue instruction ranges must be contiguous and in declaration order.");

			ulong endOffset;

			try
			{
				endOffset = checked(entry.instructionOffset + entry.instructionLength);
			}
			catch (OverflowException exception)
			{
				throw new InvalidDataException("A dialogue instruction range exceeds the supported offset range.", exception);
			}

			if (endOffset > metadata.instructionDataLength)
				throw new InvalidDataException("A dialogue instruction range extends beyond the instruction data.");

			byte[] dialogueData = instructionData
				.AsSpan((int)entry.instructionOffset, (int)entry.instructionLength)
				.ToArray();

			using MemoryStream dialogueStream = new(dialogueData, writable: false);
			using BinaryReader dialogueReader = new(dialogueStream, System.Text.Encoding.UTF8, leaveOpen: true);

			IReadOnlyList<GDCInstruction> instructions = new GDCInstructionReader().Read(
				dialogueReader,
				stringTable,
				entry.instructionLength);

			if (instructions.Count == 0 || instructions[^1] is not GDCEndInstruction)
				throw new InvalidDataException("Every dialogue must end with an End instruction.");

			if (instructions.Take(instructions.Count - 1)
				.Any(instruction => instruction is GDCEndInstruction))
			{
				throw new InvalidDataException("An End instruction cannot appear before the end of a dialogue.");
			}

			dialogues.Add(new GDCBytecodeDialogue(instructions, dialogueIdentifier, speakerOverride));
			expectedOffset = endOffset;
		}

		if (expectedOffset != metadata.instructionDataLength)
			throw new InvalidDataException("The dialogue directory does not cover the complete instruction data section.");

		return new GDCBytecodeFile(header.bytecodeVersion, characterName, dialogues, parents);
	}
}
