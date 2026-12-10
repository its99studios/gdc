using GDC.Core.Versioning;

namespace GDC.Core.Language;

/// <summary>
/// Identifies the GDC language specification version supported by the compiler.
/// This is independent of the GDC software and bytecode versions.
/// </summary>
public static class GDCLanguageVersion
{
	private static readonly SemVer _current = new(2, 0, 0);

	public static SemVer current => _current;
}
