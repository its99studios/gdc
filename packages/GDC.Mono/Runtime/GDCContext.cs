namespace GDC.Mono.Runtime;

public sealed class GDCContext
{
	public string character { get; set; }
	public string dialogueId { get; set; }
	public Dictionary<string, object?> variables { get; } = [];

	public GDCContext(
		string character = "",
		string dialogueId = "")
	{
		ArgumentNullException.ThrowIfNull(character);
		ArgumentNullException.ThrowIfNull(dialogueId);

		this.character = character;
		this.dialogueId = dialogueId;
	}
}
