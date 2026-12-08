using GDC.Core.Language.Syntax;

namespace GDC.Core.Language;

public sealed class GDCSemanticAnalyzer
{
	private readonly List<GDCSemanticDiagnostic> _diagnostics = [];
	private readonly Dictionary<string, GDCDialogueSyntax> _dialogues = new(StringComparer.Ordinal);

	public GDCSemanticResult Analyze(GDCFileSyntax file)
	{
		ArgumentNullException.ThrowIfNull(file);
		_diagnostics.Clear();
		_dialogues.Clear();

		foreach (GDCDialogueSyntax dialogue in file.dialogues)
		{
			if (!_dialogues.TryAdd(dialogue.identifier, dialogue))
				Report("SEM001", $"Dialogue '{dialogue.identifier}' is declared more than once.", dialogue.location);
		}

		foreach (GDCDialogueSyntax dialogue in file.dialogues)
			AnalyzeInstructions(file.characterName, dialogue.identifier, dialogue.instructions);

		return new GDCSemanticResult(_diagnostics);
	}

	private void AnalyzeInstructions(
		string currentCharacter,
		string currentDialogue,
		IEnumerable<GDCInstructionSyntax> instructions)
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
							Report("SEM002", $"Character '{currentCharacter}' extends '{parent}' more than once in dialogue '{currentDialogue}'.", extends.location);
							continue;
						}

						if (parent == currentCharacter)
							Report("SEM003", $"Character '{currentCharacter}' cannot extend itself.", extends.location);
					}
					break;

				case GDCSwitchSyntax change:
					if (!_dialogues.ContainsKey(change.dialogueIdentifier))
						Report("SEM005", $"Switch target dialogue '{change.dialogueIdentifier}' does not exist.", change.location);
					break;

				case GDCChoiceSyntax choice:
					foreach (GDCChoiceOptionSyntax option in choice.options)
						AnalyzeInstructions(currentCharacter, currentDialogue, option.instructions);
					break;
			}
		}
	}

	private void Report(string code, string message, GDCSourceLocation location) =>
		_diagnostics.Add(new GDCSemanticDiagnostic(code, message, location));
}
