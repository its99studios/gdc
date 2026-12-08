namespace GDC.Core.Language.Syntax;

public sealed class GDCExtendsSyntax : GDCInstructionSyntax
{
	public IReadOnlyList<string> parentIdentifiers { get; }

	public GDCExtendsSyntax(IEnumerable<string> parentIdentifiers, GDCSourceLocation location)
		: base(location)
	{
		ArgumentNullException.ThrowIfNull(parentIdentifiers);

		string[] parentArray = parentIdentifiers.ToArray();
		if (parentArray.Length == 0 || parentArray.Any(string.IsNullOrWhiteSpace))
			throw new ArgumentException("At least one non-empty parent identifier is required.", nameof(parentIdentifiers));

		this.parentIdentifiers = Array.AsReadOnly(parentArray);
	}
}
