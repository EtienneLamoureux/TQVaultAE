using log4net;
using log4net.Core;
using log4net.Repository;
using log4net.Repository.Hierarchy;

namespace TQVaultAE.GUI.Infrastructure;

/// <summary>
/// The level of the log file (log4net): Info unless a debug setting asks for Debug. Debug builds always log Debug.
/// Shared with ARZExplorer, which links this file.
/// </summary>
internal static class LogFileLevel
{
	/// <summary>
	/// Sets the root level of every log4net repository (or of <paramref name="repositories"/>): Debug when
	/// <paramref name="wantsDebug"/> or in a Debug build, else Info.
	/// </summary>
	/// <returns>The level set.</returns>
	public static Level Apply(bool wantsDebug, IEnumerable<ILoggerRepository>? repositories = null)
	{
#if DEBUG
		wantsDebug = true;
#endif
		var level = wantsDebug ? Level.Debug : Level.Info;
		foreach (var repository in repositories ?? LogManager.GetAllRepositories())
		{
			if (repository is not Hierarchy hierarchy)
				continue;
			hierarchy.Root.Level = level;
			hierarchy.RaiseConfigurationChanged(EventArgs.Empty);
		}
		return level;
	}
}
