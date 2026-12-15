
namespace ZhEaIsNsAaBn.EFCore;

/// <summary>The non-generic face of <see cref="AuditInterceptor{TId}"/>, used by the bulk operations (which don't know <c>TId</c>).</summary>
internal interface IAuditStamper
{
    /// <summary>The user key type.</summary>
    Type IdType { get; }

    /// <summary>The current user (else the system user) and the current time.</summary>
    AuditStamp Stamp();

    /// <summary>Whether <paramref name="entityType"/> is deleted for real despite a soft-delete flag.</summary>
    bool IsHardDelete( Type entityType );
}

