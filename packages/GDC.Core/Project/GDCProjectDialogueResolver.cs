using GDC.Core.Bytecode;

namespace GDC.Core.Project;

/// <summary>
/// Resolves a dialogue through a character's inheritance tree.
/// Parent traversal is depth-first and follows the declared parent order.
/// </summary>
public sealed class GDCProjectDialogueResolver
{
	private readonly Dictionary<string, GDCBytecodeFile> _characters = new(StringComparer.Ordinal);

	public GDCProjectDialogueResolver(IEnumerable<GDCBytecodeFile> files)
	{
		ArgumentNullException.ThrowIfNull(files);

		foreach (GDCBytecodeFile file in files)
		{
			if (file is null)
				throw new ArgumentException("Project files cannot contain null entries.", nameof(files));

			if (!_characters.TryAdd(file.characterName, file))
				throw new ArgumentException(
					$"Character name '{file.characterName}' is used by more than one file.",
					nameof(files));
		}
	}

	/// <summary>
	/// Resolves a dialogue for the requested character. The first match wins:
	/// the character's own dialogue, then each parent subtree depth-first from
	/// left to right. A dialogue-level speaker override takes precedence over
	/// the requested character's default speaker name.
	/// </summary>
	public GDCResolvedDialogue? Resolve(string characterName, string dialogueIdentifier)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(characterName);
		ArgumentException.ThrowIfNullOrWhiteSpace(dialogueIdentifier);

		if (!_characters.ContainsKey(characterName))
			return null;

		HashSet<string> visited = new(StringComparer.Ordinal);
		return ResolveFrom(characterName, characterName, dialogueIdentifier, visited);
	}

	private GDCResolvedDialogue? ResolveFrom(
		string requestedCharacterName,
		string currentCharacterName,
		string dialogueIdentifier,
		HashSet<string> visited)
	{
		if (!visited.Add(currentCharacterName) ||
			!_characters.TryGetValue(currentCharacterName, out GDCBytecodeFile? file))
			return null;

		GDCBytecodeDialogue? dialogue = file.dialogues.FirstOrDefault(
			candidate => candidate.identifier == dialogueIdentifier);

		if (dialogue is not null)
		{
			string speakerName = dialogue.speakerOverride ?? requestedCharacterName;
			return new GDCResolvedDialogue(
				requestedCharacterName,
				currentCharacterName,
				speakerName,
				dialogue);
		}

		foreach (string parentCharacterName in file.parents)
		{
			GDCResolvedDialogue? inherited = ResolveFrom(
				requestedCharacterName,
				parentCharacterName,
				dialogueIdentifier,
				visited);

			if (inherited is not null)
				return inherited;
		}

		return null;
	}
}
