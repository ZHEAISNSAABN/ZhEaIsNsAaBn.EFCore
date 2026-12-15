namespace ZhEaIsNsAaBn.EFCore;

/// <summary>When and by whom: one value for every row of one save or bulk operation.</summary>
/// <param name="Now">The local time from the <see cref="TimeProvider"/>.</param>
/// <param name="UserId">The user key (boxed <c>TId</c>).</param>
/// <param name="UserName">The user name.</param>
internal readonly record struct AuditStamp( DateTime Now, object UserId, string UserName );
