using Microsoft.EntityFrameworkCore;
using ZhEaIsNsAaBn.Domain;

namespace ZhEaIsNsAaBn.EFCore.Tests.TestDb;

public sealed class Widget : IBaseEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Code { get; set; } = "";

    public DateTime CreatedDate { get; set; }

    public DateTime? UpdatedDate { get; set; }
}

/// Model for the tests. Entity configurations in this assembly are applied by <see cref="BaseDbContext{TAppDbContext}"/>.
public sealed class TestDbContext : BaseDbContext<TestDbContext>
{
    public TestDbContext( DbContextOptions<TestDbContext> options ) : base( options, typeof( TestDbContext ).Assembly ) { }


    public DbSet<Widget> Widgets => Set<Widget>();

    public override void CustomConfiguration( ModelBuilder modelBuilder ) => modelBuilder.Entity<EchoRow>().HasNoKey().ToView( null );
}

/// Row returned by the test stored procedure <c>dbo.EchoParams</c>.
public sealed class EchoRow
{
    public int? A { get; set; }

    public string? B { get; set; }

    public string? C { get; set; }

    public int? CmdType { get; set; }
}
