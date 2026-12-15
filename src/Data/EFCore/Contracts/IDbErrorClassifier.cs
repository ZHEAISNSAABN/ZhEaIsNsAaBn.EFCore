namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Turns a provider's database exception into an <see cref="Error"/> (STYLE_GUIDE S6). Supplied per <see cref="DbContext"/> by a
/// provider package (e.g. <c>options.UseEFCoreSqlServer()</c>) and resolved from the context's internal service provider.
/// </summary>
public interface IDbErrorClassifier
{
    /// <summary>Classifies <paramref name="exception"/>.</summary>
    /// <param name="exception">The exception thrown by a database call.</param>
    /// <returns>The classified error, or <see langword="null"/> when this provider doesn't recognise the exception.</returns>
    Error? Classify( Exception exception );
}
