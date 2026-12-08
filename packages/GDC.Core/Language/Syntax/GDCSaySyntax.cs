namespace GDC.Core.Language.Syntax;

public sealed class GDCSaySyntax : GDCInstructionSyntax
{
	public string text { get; }
	public string? speakerOverride { get; }
	public double? autoAdvance { get; }

	public GDCSaySyntax(
		string text,
		string? speakerOverride,
		double? autoAdvance,
		GDCSourceLocation location)
		: base(location)
	{
		ArgumentNullException.ThrowIfNull(text);

		if (autoAdvance < 0 || (autoAdvance.HasValue && !double.IsFinite(autoAdvance.Value)))
			throw new ArgumentOutOfRangeException(nameof(autoAdvance));

		this.text = text;
		this.speakerOverride = speakerOverride;
		this.autoAdvance = autoAdvance;
	}
}
