using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using ZhEaIsNsAaBn.Domain;

namespace ZhEaIsNsAaBn.EFCore.Identity.Tests;

/// <see cref="BaseIdentityDbContext{TAppDbContext, TIdentityUser}"/>: the Identity model and the
/// shared conventions coexist, and the <c>Conventions</c> override applies exactly as on
/// <see cref="BaseDbContext{TAppDbContext}"/>.
[ TestFixture ]
public class BaseIdentityDbContextTests
{
    private const string UnusedConnectionString = "Server=unused;Database=unused";


    [ Test ]
    public void ConventionsOverrideApplies()
    {
        using var context = new ConventionIdentityDbContext(
            new DbContextOptionsBuilder<ConventionIdentityDbContext>().UseSqlServer( UnusedConnectionString ).Options );


        Assert.That( context.Model.FindEntityType( typeof( IdentityOrder ) )!.FindProperty( nameof( IdentityOrder.Price ) )!.GetPrecision(),
                     Is.Null, "None preset on the Identity base context" );
    }

    [ Test ]
    public void DefaultConventions_IdentityModelAndSharedConventionsBothApply()
    {
        using var context = new DefaultIdentityDbContext(
            new DbContextOptionsBuilder<DefaultIdentityDbContext>().UseSqlServer( UnusedConnectionString ).Options );


        Assert.Multiple( () =>
        {
            Assert.That( context.Model.FindEntityType( typeof( IdentityUser ) ), Is.Not.Null, "Identity model" );
            Assert.That( context.Model.FindEntityType( typeof( IdentityOrder ) )!.FindProperty( nameof( IdentityOrder.Price ) )!.GetPrecision(),
                         Is.EqualTo( 18 ), "full-support fallback: decimal precision convention" );
        } );
    }
}

public sealed class ConventionIdentityDbContext( DbContextOptions<ConventionIdentityDbContext> options )
    : BaseIdentityDbContext<ConventionIdentityDbContext, IdentityUser>( options, typeof( ConventionIdentityDbContext ).Assembly )
{
    public DbSet<IdentityOrder> Orders => Set<IdentityOrder>();


    protected override ModelConventions Conventions => ModelConventions.None;
}

/// No <c>Conventions</c> override: the full-support fallback.
public sealed class DefaultIdentityDbContext( DbContextOptions<DefaultIdentityDbContext> options )
    : BaseIdentityDbContext<DefaultIdentityDbContext, IdentityUser>( options, typeof( DefaultIdentityDbContext ).Assembly )
{
    public DbSet<IdentityOrder> Orders => Set<IdentityOrder>();
}

public class IdentityOrder : IBaseEntity<Guid>
{
    public Guid Id { get; set; }

    public decimal Price { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? UpdatedDate { get; set; }
}
