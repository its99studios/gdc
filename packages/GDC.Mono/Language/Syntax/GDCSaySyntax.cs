namespace GDC.Mono.Language.Syntax;

public sealed class GDCSaySyntax : GDCInstructionSyntax
{
	public string text { get; }
	public string? speakerOverride { get; }
	public double? autoAdvance { get; }
	public GDCWaitUnitSyntax autoAdvanceUnit { get; }

	public GDCSaySyntax(
		string text,
		string? speakerOverride,
		double? autoAdvance,
		GDCSourceLocation location,
		GDCWaitUnitSyntax autoAdvanceUnit = GDCWaitUnitSyntax.SECONDS)
		: base(location)
	{
		ArgumentNullException.ThrowIfNull(text);

		if (autoAdvance < 0 || (autoAdvance.HasValue && !double.IsFinite(autoAdvance.Value)))
			throw new ArgumentOutOfRangeException(nameof(autoAdvance));

		if (autoAdvanceUnit is GDCWaitUnitSyntax.FRAMES or GDCWaitUnitSyntax.PHYSICS_FRAMES &&
			autoAdvance.HasValue &&
			(autoAdvance.Value > uint.MaxValue || autoAdvance.Value != Math.Truncate(autoAdvance.Value)))
			throw new ArgumentOutOfRangeException(nameof(autoAdvance));

		this.text = text;
		this.speakerOverride = speakerOverride;
		this.autoAdvance = autoAdvance;
		this.autoAdvanceUnit = autoAdvanceUnit;
	}
}
