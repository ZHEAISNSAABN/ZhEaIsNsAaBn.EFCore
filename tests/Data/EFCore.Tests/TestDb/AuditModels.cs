using Microsoft.EntityFrameworkCore;
using ZhEaIsNsAaBn.Domain;

namespace ZhEaIsNsAaBn.EFCore.Tests.TestDb;

/// Audit fields through the Domain interfaces; soft delete.
public sealed class Note : IBaseEntity, IBaseTransactionEntity<int>, IDeletableEntity
{
    public int       Id            { get; set; }
    public string    Text          { get; set; } = "";
    public DateTime  CreatedDate   { get; set; }
    public DateTime? UpdatedDate   { get; set; }
    public int       CreatedById   { get; set; }
    public string    CreatedByUser { get; set; } = "";
    public string?   UpdatedByUser { get; set; }
    public int?      UpdatedById   { get; set; }
    public bool      IsDeleted     { get; set; }
    public DateTime? DeletedDate   { get; set; }
    public int?      DeletedById   { get; set; }
    public string?   DeletedByUser { get; set; }
}

/// Audit fields through the Domain attributes only (other names, no interfaces); soft delete.
public sealed class Tag
{
    public int    Id    { get; set; }
    public string Label { get; set; } = "";

    [ CreatedDate ]    public DateTime  Made          { get; set; }
    [ CreatedById ]    public int       MadeBy        { get; set; }
    [ CreatedByUser ]  public string    MadeByName    { get; set; } = "";
    [ UpdatedDate ]    public DateTime? Changed       { get; set; }
    [ UpdatedById ]    public int?      ChangedBy     { get; set; }
    [ UpdatedByUser ]  public string?   ChangedByName { get; set; }
    [ SoftDeleteFlag ] public bool      Hidden        { get; set; }
    [ DeletedDate ]    public DateTime? HiddenAt      { get; set; }
    [ DeletedById ]    public int?      HiddenBy      { get; set; }
    [ DeletedByUser ]  public string?   HiddenByName  { get; set; }
}

/// Has a soft-delete flag but is registered with HardDelete&lt;LogEntry&gt;().
public sealed class LogEntry : IBaseEntity, IDeletableEntity
{
    public int       Id            { get; set; }
    public string    Message       { get; set; } = "";
    public DateTime  CreatedDate   { get; set; }
    public DateTime? UpdatedDate   { get; set; }
    public bool      IsDeleted     { get; set; }
    public DateTime? DeletedDate   { get; set; }
    public int?      DeletedById   { get; set; }
    public string?   DeletedByUser { get; set; }
}

/// Timestamps only, no soft-delete flag: deletes are real.
public sealed class Memo : IBaseEntity
{
    public int       Id          { get; set; }
    public string    Body        { get; set; } = "";
    public DateTime  CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
}

/// Soft delete with owned entities: one owned reference (same table) and one owned collection (own table).
public sealed class Contact : IBaseEntity, IDeletableEntity
{
    public int                Id            { get; set; }
    public string             Name          { get; set; } = "";
    public ContactAddress     Address       { get; set; } = new();
    public List<ContactPhone> Phones        { get; set; } = [];
    public DateTime           CreatedDate   { get; set; }
    public DateTime?          UpdatedDate   { get; set; }
    public bool               IsDeleted     { get; set; }
    public DateTime?          DeletedDate   { get; set; }
    public int?               DeletedById   { get; set; }
    public string?            DeletedByUser { get; set; }
}

public sealed class ContactAddress
{
    public string City   { get; set; } = "";
    public string Street { get; set; } = "";
}

public sealed class ContactPhone
{
    public string Number { get; set; } = "";
    public string Kind   { get; set; } = "";
}

/// One model, two context types: <see cref="AuditDbContext"/> gets auditing and the filter, <see cref="PlainDbContext"/> neither.
public abstract class AuditModelContext< TContext > : BaseDbContext<TContext>
    where TContext : DbContext
{
    protected AuditModelContext( DbContextOptions<TContext> options ) : base( options, typeof( AuditModelContext<> ).Assembly ) { }


    public DbSet<Note>     Notes    => Set<Note>();
    public DbSet<Tag>      Tags     => Set<Tag>();
    public DbSet<LogEntry> Logs     => Set<LogEntry>();
    public DbSet<Memo>     Memos    => Set<Memo>();
    public DbSet<Contact>  Contacts => Set<Contact>();


    public override void CustomConfiguration( ModelBuilder modelBuilder )
    {
        ArgumentNullException.ThrowIfNull( modelBuilder );

        modelBuilder.Entity<Contact>( contact =>
        {
            contact.OwnsOne( c => c.Address );
            contact.OwnsMany( c => c.Phones, phones => phones.ToTable( "ContactPhones" ) );
        } );
    }
}

public sealed class AuditDbContext : AuditModelContext<AuditDbContext>
{
    public AuditDbContext( DbContextOptions<AuditDbContext> options ) : base( options ) { }
}

public sealed class PlainDbContext : AuditModelContext<PlainDbContext>
{
    public PlainDbContext( DbContextOptions<PlainDbContext> options ) : base( options ) { }
}
