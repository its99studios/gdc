namespace GDC.Mono.Bytecode;

public class GDCBytecodeFile
{
	public int bytecodeVersion { get; }
	public string characterName { get; }
	public IReadOnlyList<string> parents { get; }
	public IReadOnlyList<GDCBytecodeDialogue> dialogues { get; }

	public GDCBytecodeFile(
		int bytecodeVersion,
		string characterName,
		IEnumerable<GDCBytecodeDialogue> dialogues,
		IEnumerable<string>? parents = null)
	{
		if (bytecodeVersion < 0)
			throw new ArgumentOutOfRangeException(nameof(bytecodeVersion));

		ArgumentException.ThrowIfNullOrWhiteSpace(characterName);
		ArgumentNullException.ThrowIfNull(dialogues);

		List<GDCBytecodeDialogue> dialogueList = dialogues.ToList();

		if (dialogueList.Any(dialogue => dialogue is null))
			throw new ArgumentException("Dialogues cannot contain null entries.", nameof(dialogues));

		string[] parentList = parents?.ToArray() ?? [];
		if (parentList.Any(string.IsNullOrWhiteSpace))
			throw new ArgumentException("Parent character names cannot be empty.", nameof(parents));
		if (parentList.Distinct(StringComparer.Ordinal).Count() != parentList.Length)
			throw new ArgumentException("Parent character names cannot contain duplicates.", nameof(parents));

		this.bytecodeVersion = bytecodeVersion;
		this.characterName = characterName;
		this.parents = Array.AsReadOnly(parentList);
		this.dialogues = Array.AsReadOnly(dialogueList.ToArray());
	}
}
