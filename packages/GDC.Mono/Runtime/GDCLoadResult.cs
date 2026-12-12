using GDC.Mono.Bytecode;

namespace GDC.Mono.Runtime;

public sealed class GDCLoadResult
{
	public GDCBytecodeFile? bytecodeFile { get; }
	public GDCLoadDiagnostic? diagnostic { get; }
	public bool is_valid => bytecodeFile is not null && diagnostic is null;

	internal GDCLoadResult(GDCBytecodeFile bytecodeFile)
	{
		ArgumentNullException.ThrowIfNull(bytecodeFile);
		this.bytecodeFile = bytecodeFile;
		diagnostic = null;
	}

	internal GDCLoadResult(GDCLoadDiagnostic diagnostic)
	{
		ArgumentNullException.ThrowIfNull(diagnostic);
		bytecodeFile = null;
		this.diagnostic = diagnostic;
	}
}
