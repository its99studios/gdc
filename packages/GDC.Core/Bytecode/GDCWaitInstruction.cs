namespace GDC.Core.Bytecode;

public class GDCWaitInstruction : GDCInstruction
{
	public GDCWaitUnit unit { get; }
	public float seconds { get; }
	public uint frames { get; }

	public GDCWaitInstruction(float seconds)
	{
		if (!float.IsFinite(seconds) || seconds < 0.0f)
			throw new ArgumentOutOfRangeException(nameof(seconds));

		unit = GDCWaitUnit.Seconds;
		this.seconds = seconds;
		frames = 0;
	}

	public GDCWaitInstruction(uint frames)
	{
		unit = GDCWaitUnit.Frames;
		seconds = 0.0f;
		this.frames = frames;
	}
}
