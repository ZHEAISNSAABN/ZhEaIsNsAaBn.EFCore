namespace ZhEaIsNsAaBn.EFCore;

/// <summary>An audit field an entity can have.</summary>
internal enum AuditRole
{
    SoftDeleteFlag,
    DeletedDate,
    DeletedById,
    DeletedByUser,
    CreatedDate,
    CreatedById,
    CreatedByUser,
    UpdatedDate,
    UpdatedById,
    UpdatedByUser
}
