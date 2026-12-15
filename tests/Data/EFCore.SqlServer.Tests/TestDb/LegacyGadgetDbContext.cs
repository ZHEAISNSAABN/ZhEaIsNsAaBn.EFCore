using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using PhoneNumbers;
using ZhEaIsNsAaBn.EFCore;

namespace ZhEaIsNsAaBn.EFCore.SqlServer.Tests.TestDb;

/// <summary>
/// The same model with the conventions as they were before the provider split (SQL Server column types and default SQL written
/// in Core). The migration diff against <see cref="GadgetDbContext"/> + <c>UseEFCoreSqlServer()</c> must be empty.
/// </summary>
public sealed class LegacyGadgetDbContext( DbContextOptions<LegacyGadgetDbContext> options ) : DbContext( options )
{
    public DbSet<Gadget> Gadgets => Set<Gadget>();

    public DbSet<Token> Tokens => Set<Token>();


    protected override void OnModelCreating( ModelBuilder modelBuilder )
    {
        foreach ( var entity in modelBuilder.Model.GetEntityTypes() )
        {
            if ( entity.FindProperty( "CreatedDate" ) is { } createdDate )
            {
                createdDate.IsNullable     = false;
                createdDate.ValueGenerated = ValueGenerated.OnAdd;
                createdDate.SetDefaultValueSql( "(getdate())" );
            }
        }

        foreach ( var property in Properties( modelBuilder ).Where( p => p.ClrType == typeof( decimal ) || p.ClrType == typeof( decimal? ) ) )
        {
            property.SetColumnType( "decimal(18,2)" );
        }

        foreach ( var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany( e => e.GetForeignKeys() ) )
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }


        modelBuilder.Entity<Token>().HasIndex( x => x.Code ).IsUnique();

        foreach ( var property in Properties( modelBuilder ).Where( p => p.ClrType.IsEnum ) )
        {
            property.SetColumnType( "nvarchar(50)" );
        }

        foreach ( var property in Properties( modelBuilder ).Where( p => p.ClrType == typeof( ulong ) || p.ClrType == typeof( ulong? ) ) )
        {
            property.SetColumnType( "nvarchar(20)" );
            property.SetValueConverter( new ULongStringConverter() );
        }


        modelBuilder.Ignore<PhoneNumber>();

        foreach ( var property in modelBuilder.Model.GetEntityTypes()
                                              .Select( e => e.FindPrimaryKey() )
                                              .OfType<IMutableKey>()
                                              .SelectMany( k => k.Properties )
                                              .Where( p => p.ClrType == typeof( Guid ) ) )
        {
            property.SetDefaultValueSql( "NEWSEQUENTIALID()" );
        }
    }


    private static IEnumerable<IMutableProperty> Properties( ModelBuilder modelBuilder ) => modelBuilder.Model.GetEntityTypes().SelectMany( t => t.GetProperties() );
}
