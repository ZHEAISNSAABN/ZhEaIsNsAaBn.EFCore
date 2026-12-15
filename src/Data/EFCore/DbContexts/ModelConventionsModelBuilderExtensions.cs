using System.Reflection;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Applies the shared model conventions to a <see cref="ModelBuilder"/> - the same pipeline
/// <see cref="BaseDbContext{TAppDbContext}"/> runs in its sealed <c>OnModelCreating</c>, exposed for
/// contexts that cannot derive from it (the Identity base contexts in ZhEaIsNsAaBn.EFCore.Identity,
/// or a plain <see cref="DbContext"/> that wants the conventions without the base class).
/// </summary>
public static class ModelConventionsModelBuilderExtensions
{
    /// <summary>
    /// Runs the conventions in <paramref name="conventions"/> around
    /// <paramref name="customConfiguration"/> and the assembly configurations, in the shared order:
    /// base-entity defaults, decimal precision and restrict-delete foreign keys first, then
    /// <paramref name="customConfiguration"/>, then the
    /// <see cref="IEntityTypeConfiguration{TEntity}"/> classes in
    /// <paramref name="configurationAssembly"/>, then ownership delete behaviour, enum/ulong text
    /// storage, <c>StatusUser</c> length and the provider's Guid-key default SQL.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <param name="customConfiguration">The app's own model configuration, run between the conventions.</param>
    /// <param name="configurationAssembly">The assembly whose <see cref="IEntityTypeConfiguration{TEntity}"/> classes are applied.</param>
    /// <param name="defaults">Provider database defaults (e.g. from <c>UseEFCoreSqlServer()</c>), or <see langword="null"/> for none.</param>
    /// <param name="conventions">Which conventions apply; <see cref="ModelConventions.Default"/> is the full set.</param>
    /// <returns><paramref name="modelBuilder"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException">Any argument other than <paramref name="defaults"/> is <see langword="null"/>.</exception>
    public static ModelBuilder ApplyModelConventions( this ModelBuilder modelBuilder,
                                                      Action<ModelBuilder> customConfiguration,
                                                      Assembly configurationAssembly,
                                                      IModelDefaultsProvider? defaults,
                                                      ModelConventions conventions )
    {
        ArgumentNullException.ThrowIfNull( modelBuilder );
        ArgumentNullException.ThrowIfNull( customConfiguration );
        ArgumentNullException.ThrowIfNull( configurationAssembly );
        ArgumentNullException.ThrowIfNull( conventions );

        BaseDbContextConfiguration.OnModelCreating( modelBuilder, customConfiguration, configurationAssembly, defaults, conventions );

        return modelBuilder;
    }
}
