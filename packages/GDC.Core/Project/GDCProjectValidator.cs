using GDC.Core.Bytecode;

namespace GDC.Core.Project;

public sealed class GDCProjectValidator
{
	private readonly List<GDCProjectValidationDiagnostic> _diagnostics = [];

	public GDCProjectValidationResult Validate(IEnumerable<GDCBytecodeFile> files)
	{
		ArgumentNullException.ThrowIfNull(files);
		_diagnostics.Clear();

		List<GDCBytecodeFile> fileList = files.ToList();
		if (fileList.Any(file => file is null))
			throw new ArgumentException("Project files cannot contain null entries.", nameof(files));

		Dictionary<string, GDCBytecodeFile> characters = new(StringComparer.Ordinal);
		foreach (GDCBytecodeFile file in fileList)
		{
			if (!characters.TryAdd(file.characterName, file))
				Report("PRJ001", $"Character name '{file.characterName}' is used by more than one file.", file.characterName);
		}

		foreach ((string characterName, GDCBytecodeFile file) in characters)
		{
			HashSet<string> dialogueIdentifiers = new(StringComparer.Ordinal);
			foreach (GDCBytecodeDialogue dialogue in file.dialogues)
			{
				if (string.IsNullOrWhiteSpace(dialogue.identifier))
				{
					Report("PRJ002", $"Character '{characterName}' contains a dialogue with no identifier.", characterName);
					continue;
				}

				if (!dialogueIdentifiers.Add(dialogue.identifier))
					Report("PRJ003", $"Dialogue '{dialogue.identifier}' is declared more than once for character '{characterName}'.", characterName, dialogue.identifier);
			}

			foreach (string parent in file.parents)
			{
				if (!characters.ContainsKey(parent))
					Report("PRJ004", $"Character '{characterName}' extends missing parent character '{parent}'.", characterName);
			}
		}

		ValidateInheritanceCycles(characters);
		ValidateSwitchTargets(characters);
		return new GDCProjectValidationResult(_diagnostics);
	}

	private void ValidateInheritanceCycles(Dictionary<string, GDCBytecodeFile> characters)
	{
		Dictionary<string, byte> states = new(StringComparer.Ordinal);
		List<string> path = [];

		foreach (string characterName in characters.Keys)
			Visit(characterName);

		void Visit(string characterName)
		{
			if (states.TryGetValue(characterName, out byte state))
			{
				if (state == 2) return;
				if (state == 1)
				{
					int cycleStart = path.IndexOf(characterName);
					IEnumerable<string> cycle = path.Skip(cycleStart).Append(characterName);
					Report("PRJ005", $"Character inheritance cycle: {string.Join(" -> ", cycle)}.", characterName);
					return;
				}
			}

			states[characterName] = 1;
			path.Add(characterName);
			foreach (string parent in characters[characterName].parents)
			{
				if (characters.ContainsKey(parent))
					Visit(parent);
			}
			path.RemoveAt(path.Count - 1);
			states[characterName] = 2;
		}
	}

	private void ValidateSwitchTargets(Dictionary<string, GDCBytecodeFile> characters)
	{
		GDCProjectDialogueResolver resolver = new(characters.Values);
		HashSet<string> dialogueIdentifiers = characters.Values
			.SelectMany(file => file.dialogues)
			.Select(dialogue => dialogue.identifier)
			.Where(identifier => !string.IsNullOrWhiteSpace(identifier))
			.ToHashSet(StringComparer.Ordinal);

		foreach (string characterName in characters.Keys)
		{
			foreach (string dialogueIdentifier in dialogueIdentifiers)
			{
				GDCResolvedDialogue? resolved = resolver.Resolve(characterName, dialogueIdentifier);
				if (resolved is null) continue;

				foreach (GDCSwitchInstruction switchInstruction in GetSwitchInstructions(resolved.dialogue.instructions))
				{
					if (resolver.Resolve(characterName, switchInstruction.dialogue_identifier) is null)
					{
						Report(
							"PRJ006",
							$"Switch target dialogue '{switchInstruction.dialogue_identifier}' cannot be resolved for character '{characterName}'.",
							characterName,
							dialogueIdentifier);
					}
				}
			}
		}
	}

	private static IEnumerable<GDCSwitchInstruction> GetSwitchInstructions(IEnumerable<GDCInstruction> instructions)
	{
		foreach (GDCInstruction instruction in instructions)
		{
			if (instruction is GDCSwitchInstruction switchInstruction)
				yield return switchInstruction;

			if (instruction is GDCChoiceInstruction choice)
			{
				foreach (GDCChoiceOption option in choice.options)
				{
					foreach (GDCSwitchInstruction nested in GetSwitchInstructions(option.instructions))
						yield return nested;
				}
			}
		}
	}

	private void Report(string code, string message, string characterName, string? dialogueIdentifier = null) =>
		_diagnostics.Add(new GDCProjectValidationDiagnostic(code, message, characterName, dialogueIdentifier));
}
