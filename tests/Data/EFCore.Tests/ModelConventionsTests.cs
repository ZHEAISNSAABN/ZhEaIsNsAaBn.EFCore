using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NUnit.Framework;
using ZhEaIsNsAaBn.Domain;
using ZhEaIsNsAaBn.EFCore.SqlServer;

namespace ZhEaIsNsAaBn.EFCore.Tests;

/// <see cref="ModelConventions"/>: the default fallback is exactly the old forced behavior, <see cref="ModelConventions.None"/>
/// turns every convention off, and each toggle works on its own.
[ TestFixture ]
public class ModelConventionsTests
{
    private const string UnusedConnectionString = "Server=unused;Database=unused";


    [ Test ]
    public void DefaultPreset_IsTheOldForcedBehavior()
    {
        var conventions = ModelConventions.Default;


        Assert.Multiple( () =>
        {
            Assert.That( conventions.BaseEntityDefaults, Is.True );
            Assert.That( conventions.DecimalPrecision, Is.True );
            Assert.That( conventions.DecimalPrecisionValue, Is.EqualTo( 18 ) );
            Assert.That( conventions.DecimalScale, Is.EqualTo( 2 ) );
            Assert.That( conventions.RestrictDeleteBehaviors, Is.True );
            Assert.That( conventions.OwnershipClientCascade, Is.True );
            Assert.That( conventions.StatusUserMaxLength, Is.True );
            Assert.That( conventions.StatusUserMaxLengthValue, Is.EqualTo( 50 ) );
            Assert.That( conventions.GuidKeyDefaultSql, Is.True );
            Assert.That( conventions.ApplyConfigurationsFromAssembly, Is.True );
            Assert.That( conventions.EnumsAsText, Is.False );
            Assert.That( conventions.UlongAsText, Is.False );
        } );
    }

    [ Test ]
    public void NonePreset_EveryToggleOff()
    {
        var conventions = ModelConventions.None;


        Assert.Multiple( () =>
        {
            Assert.That( conventions.BaseEntityDefaults, Is.False );
            Assert.That( conventions.DecimalPrecision, Is.False );
            Assert.That( conventions.RestrictDeleteBehaviors, Is.False );
            Assert.That( conventions.OwnershipClientCascade, Is.False );
            Assert.That( conventions.StatusUserMaxLength, Is.False );
            Assert.That( conventions.GuidKeyDefaultSql, Is.False );
            Assert.That( conventions.ApplyConfigurationsFromAssembly, Is.False );
            Assert.That( conventions.EnumsAsText, Is.False );
            Assert.That( conventions.UlongAsText, Is.False );
        } );
    }

    [ Test ]
    public void Values_OutOfRange_Throw()
        => Assert.Multiple( () =>
        {
            Assert.That( () => _ = new ModelConventions { DecimalPrecisionValue = 0 }, Throws.TypeOf<ArgumentOutOfRangeException>() );
            Assert.That( () => _ = new ModelConventions { DecimalPrecisionValue = 39 }, Throws.TypeOf<ArgumentOutOfRangeException>() );
            Assert.That( () => _ = new ModelConventions { DecimalScale = -1 }, Throws.TypeOf<ArgumentOutOfRangeException>() );
            Assert.That( () => _ = new ModelConventions { DecimalScale = 39 }, Throws.TypeOf<ArgumentOutOfRangeException>() );
            Assert.That( () => _ = new ModelConventions { StatusUserMaxLengthValue = 0 }, Throws.TypeOf<ArgumentOutOfRangeException>() );
        } );

