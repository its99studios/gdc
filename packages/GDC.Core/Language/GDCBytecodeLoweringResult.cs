using GDC.Core.Bytecode;

namespace GDC.Core.Language;

public sealed class GDCBytecodeLoweringResult
{
	public IReadOnlyList<GDCBytecodeDialogue> dialogues { get; }
	public IReadOnlyList<GDCBytecodeLoweringDiagnostic> diagnostics { get; }
	public bool is_valid => diagnostics.Count == 0;

	public GDCBytecodeLoweringResult(
		IEnumerable<GDCBytecodeDialogue> dialogues,
		IEnumerable<GDCBytecodeLoweringDiagnostic> diagnostics)
	{
		ArgumentNullException.ThrowIfNull(dialogues);
		ArgumentNullException.ThrowIfNull(diagnostics);

		this.dialogues = Array.AsReadOnly(dialogues.ToArray());
		this.diagnostics = Array.AsReadOnly(diagnostics.ToArray());
	}
}
