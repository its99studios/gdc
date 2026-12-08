using GDC.Core.Language.Syntax;

namespace GDC.Core.Language;

public sealed class GDCSemanticAnalyzer
{
	private readonly List<GDCSemanticDiagnostic> _diagnostics = [];
	private readonly Dictionary<string, GDCDialogueSyntax> _dialogues = new(StringComparer.Ordinal);
	private readonly Dictionary<string, List<(string parent, GDCSourceLocation location)>> _inheritance = new(StringComparer.Ordinal);

	public GDCSemanticResult Analyze(GDCFileSyntax file)
	{
		ArgumentNullException.ThrowIfNull(file);
		_diagnostics.Clear();
		_dialogues.Clear();
		_inheritance.Clear();

		foreach (GDCDialogueSyntax dialogue in file.dialogues)
		{
			if (!_dialogues.TryAdd(dialogue.identifier, dialogue))
				Report("SEM001", $"Dialogue '{dialogue.identifier}' is declared more than once.", dialogue.location);
			_inheritance.TryAdd(dialogue.identifier, []);
		}

		foreach (GDCDialogueSyntax dialogue in file.dialogues)
			AnalyzeInstructions(dialogue.identifier, dialogue.instructions);

		ValidateInheritanceCycles();
		return new GDCSemanticResult(_diagnostics);
	}

	private void AnalyzeInstructions(string currentDialogue, IEnumerable<GDCInstructionSyntax> instructions)
	{
		HashSet<string> parents = new(StringComparer.Ordinal);
		foreach (GDCInstructionSyntax instruction in instructions)
		{
			switch (instruction)
			{
				case GDCExtendsSyntax extends:
					foreach (string parent in extends.parentIdentifiers)
					{
						if (!parents.Add(parent))
						{
							Report("SEM002", $"Dialogue '{currentDialogue}' extends '{parent}' more than once.", extends.location);
							continue;
						}

						if (parent == currentDialogue)
						{
							Report("SEM003", $"Dialogue '{currentDialogue}' cannot extend itself.", extends.location);
							continue;
						}

						if (!_dialogues.ContainsKey(parent))
						{
							Report("SEM004", $"Parent dialogue '{parent}' does not exist.", extends.location);
							continue;
						}

						_inheritance[currentDialogue].Add((parent, extends.location));
					}
					break;

				case GDCSwitchSyntax change:
					if (!_dialogues.ContainsKey(change.dialogueIdentifier))
						Report("SEM005", $"Switch target dialogue '{change.dialogueIdentifier}' does not exist.", change.location);
					break;

				case GDCChoiceSyntax choice:
					foreach (GDCChoiceOptionSyntax option in choice.options)
						AnalyzeInstructions(currentDialogue, option.instructions);
					break;
			}
		}
	}

	private void ValidateInheritanceCycles()
	{
		Dictionary<string, int> states = new(StringComparer.Ordinal);
		foreach (string dialogue in _dialogues.Keys)
			Visit(dialogue, states);
	}

	private void Visit(string dialogue, Dictionary<string, int> states)
	{
		if (states.TryGetValue(dialogue, out int state) && state != 0)
			return;

		states[dialogue] = 1;
		foreach ((string parent, GDCSourceLocation location) in _inheritance[dialogue])
		{
			if (states.TryGetValue(parent, out int parentState) && parentState == 1)
			{
				Report("SEM006", $"Inheritance cycle detected: '{dialogue}' cannot extend '{parent}'.", location);
				continue;
			}

			if (!states.ContainsKey(parent))
				Visit(parent, states);
		}
		states[dialogue] = 2;
	}

	private void Report(string code, string message, GDCSourceLocation location) =>
		_diagnostics.Add(new GDCSemanticDiagnostic(code, message, location));
}
