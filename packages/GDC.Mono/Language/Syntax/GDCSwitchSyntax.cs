namespace GDC.Mono.Language.Syntax;

public sealed class GDCSwitchSyntax : GDCInstructionSyntax
{
	public string dialogueIdentifier { get; }

	public GDCSwitchSyntax(string dialogueIdentifier, GDCSourceLocation location)
		: base(location)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dialogueIdentifier);
		this.dialogueIdentifier = dialogueIdentifier;
	}
}
