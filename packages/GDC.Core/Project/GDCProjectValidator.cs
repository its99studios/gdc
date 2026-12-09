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
			{
				Report(
					"PRJ001",
					$"Character name '{file.characterName}' is used by more than one file.",
					file.characterName);
			}
		}

		Dictionary<string, Dictionary<string, List<string>>> inheritanceGraphs = new(StringComparer.Ordinal);

		foreach ((string characterName, GDCBytecodeFile file) in characters)
		{
			HashSet<string> dialogueIdentifiers = new(StringComparer.Ordinal);

			foreach (GDCBytecodeDialogue dialogue in file.dialogues)
			{
				if (string.IsNullOrWhiteSpace(dialogue.identifier))
				{
					Report(
						"PRJ002",
						$"Character '{characterName}' contains a dialogue with no identifier.",
						characterName);
					continue;
				}

				if (!dialogueIdentifiers.Add(dialogue.identifier))
				{
					Report(
						"PRJ003",
						$"Dialogue '{dialogue.identifier}' is declared more than once for character '{characterName}'.",
						characterName,
						dialogue.identifier);
					continue;
				}

				if (!inheritanceGraphs.TryGetValue(dialogue.identifier, out Dictionary<string, List<string>>? graph))
				{
					graph = new Dictionary<string, List<string>>(StringComparer.Ordinal);
					inheritanceGraphs.Add(dialogue.identifier, graph);
				}

				List<string> parents = [];
				foreach (GDCExtendsInstruction extends in GetExtendsInstructions(dialogue.instructions))
				{
					foreach (string parent in extends.parents)
					{
						if (!characters.ContainsKey(parent))
						{
							Report(
								"PRJ004",
							$"Character '{characterName}' extends missing parent character '{parent}' in dialogue '{dialogue.identifier}'.",
							characterName,
							dialogue.identifier);
							continue;
						}

						parents.Add(parent);
					}
				}

				if (parents.Count > 0)
					graph[characterName] = parents;
			}
		}

		foreach ((string dialogueIdentifier, Dictionary<string, List<string>> graph) in inheritanceGraphs)
			ValidateCycles(dialogueIdentifier, graph);

		return new GDCProjectValidationResult(_diagnostics);
	}

	private void ValidateCycles(string dialogueIdentifier, Dictionary<string, List<string>> graph)
	{
		Dictionary<string, byte> states = new(StringComparer.Ordinal);
		List<string> path = [];

		foreach (string characterName in graph.Keys)
			Visit(characterName);

		void Visit(string characterName)
		{
			if (states.TryGetValue(characterName, out byte state))
			{
				if (state == 2)
					return;

				if (state == 1)
				{
					int cycleStart = path.IndexOf(characterName);
					IEnumerable<string> cycle = path.Skip(cycleStart).Append(characterName);
					Report(
						"PRJ005",
						$"Inheritance cycle for dialogue '{dialogueIdentifier}': {string.Join(" -> ", cycle)}.",
						characterName,
						dialogueIdentifier);
					return;
				}
			}

			states[characterName] = 1;
			path.Add(characterName);

			if (graph.TryGetValue(characterName, out List<string>? parents))
			{
				foreach (string parent in parents)
				{
					if (graph.ContainsKey(parent))
						Visit(parent);
				}
			}

			path.RemoveAt(path.Count - 1);
			states[characterName] = 2;
		}
	}

	private static IEnumerable<GDCExtendsInstruction> GetExtendsInstructions(
		IEnumerable<GDCInstruction> instructions)
	{
		foreach (GDCInstruction instruction in instructions)
		{
			if (instruction is GDCExtendsInstruction extends)
				yield return extends;

			if (instruction is GDCChoiceInstruction choice)
			{
				foreach (GDCChoiceOption option in choice.options)
				{
					foreach (GDCExtendsInstruction nested in GetExtendsInstructions(option.instructions))
						yield return nested;
				}
			}
		}
	}

	private void Report(
		string code,
		string message,
		string characterName,
		string? dialogueIdentifier = null) =>
		_diagnostics.Add(new GDCProjectValidationDiagnostic(
			code,
			message,
			characterName,
			dialogueIdentifier));
}
