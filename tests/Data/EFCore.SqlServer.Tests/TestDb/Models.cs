using Microsoft.EntityFrameworkCore;
using ZhEaIsNsAaBn.Domain;
using ZhEaIsNsAaBn.EFCore;

namespace ZhEaIsNsAaBn.EFCore.SqlServer.Tests.TestDb;

public enum Colour
{
    Red,
    Green
}

/// Every column kind the shared conventions touch: <c>CreatedDate</c>, decimals, enums and <see cref="ulong"/>s.
public sealed class Gadget : IBaseEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public decimal Price { get; set; }

    public decimal? Discount { get; set; }

    public Colour Colour { get; set; }

    public ulong Serial { get; set; }

    public ulong? OldSerial { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? UpdatedDate { get; set; }
}

/// Guid key (sequential default on SQL Server) and a unique <see cref="Code"/>.
public sealed class Token : IBaseEntity<Guid>
{
    public Guid Id { get; set; }

    public string Code { get; set; } = "";

    public DateTime CreatedDate { get; set; }

    public DateTime? UpdatedDate { get; set; }
}

/// The model through the provider-neutral conventions of <see cref="BaseDbContext{TAppDbContext}"/>.
public sealed class GadgetDbContext( DbContextOptions<GadgetDbContext> options ) : BaseDbContext<GadgetDbContext>( options, typeof( GadgetDbContext ).Assembly )
{
    public DbSet<Gadget> Gadgets => Set<Gadget>();

    public DbSet<Token> Tokens => Set<Token>();


    public override void CustomConfiguration( ModelBuilder modelBuilder ) => GadgetModel.Configure( modelBuilder, ConfigureEnumsProperties, ConfigureUlongProperties );
}

/// Second context type for the side-by-side tests: same model, its own options.
public sealed class OtherGadgetDbContext( DbContextOptions<OtherGadgetDbContext> options )
    : BaseDbContext<OtherGadgetDbContext>( options, typeof( OtherGadgetDbContext ).Assembly )
{
    public DbSet<Gadget> Gadgets => Set<Gadget>();

    public DbSet<Token> Tokens => Set<Token>();


    public override void CustomConfiguration( ModelBuilder modelBuilder ) => GadgetModel.Configure( modelBuilder, ConfigureEnumsProperties, ConfigureUlongProperties );
}

/// Model configuration shared by the test contexts (kept out of <see cref="IEntityTypeConfiguration{TEntity}"/> so the legacy context can reuse it).
internal static class GadgetModel
{
    internal static void Configure( ModelBuilder modelBuilder, Action<ModelBuilder> enums, Action<ModelBuilder> ulongs )
    {
        modelBuilder.Entity<Token>().HasIndex( x => x.Code ).IsUnique();

        enums( modelBuilder );
        ulongs( modelBuilder );
    }
}
