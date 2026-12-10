namespace GDC.Core.Language.Syntax;

public sealed class GDCWaitSyntax : GDCInstructionSyntax
{
	public double duration { get; }
	public GDCWaitUnitSyntax unit { get; }

	public GDCWaitSyntax(double duration, GDCWaitUnitSyntax unit, GDCSourceLocation location)
		: base(location)
	{
		if (!double.IsFinite(duration) || duration < 0)
			throw new ArgumentOutOfRangeException(nameof(duration));

		if (unit is GDCWaitUnitSyntax.FRAMES or GDCWaitUnitSyntax.PHYSICS_FRAMES &&
			(duration > uint.MaxValue || duration != Math.Truncate(duration)))
		{
			throw new ArgumentOutOfRangeException(nameof(duration));
		}

		this.duration = duration;
		this.unit = unit;
	}
}
