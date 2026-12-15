namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Provider SQL for the model conventions of <see cref="BaseDbContext{TAppDbContext}"/>. Supplied per <see cref="DbContext"/> by a
/// provider package (e.g. <c>options.UseEFCoreSqlServer()</c>); without one the columns get no database default.
/// </summary>
public interface IModelDefaultsProvider
{
    /// <summary>Default value SQL for <c>CreatedDate</c> (e.g. <c>(getdate())</c>); <see langword="null"/> for none.</summary>
    string? CreatedDateDefaultSql { get; }

    /// <summary>Default value SQL for <see cref="Guid"/> primary keys (e.g. <c>NEWSEQUENTIALID()</c>); <see langword="null"/> for none.</summary>
    string? GuidKeyDefaultSql { get; }
}
