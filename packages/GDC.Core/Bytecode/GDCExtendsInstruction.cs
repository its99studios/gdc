namespace GDC.Core.Bytecode;

public class GDCExtendsInstruction : GDCInstruction
{
	public IReadOnlyList<string> parents { get; }

	public GDCExtendsInstruction(IEnumerable<string>? parents = null)
	{
		string[] parentIdentifiers = parents?.ToArray() ?? [];

		if (parentIdentifiers.Any(string.IsNullOrWhiteSpace))
			throw new ArgumentException(
				"Parent dialogue identifiers cannot be null, empty, or whitespace.",
				nameof(parents));

		if (parentIdentifiers.Distinct(StringComparer.Ordinal).Count() != parentIdentifiers.Length)
			throw new ArgumentException(
				"Parent dialogue identifiers cannot contain duplicates.",
				nameof(parents));

		this.parents = parentIdentifiers;
	}
}
