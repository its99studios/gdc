namespace GDC.Mono.Bytecode;

public class GDCChoiceOption
{
	public string text { get; set; }
	public List<GDCInstruction> instructions { get; set; }

	public GDCChoiceOption(
		string text = "",
		List<GDCInstruction>? instructions = null)
	{
		ArgumentNullException.ThrowIfNull(text);

		this.text = text;
		this.instructions = instructions ?? [];
	}
}
