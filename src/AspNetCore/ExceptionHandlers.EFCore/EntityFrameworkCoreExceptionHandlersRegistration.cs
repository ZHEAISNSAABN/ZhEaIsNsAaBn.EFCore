using ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.EFCore;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Adds the EF Core database handler to the exception-handlers builder.</summary>
public static class EntityFrameworkCoreExceptionHandlersRegistration
{
    /// <summary>
    /// Records <see cref="DatabaseExceptionHandler"/>; <see cref="IExceptionHandlersBuilder.Build"/> registers it with the other extras,
    /// before the fallback. Recording it twice registers it once.
    /// </summary>
    /// <param name="builder">The builder from <c>AddCustomExceptionHandlers()</c>.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <example><code>services.AddCustomExceptionHandlers().WithDatabaseHandler().Build();</code></example>
    public static IExceptionHandlersBuilder WithDatabaseHandler( this IExceptionHandlersBuilder builder )
    {
        ArgumentNullException.ThrowIfNull( builder );

        return builder.WithHandler<DatabaseExceptionHandler>();
    }
}