    [ Test ]
    public void NotOverridingConventions_AppliesTheFullDefaultSet()
    {
        using var context = new DefaultConventionDbContext( Options<DefaultConventionDbContext>( withSqlServerDefaults: true ) );

        var order = Order( context );


        Assert.Multiple( () =>
        {
            Assert.That( order.FindProperty( nameof( ConventionOrder.CreatedDate ) )!.IsNullable, Is.False );
            Assert.That( order.FindProperty( nameof( ConventionOrder.CreatedDate ) )!.GetDefaultValueSql(), Is.EqualTo( "(getdate())" ) );
            Assert.That( order.FindProperty( nameof( ConventionOrder.Price ) )!.GetPrecision(), Is.EqualTo( 18 ) );
            Assert.That( order.FindProperty( nameof( ConventionOrder.Price ) )!.GetScale(), Is.EqualTo( 2 ) );
            Assert.That( CustomerForeignKey( context ).DeleteBehavior, Is.EqualTo( DeleteBehavior.Restrict ) );
            Assert.That( OwnershipForeignKey( context ).DeleteBehavior, Is.EqualTo( DeleteBehavior.ClientCascade ) );
            Assert.That( order.FindProperty( nameof( ConventionOrder.StatusUser ) )!.GetMaxLength(), Is.EqualTo( 50 ) );
            Assert.That( Token( context ).FindProperty( nameof( ConventionToken.Id ) )!.GetDefaultValueSql(), Is.EqualTo( "NEWSEQUENTIALID()" ) );
            Assert.That( context.Model.FindEntityType( typeof( ConventionMarker ) ), Is.Not.Null, "assembly configurations applied" );
            Assert.That( order.FindProperty( nameof( ConventionOrder.State ) )!.GetProviderClrType(), Is.Null, "enums stay opt-in: no provider type forced" );
            Assert.That( order.FindProperty( nameof( ConventionOrder.Serial ) )!.GetValueConverter(), Is.Null, "ulongs stay opt-in: no converter" );
        } );
    }

    [ Test ]
    public void NonePreset_DisablesEveryConvention()
    {
        using var context = Create( ModelConventions.None, withSqlServerDefaults: true );

        var order = Order( context );


        Assert.Multiple( () =>
        {
            Assert.That( order.FindProperty( nameof( ConventionOrder.CreatedDate ) )!.IsNullable, Is.True );
            Assert.That( order.FindProperty( nameof( ConventionOrder.CreatedDate ) )!.GetDefaultValueSql(), Is.Null );
            Assert.That( order.FindProperty( nameof( ConventionOrder.Price ) )!.GetPrecision(), Is.Null );
            Assert.That( order.FindProperty( nameof( ConventionOrder.Price ) )!.GetScale(), Is.Null );
            Assert.That( CustomerForeignKey( context ).DeleteBehavior, Is.EqualTo( DeleteBehavior.Cascade ), "EF Core default, untouched" );
            Assert.That( OwnershipForeignKey( context ).DeleteBehavior, Is.EqualTo( DeleteBehavior.Cascade ), "EF Core default, untouched" );
            Assert.That( order.FindProperty( nameof( ConventionOrder.StatusUser ) )!.GetMaxLength(), Is.Null );
            Assert.That( Token( context ).FindProperty( nameof( ConventionToken.Id ) )!.GetDefaultValueSql(), Is.Null );
            Assert.That( context.Model.FindEntityType( typeof( ConventionMarker ) ), Is.Null, "assembly configurations not applied" );
        } );
    }

    [ Test ]
    public void DecimalPrecisionOff_LeavesDecimalsAlone_OtherConventionsStillApply()
    {
        using var context = Create( new ModelConventions { DecimalPrecision = false } );

        var order = Order( context );


        Assert.Multiple( () =>
        {
            Assert.That( order.FindProperty( nameof( ConventionOrder.Price ) )!.GetPrecision(), Is.Null );
            Assert.That( order.FindProperty( nameof( ConventionOrder.CreatedDate ) )!.IsNullable, Is.False );
            Assert.That( CustomerForeignKey( context ).DeleteBehavior, Is.EqualTo( DeleteBehavior.Restrict ) );
        } );
    }

    [ Test ]
    public void CustomDecimalPrecisionAndScale_AreApplied()
    {
        using var context = Create( new ModelConventions { DecimalPrecisionValue = 10, DecimalScale = 4 } );

        var price = Order( context ).FindProperty( nameof( ConventionOrder.Price ) )!;


        Assert.Multiple( () =>
        {
            Assert.That( price.GetPrecision(), Is.EqualTo( 10 ) );
            Assert.That( price.GetScale(), Is.EqualTo( 4 ) );
        } );
    }

