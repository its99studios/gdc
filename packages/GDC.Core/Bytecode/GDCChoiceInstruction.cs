namespace GDC.Core.Bytecode;

public class GDCChoiceInstruction : GDCInstruction
{
	public List<GDCChoiceOption> options { get; set; }

	public GDCChoiceInstruction(List<GDCChoiceOption>? options = null)
	{
		this.options = options ?? [];
	}
}
