using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Services;

/// <summary>
/// A fast, synchronous copy of the language the user chose.
///
/// The database is the record of the choice, but it is opened asynchronously at
/// start up, which is too late: the shell is already built by then and the
/// platform caches the title of every tab it has created. Reading the language
/// from here before the first screen exists is what keeps the navigation and the
/// page content in the same language.
///
/// This is a cache, not a second source of truth. A restore from a backup updates
/// the database, and the cache follows on the next save.
/// </summary>
public interface ILanguageCache
{
    /// <summary>The remembered language, or null when the user has not chosen one.</summary>
    AppLanguage? Read();

    void Write(AppLanguage language);
}
