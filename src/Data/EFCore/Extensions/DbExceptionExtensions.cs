// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// Provider-neutral exception classification. Provider-specific classification (SQL error numbers) lives in the provider package,
/// e.g. <c>ZhEaIsNsAaBn.EFCore.SqlServer</c>, behind <c>IDbErrorClassifier</c>.
/// </summary>
public static class DbExceptionExtensions
{
    /// <summary>Classifies a concurrency conflict. Additional data: <c>Entities</c> (the entity type names involved).</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The <c>ConcurrencyException</c> error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    public static Error Classify( this DbUpdateConcurrencyException exception )
    {
        ArgumentNullException.ThrowIfNull( exception );

        var entities = string.Join( ", ", exception.Entries.Select( e => e.Metadata.DisplayName() ).Distinct( StringComparer.Ordinal ) );


        return EfExceptions.ConcurrencyException( exception, new Dictionary<string, object>( StringComparer.Ordinal ) { [ "Entities" ] = entities } );
    }
}