    [ Test ]
    public void RestrictOff_OwnershipCascadeOn_OwnershipKeyKeepsEfDefault()
    {
        // OwnershipClientCascade only rewrites ownership keys that are Restrict; with restrict off
        // the owned key keeps EF Core's Cascade and the regular key is untouched too.
        using var context = Create( new ModelConventions { RestrictDeleteBehaviors = false } );


        Assert.Multiple( () =>
        {
            Assert.That( CustomerForeignKey( context ).DeleteBehavior, Is.EqualTo( DeleteBehavior.Cascade ) );
            Assert.That( OwnershipForeignKey( context ).DeleteBehavior, Is.EqualTo( DeleteBehavior.Cascade ) );
        } );
    }

    [ Test ]
    public void OwnershipCascadeOff_OwnedKeyStaysRestrict()
    {
        using var context = Create( new ModelConventions { OwnershipClientCascade = false } );


        Assert.That( OwnershipForeignKey( context ).DeleteBehavior, Is.EqualTo( DeleteBehavior.Restrict ) );
    }

    [ Test ]
    public void EnumsAndUlongsAsText_OnViaConventions()
    {
        using var context = Create( new ModelConventions { EnumsAsText = true, UlongAsText = true } );

        var order  = Order( context );
        var state  = order.FindProperty( nameof( ConventionOrder.State ) )!;
        var serial = order.FindProperty( nameof( ConventionOrder.Serial ) )!;


        Assert.Multiple( () =>
        {
            Assert.That( state.GetProviderClrType(), Is.EqualTo( typeof( string ) ) );
            Assert.That( state.GetMaxLength(), Is.EqualTo( 50 ) );
            Assert.That( state.IsUnicode(), Is.True );
            Assert.That( serial.GetValueConverter()!.ProviderClrType, Is.EqualTo( typeof( string ) ) );
            Assert.That( serial.GetMaxLength(), Is.EqualTo( 20 ) );
            Assert.That( serial.GetValueConverter(), Is.TypeOf<ULongStringConverter>() );
        } );
    }

    [ Test ]
    public void StatusUserMaxLength_CustomValueIsApplied()
    {
        using var context = Create( new ModelConventions { StatusUserMaxLengthValue = 80 } );


        Assert.That( Order( context ).FindProperty( nameof( ConventionOrder.StatusUser ) )!.GetMaxLength(), Is.EqualTo( 80 ) );
    }

    [ Test ]
    public void GuidKeyDefaultSqlOff_ProviderDefaultNotApplied()
    {
        using var context = Create( new ModelConventions { GuidKeyDefaultSql = false }, withSqlServerDefaults: true );


        Assert.Multiple( () =>
        {
            Assert.That( Token( context ).FindProperty( nameof( ConventionToken.Id ) )!.GetDefaultValueSql(), Is.Null );
            Assert.That( Order( context ).FindProperty( nameof( ConventionOrder.CreatedDate ) )!.GetDefaultValueSql(), Is.EqualTo( "(getdate())" ),
                         "CreatedDate default is a separate toggle" );
        } );
    }

    [ Test ]
    public void IdentityContext_ConventionsOverrideApplies()
    {
        using var context = new ConventionIdentityDbContext(
            new DbContextOptionsBuilder<ConventionIdentityDbContext>().UseSqlServer( UnusedConnectionString ).Options );


        Assert.That( Order( context ).FindProperty( nameof( ConventionOrder.Price ) )!.GetPrecision(), Is.Null,
                     "None preset on the Identity base context" );
    }


    private static ConventionDbContext Create( ModelConventions conventions, bool withSqlServerDefaults = false )
        => new( Options<ConventionDbContext>( withSqlServerDefaults ), conventions );

    private static DbContextOptions<TContext> Options<TContext>( bool withSqlServerDefaults = false )
        where TContext : DbContext
    {
        var builder = new DbContextOptionsBuilder<TContext>()
                      .UseSqlServer( UnusedConnectionString )
                      .ReplaceService<IModelCacheKeyFactory, ConventionsModelCacheKeyFactory>();

        if ( withSqlServerDefaults ) { builder.UseEFCoreSqlServer(); }

        return builder.Options;
    }

