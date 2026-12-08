namespace GDC.Core.Language.Syntax;

public sealed class GDCChoiceSyntax : GDCInstructionSyntax
{
	public IReadOnlyList<GDCChoiceOptionSyntax> options { get; }

	public GDCChoiceSyntax(
		IEnumerable<GDCChoiceOptionSyntax> options,
		GDCSourceLocation location)
		: base(location)
	{
		ArgumentNullException.ThrowIfNull(options);

		GDCChoiceOptionSyntax[] optionArray = options.ToArray();
		if (optionArray.Any(option => option is null))
			throw new ArgumentException("Choice options cannot be null.", nameof(options));

		this.options = Array.AsReadOnly(optionArray);
	}
}
