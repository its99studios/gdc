namespace GDC.Core.Bytecode;

public class GDCWaitInstruction : GDCInstruction
{
	public float duration { get; set; }

	public GDCWaitInstruction(float duration = 0.0f)
	{
		this.duration = duration;
	}
}
