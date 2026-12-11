namespace GDC.Core.Bytecode;

public class GDCSayInstruction : GDCInstruction
{
	public string text { get; set; }
	public string speaker_override { get; set; }

	public bool has_auto_advance { get; set; }
	public GDCWaitUnit auto_advance_unit { get; set; } = GDCWaitUnit.Seconds;
	public float auto_advance_seconds { get; set; }
	public uint auto_advance_frames { get; set; }

	public GDCSayInstruction(
		string text = "",
		string speaker_override = "")
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(speaker_override);

		this.text = text;
		this.speaker_override = speaker_override;
	}
}
