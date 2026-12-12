namespace GDC.Mono.Language.Syntax;

public sealed class GDCSetSpeakerSyntax : GDCInstructionSyntax
{
	public string speakerName { get; }

	public GDCSetSpeakerSyntax(string speakerName, GDCSourceLocation location)
		: base(location)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(speakerName);
		this.speakerName = speakerName;
	}
}
