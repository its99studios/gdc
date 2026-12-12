namespace GDC.Core.Bytecode;

public class GDCBytecodeWriter
{
	public void Write(Stream stream, string characterName, IEnumerable<GDCBytecodeDialogue> dialogues, int bytecodeVersion, IEnumerable<string>? parents = null)
	{
		ArgumentNullException.ThrowIfNull(stream);
		ArgumentException.ThrowIfNullOrWhiteSpace(characterName);
		ArgumentNullException.ThrowIfNull(dialogues);
		GDCBytecodeCompatibility.Validate(bytecodeVersion);

		if (!stream.CanWrite)
			throw new ArgumentException("The destination stream must be writable.", nameof(stream));

		List<GDCBytecodeDialogue> dialogueList = dialogues.ToList();

		if (dialogueList.Any(dialogue => dialogue is null))
			throw new ArgumentException("Dialogues cannot contain null entries.", nameof(dialogues));

		foreach (GDCBytecodeDialogue dialogue in dialogueList)
			ValidateDialogueTerminator(dialogue);

		string[] parentList = parents?.ToArray() ?? [];
		if (parentList.Any(string.IsNullOrWhiteSpace))
			throw new ArgumentException("Parent character names cannot be empty.", nameof(parents));
		if (parentList.Distinct(StringComparer.Ordinal).Count() != parentList.Length)
			throw new ArgumentException("Parent character names cannot contain duplicates.", nameof(parents));

		GDCStringTable stringTable = new();
		ulong characterNameStringIndex = stringTable.Add(GDCStringTable.CHARACTER_NAME, characterName);
		List<ulong> parentCharacterStringIndices = parentList
			.Select(parent => stringTable.Add(GDCStringTable.CHARACTER_NAME, parent))
			.ToList();
		List<ulong> dialogueIdentifierStringIndices = dialogueList
			.Select((dialogue, index) => stringTable.Add(
				GDCStringTable.DIALOGUE_IDENTIFIER,
				string.IsNullOrWhiteSpace(dialogue.identifier) ? $"dialogue_{index}" : dialogue.identifier))
			.ToList();
		List<ulong> speakerOverrideStringIndicesPlusOne = dialogueList
			.Select(dialogue => dialogue.speakerOverride is null
				? 0UL
				: checked(stringTable.Add(GDCStringTable.GENERAL_STRING, dialogue.speakerOverride) + 1))
			.ToList();

		GDCInstructionWriter instructionWriter = new();
		List<byte[]> instructionData = [];

		foreach (GDCBytecodeDialogue dialogue in dialogueList)
		{
			using MemoryStream dialogueStream = new();
			using (BinaryWriter dialogueWriter = new(dialogueStream, System.Text.Encoding.UTF8, leaveOpen: true))
			{
				foreach (GDCInstruction instruction in dialogue.instructions)
					instructionWriter.Write(dialogueWriter, instruction, stringTable);
			}

			instructionData.Add(dialogueStream.ToArray());
		}

		ulong totalInstructionDataLength = 0;
		GDCDialogueDirectory directory = new();

		for (int i = 0; i < instructionData.Count; i++)
		{
			byte[] data = instructionData[i];
			directory.Add(dialogueIdentifierStringIndices[i], totalInstructionDataLength, (ulong)data.Length, speakerOverrideStringIndicesPlusOne[i]);
			totalInstructionDataLength = checked(totalInstructionDataLength + (ulong)data.Length);
		}

		using MemoryStream payloadStream = new();
		using (BinaryWriter payloadWriter = new(payloadStream, System.Text.Encoding.UTF8, leaveOpen: true))
		{
			GDCBytecodeMetadata metadata = new(
				(ulong)dialogueList.Count,
				totalInstructionDataLength,
				characterNameStringIndex,
				parentCharacterStringIndices);
			metadata.Write(payloadWriter);
			directory.Write(payloadWriter);
			stringTable.Write(payloadWriter);

			foreach (byte[] data in instructionData)
				payloadWriter.Write(data);
		}

		byte[] payload = payloadStream.ToArray();

		using BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
		GDCBytecodeHeader header = new(bytecodeVersion, payload.LongLength);
		header.Write(writer);
		writer.Write(payload);
	}

	private static void ValidateDialogueTerminator(GDCBytecodeDialogue dialogue)
	{
		if (dialogue.instructions.Count == 0 ||
			dialogue.instructions[^1] is not GDCEndInstruction)
		{
			throw new ArgumentException(
				"Every dialogue must end with exactly one End instruction.",
				nameof(dialogue));
		}

		if (dialogue.instructions.Take(dialogue.instructions.Count - 1)
			.Any(instruction => instruction is GDCEndInstruction))
		{
			throw new ArgumentException(
				"An End instruction cannot appear before the end of a dialogue.",
				nameof(dialogue));
		}

		foreach (GDCInstruction instruction in dialogue.instructions)
			ValidateNestedInstructions(instruction);
	}

	private static void ValidateNestedInstructions(GDCInstruction instruction)
	{
		if (instruction is not GDCChoiceInstruction choice)
			return;

		if (choice.options is null)
			throw new ArgumentException("Choice options cannot be null.", nameof(instruction));

		foreach (GDCChoiceOption option in choice.options)
		{
			if (option is null)
				throw new ArgumentException("Choice options cannot contain null entries.", nameof(instruction));

			if (option.instructions is null)
				throw new ArgumentException("Choice option instructions cannot be null.", nameof(instruction));

			foreach (GDCInstruction nestedInstruction in option.instructions)
			{
				if (nestedInstruction is null)
					throw new ArgumentException("Choice option instructions cannot contain null entries.", nameof(instruction));

				if (nestedInstruction is GDCEndInstruction)
					throw new ArgumentException("End instructions are not allowed inside Choice options.", nameof(instruction));

				ValidateNestedInstructions(nestedInstruction);
			}
		}
	}
}
