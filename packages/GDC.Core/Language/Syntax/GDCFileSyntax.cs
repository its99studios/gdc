namespace GDC.Core.Language.Syntax;

public sealed class GDCFileSyntax : GDCSyntaxNode
{
	public string characterName { get; }
	public IReadOnlyList<string> parents { get; }
	public IReadOnlyList<GDCDialogueSyntax> dialogues { get; }

	public GDCFileSyntax(
		string characterName,
		IEnumerable<GDCDialogueSyntax> dialogues,
		GDCSourceLocation location,
		IEnumerable<string>? parents = null)
		: base(location)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(characterName);
		ArgumentNullException.ThrowIfNull(dialogues);

		string[] parentArray = parents?.ToArray() ?? [];
		if (parentArray.Any(string.IsNullOrWhiteSpace))
			throw new ArgumentException("Parent character names cannot be empty.", nameof(parents));
		if (parentArray.Distinct(StringComparer.Ordinal).Count() != parentArray.Length)
			throw new ArgumentException("Parent character names cannot contain duplicates.", nameof(parents));

		GDCDialogueSyntax[] dialogueArray = dialogues.ToArray();
		if (dialogueArray.Any(dialogue => dialogue is null))
			throw new ArgumentException("Dialogue entries cannot be null.", nameof(dialogues));

		this.characterName = characterName;
		this.parents = Array.AsReadOnly(parentArray);
		this.dialogues = Array.AsReadOnly(dialogueArray);
	}
}
