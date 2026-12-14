using GDC.Mono.Language.Syntax;

namespace GDC.Mono.Language;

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

		HashSet<string> parentNames = new(StringComparer.Ordinal);
		foreach (string parent in file.parents)
		{
			if (!parentNames.Add(parent))
				Report("SEM002", $"Character '{file.characterName}' extends '{parent}' more than once.", file.location);
			if (parent == file.characterName)
				Report("SEM003", $"Character '{file.characterName}' cannot extend itself.", file.location);
		}

		return new GDCSemanticResult(_diagnostics);
	}

	private void Report(string code, string message, GDCSourceLocation location) =>
		_diagnostics.Add(new GDCSemanticDiagnostic(code, message, location));
}
