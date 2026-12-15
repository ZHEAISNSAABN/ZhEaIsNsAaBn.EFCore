using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.SqlServer.Tests.TestDb;

namespace ZhEaIsNsAaBn.EFCore.SqlServer.Tests;

/// The provider-neutral conventions plus <c>UseEFCoreSqlServer()</c> must give the same SQL Server schema as the old
/// SQL Server-specific conventions: an existing database needs no migration.
[ TestFixture ]
public class ModelDiffTests
{
    private const string UnusedConnectionString = "Server=unused;Database=unused";

    private static readonly string[] _defaultedColumns = [ "Gadgets.CreatedDate", "Tokens.CreatedDate", "Tokens.Id" ];


    [ Test ]
    public void NewConventionsWithUseEFCoreSqlServer_MatchTheLegacyModel_EmptyMigration()
    {
        using var legacy  = new LegacyGadgetDbContext( new DbContextOptionsBuilder<LegacyGadgetDbContext>().UseSqlServer( UnusedConnectionString ).Options );
        using var current = new GadgetDbContext( new DbContextOptionsBuilder<GadgetDbContext>().UseSqlServer( UnusedConnectionString ).UseEFCoreSqlServer().Options );


        var operations = Diff( legacy, current );


        Assert.That( operations.Select( o => o.GetType().Name ), Is.Empty );
    }

    [ Test ]
    public void NewConventionsWithoutUseEFCoreSqlServer_DropTheDefaults()
    {
        using var legacy  = new LegacyGadgetDbContext( new DbContextOptionsBuilder<LegacyGadgetDbContext>().UseSqlServer( UnusedConnectionString ).Options );
        using var current = new GadgetDbContext( new DbContextOptionsBuilder<GadgetDbContext>().UseSqlServer( UnusedConnectionString ).Options );


        var altered = Diff( legacy, current ).OfType<AlterColumnOperation>().Select( o => $"{o.Table}.{o.Name}" ).ToList();


        Assert.That( altered, Is.EquivalentTo( _defaultedColumns ),
                     "only the default SQL differs, which proves the diff test can see it" );
    }

    [ Test ]
    public void NewConventions_ColumnTypesOnSqlServer()
    {
        using var current = new GadgetDbContext( new DbContextOptionsBuilder<GadgetDbContext>().UseSqlServer( UnusedConnectionString ).UseEFCoreSqlServer().Options );

        var table = current.GetService<IDesignTimeModel>().Model.GetRelationalModel().Tables.Single( t => string.Equals( t.Name, "Gadgets", StringComparison.Ordinal ) );


        Assert.Multiple( () =>
        {
            Assert.That( table.FindColumn( "Price" )!.StoreType, Is.EqualTo( "decimal(18,2)" ) );
            Assert.That( table.FindColumn( "Colour" )!.StoreType, Is.EqualTo( "nvarchar(50)" ) );
            Assert.That( table.FindColumn( "Serial" )!.StoreType, Is.EqualTo( "nvarchar(20)" ) );
            Assert.That( table.FindColumn( "CreatedDate" )!.DefaultValueSql, Is.EqualTo( "(getdate())" ) );
        } );
    }


    private static IReadOnlyList<MigrationOperation> Diff( DbContext source, DbContext target )
        => target.GetService<IMigrationsModelDiffer>()
                 .GetDifferences( source.GetService<IDesignTimeModel>().Model.GetRelationalModel(), target.GetService<IDesignTimeModel>().Model.GetRelationalModel() );
}
