using GDC.Core.Bytecode;

namespace GDC.Core.Project;

public sealed class GDCResolvedDialogue
{
	public string requestedCharacterName { get; }
	public string sourceCharacterName { get; }
	public string speakerName { get; }
	public GDCBytecodeDialogue dialogue { get; }

	internal GDCResolvedDialogue(
		string requestedCharacterName,
		string sourceCharacterName,
		string speakerName,
		GDCBytecodeDialogue dialogue)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(requestedCharacterName);
		ArgumentException.ThrowIfNullOrWhiteSpace(sourceCharacterName);
		ArgumentException.ThrowIfNullOrWhiteSpace(speakerName);
		ArgumentNullException.ThrowIfNull(dialogue);

		this.requestedCharacterName = requestedCharacterName;
		this.sourceCharacterName = sourceCharacterName;
		this.speakerName = speakerName;
		this.dialogue = dialogue;
	}
}
