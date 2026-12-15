using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.EFCore.Tests.Integration;

/// Replaces <c>RepositoryRegistrationTests</c> (<c>WithRepository</c> / <c>GetRepositoryInstance</c>, dropped): an app writes its own
/// domain repository on <see cref="DbContext"/>, registers it with plain DI and gets it by constructor injection; it shares the request's
/// scoped context and saves through <c>SaveChangesSafeAsync</c>.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public class AppRepositoryTests
{
    [ OneTimeSetUp ]
    public Task CreateDatabaseAsync() => SqlServerContainerFixture.CreateDatabaseAsync( "AppRepositoryTests" );


    [ Test ]
    public async Task AppRepository_ResolvedFromDi_SavesThroughTheScopedContext()
    {
        await using var root  = Services().BuildServiceProvider( new ServiceProviderOptions { ValidateScopes = true } );
        await using var scope = root.CreateAsyncScope();
        var             repository = scope.ServiceProvider.GetRequiredService<IWidgetRepository>();


        var saved = await repository.CreateAsync( "registered" );


        Assert.Multiple( () =>
        {
            Assert.That( saved.IsSuccess, Is.True, () => string.Join( "; ", saved.Errors.Select( e => e.Message ) ) );
            Assert.That( saved.Result, Is.GreaterThan( 0 ) );
            Assert.That( repository.CountNamed( "registered" ), Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public async Task AppServices_InOneScope_ShareTheScopedContext()
    {
        await using var root  = Services().BuildServiceProvider( new ServiceProviderOptions { ValidateScopes = true } );
        await using var scope = root.CreateAsyncScope();


        var repository = (WidgetRepository) scope.ServiceProvider.GetRequiredService<IWidgetRepository>();
        var service    = scope.ServiceProvider.GetRequiredService<WidgetService>();


        Assert.Multiple( () =>
        {
            Assert.That( service.Repository, Is.SameAs( repository ), "one repository per scope, by constructor injection" );
            Assert.That( repository.Context, Is.SameAs( scope.ServiceProvider.GetRequiredService<TestDbContext>() ) );
            Assert.That( scope.ServiceProvider.GetRequiredService<IDbContextProvider<TestDbContext>>().GetDbContext(), Is.SameAs( repository.Context ) );
        } );
    }


    private static ServiceCollection Services()
    {
        var services = new ServiceCollection();

        services.AddEFCore()
                .WithDbContext<TestDbContext>( o => o.UseSqlServer( SqlServerContainerFixture.ConnectionString( "AppRepositoryTests" ) ).UseEFCoreSqlServer() )
                .Build();
        services.AddScoped<IWidgetRepository, WidgetRepository>();
        services.AddScoped<WidgetService>();

        return services;
    }


    /// An app's own repository: a thin domain API over the context, no base class.
    private interface IWidgetRepository
    {
        Task<LayerResponse<int>> CreateAsync( string name, CancellationToken cancellationToken = default );

        int CountNamed( string name );
    }

    private sealed class WidgetRepository : IWidgetRepository
    {
        public WidgetRepository( TestDbContext context ) => Context = context;


        public TestDbContext Context { get; }


        public async Task<LayerResponse<int>> CreateAsync( string name, CancellationToken cancellationToken = default )
        {
            var widget = new Widget { Name = name };
            Context.Widgets.Add( widget );


            var saved = await Context.SaveChangesSafeAsync( cancellationToken );


            return saved.IsSuccess ? widget.Id : LayerResponse<int>.Failure( saved.Errors );
        }

        public int CountNamed( string name ) => Context.Widgets.AsNoTracking().Count( w => w.Name == name );
    }

    /// Another app service depending on the repository (was <c>unitOfWork.GetRepositoryInstance&lt;IWidgetRepository&gt;()</c>).
    private sealed class WidgetService
    {
        public WidgetService( IWidgetRepository repository ) => Repository = repository;


        public IWidgetRepository Repository { get; }
    }
}
