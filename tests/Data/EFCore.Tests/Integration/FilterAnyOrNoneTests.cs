using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;

namespace ZhEaIsNsAaBn.EFCore.Tests.Integration;

/// <c>FilterAnyOrNone</c> against a real SQL Server: the combined OR predicate must translate to
/// SQL (one shared parameter, no client evaluation) and return exactly the matching rows.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public class FilterAnyOrNoneTests
{
    private static readonly string[] _a1G3 = [ "A1", "G3" ];

    private DbContextOptions<TestDbContext> _options = null!;


    [ OneTimeSetUp ]
    public async Task CreateDatabaseAsync()
    {
        _options = await SqlServerContainerFixture.CreateDatabaseAsync( "FilterAnyOrNoneTests" );


        await using var context = new TestDbContext( _options );
        context.Widgets.AddRange( new Widget { Name = "alpha", Code = "A1" },
                                  new Widget { Name = "beta", Code = "B2" },
                                  new Widget { Name = "gamma", Code = "G3" } );
        await context.SaveChangesAsync();
    }

    [ Test ]
    public async Task OrAcrossColumns_TranslatesAndReturnsMatchingRows()
    {
        await using var context = new TestDbContext( _options );
        var             request = new FilterRequest { Name = "alpha", Code = "G3" };

        var query = context.Widgets
                           .FilterAnyOrNone( request,
                                             [
                                                 ( r => r.Name, w => w.Name ),
                                                 ( r => r.Code, w => w.Code )
                                             ] );


        Assert.That( query.ToQueryString(), Does.Contain( " OR " ), "OR combination happens in SQL" );


        var codes = await query.OrderBy( w => w.Code ).Select( w => w.Code ).ToListAsync();


        Assert.That( codes, Is.EqualTo( _a1G3 ) );
    }

    [ Test ]
    public async Task AllBlank_ReturnsNoRows()
    {
        await using var context = new TestDbContext( _options );

        var codes = await context.Widgets
                                 .FilterAnyOrNone( new FilterRequest(),
                                                   [
                                                       ( r => r.Name, w => w.Name ),
                                                       ( r => r.Code, w => w.Code )
                                                   ] )
                                 .Select( w => w.Code )
                                 .ToListAsync();


        Assert.That( codes, Is.Empty );
    }

    private sealed class FilterRequest
    {
        public string Name { get; set; } = "";

        public string Code { get; set; } = "";
    }
}
