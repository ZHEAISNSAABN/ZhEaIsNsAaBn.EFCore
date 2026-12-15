namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// The user stamped into the audit fields (<c>CreatedById</c>, <c>UpdatedByUser</c>, ...). Register it as a <b>singleton</b> that reads
/// ambient state (e.g. <c>IHttpContextAccessor</c>): with <c>AsFactoryPool()</c> the auditing interceptor is created once and shared by
/// every pooled context, so a scoped provider would be resolved from the root container.
/// </summary>
/// <typeparam name="TId">The user key type.</typeparam>
public interface ICurrentUserProvider< TId >
    where TId : struct, IEquatable<TId>
{
    /// <summary>The current user's key; <see langword="null"/> when there is none (the system user is stamped instead).</summary>
    TId? Id { get; }

    /// <summary>The current user's name; when <see langword="null"/> and <see cref="Id"/> is set, the key's text is stamped.</summary>
    string? Name { get; }
}
