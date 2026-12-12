namespace GDC.Mono.Language.Syntax;

public sealed class GDCEventSyntax : GDCInstructionSyntax
{
	public string eventName { get; }

	public GDCEventSyntax(string eventName, GDCSourceLocation location)
		: base(location)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(eventName);
		this.eventName = eventName;
	}
}