    private static IEntityType Order( DbContext context ) => context.Model.FindEntityType( typeof( ConventionOrder ) )!;

    private static IEntityType Token( DbContext context ) => context.Model.FindEntityType( typeof( ConventionToken ) )!;

    private static IForeignKey CustomerForeignKey( DbContext context )
        => Order( context ).GetForeignKeys().Single( k => !k.IsOwnership );

    private static IForeignKey OwnershipForeignKey( DbContext context )
        => context.Model.GetEntityTypes().SelectMany( t => t.GetForeignKeys() ).Single( k => k.IsOwnership );
}

/// The conventions under test travel in the constructor; the cache key factory below keeps EF Core's
/// per-context-type model cache from serving one test's model to another.
public sealed class ConventionDbContext( DbContextOptions<ConventionDbContext> options, ModelConventions conventions )
    : BaseDbContext<ConventionDbContext>( options, typeof( ConventionDbContext ).Assembly )
{
    internal ModelConventions ConventionsForTest => conventions;

    public DbSet<ConventionOrder> Orders => Set<ConventionOrder>();

    public DbSet<ConventionCustomer> Customers => Set<ConventionCustomer>();

    public DbSet<ConventionToken> Tokens => Set<ConventionToken>();


    protected override ModelConventions Conventions => conventions;
}

/// No <c>Conventions</c> override: the full-support fallback.
public sealed class DefaultConventionDbContext( DbContextOptions<DefaultConventionDbContext> options )
    : BaseDbContext<DefaultConventionDbContext>( options, typeof( DefaultConventionDbContext ).Assembly )
{
    public DbSet<ConventionOrder> Orders => Set<ConventionOrder>();

    public DbSet<ConventionCustomer> Customers => Set<ConventionCustomer>();

    public DbSet<ConventionToken> Tokens => Set<ConventionToken>();

}

public sealed class ConventionIdentityDbContext( DbContextOptions<ConventionIdentityDbContext> options )
    : BaseIdentityDbContext<ConventionIdentityDbContext, IdentityUser>( options, typeof( ConventionIdentityDbContext ).Assembly )
{
    public DbSet<ConventionOrder> Orders => Set<ConventionOrder>();

    public DbSet<ConventionCustomer> Customers => Set<ConventionCustomer>();


    protected override ModelConventions Conventions => ModelConventions.None;
}

internal sealed class ConventionsModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create( DbContext context, bool designTime )
        => context is ConventionDbContext conventionContext
               ? ( context.GetType(), conventionContext.ConventionsForTest, designTime )
               : ( context.GetType(), designTime );
}

public enum ConventionState
{
    Open,
    Closed
}

/// Every column kind the conventions touch. <c>CreatedDate</c> is nullable on purpose: the convention forcing it
/// required is then visible in the model.
public sealed class ConventionOrder
{
    public int Id { get; set; }

    public decimal Price { get; set; }

    public ConventionState State { get; set; }

    public ulong Serial { get; set; }

    public string? StatusUser { get; set; }

    public DateTime? CreatedDate { get; set; }

    public int CustomerId { get; set; }

    public ConventionCustomer Customer { get; set; } = null!;

    public ConventionAddress Address { get; set; } = null!;
}

public sealed class ConventionCustomer
{
    public int Id { get; set; }

    public string Name { get; set; } = "";
}

[ Owned ]
public sealed class ConventionAddress
{
    public string City { get; set; } = "";
}

/// Guid key: the provider's sequential default applies through the convention.
public sealed class ConventionToken : IBaseEntity<Guid>
{
    public Guid Id { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? UpdatedDate { get; set; }
}

/// Only reachable through its assembly configuration: proves the ApplyConfigurationsFromAssembly toggle.
public sealed class ConventionMarker
{
    public int Id { get; set; }

    public string Code { get; set; } = "";
}

public sealed class ConventionMarkerConfiguration : IEntityTypeConfiguration<ConventionMarker>
{
    public void Configure( EntityTypeBuilder<ConventionMarker> builder )
        => builder.HasIndex( m => m.Code ).IsUnique();
}
