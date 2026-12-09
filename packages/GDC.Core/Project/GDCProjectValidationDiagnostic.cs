namespace GDC.Core.Project;

public sealed class GDCProjectValidationDiagnostic
{
	public string code { get; }
	public string message { get; }
	public string characterName { get; }
	public string? dialogueIdentifier { get; }

	public GDCProjectValidationDiagnostic(
		string code,
		string message,
		string characterName,
		string? dialogueIdentifier = null)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		ArgumentNullException.ThrowIfNull(message);
		ArgumentException.ThrowIfNullOrWhiteSpace(characterName);

		this.code = code;
		this.message = message;
		this.characterName = characterName;
		this.dialogueIdentifier = dialogueIdentifier;
	}
}
