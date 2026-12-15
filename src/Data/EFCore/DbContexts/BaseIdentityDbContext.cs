using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary><see cref="BaseIdentityDbContext{TAppDbContext, TIdentityUser, TIdentityRole, TIdentityKey}"/> with <see cref="IdentityRole"/> and <see cref="string"/> keys.</summary>
/// <typeparam name="TAppDbContext">The application's context type.</typeparam>
/// <typeparam name="TIdentityUser">The user type.</typeparam>
public abstract class BaseIdentityDbContext< TAppDbContext, TIdentityUser > : BaseIdentityDbContext<TAppDbContext, TIdentityUser, IdentityRole, string>
    where TAppDbContext : IdentityDbContext<TIdentityUser, IdentityRole, string>
    where TIdentityUser : IdentityUser<string>
{
    /// <inheritdoc cref="BaseIdentityDbContext{TAppDbContext, TIdentityUser, TIdentityRole, TIdentityKey}(Assembly)" />
    protected BaseIdentityDbContext( Assembly configurationAssembly ) : base( configurationAssembly ) { }

    /// <inheritdoc cref="BaseIdentityDbContext{TAppDbContext, TIdentityUser, TIdentityRole, TIdentityKey}(DbContextOptions{TAppDbContext}, Assembly)" />
    protected BaseIdentityDbContext( DbContextOptions<TAppDbContext> options, Assembly configurationAssembly ) : base( options, configurationAssembly ) { }
}

/// <summary><see cref="BaseIdentityDbContext{TAppDbContext, TIdentityUser, TIdentityRole, TIdentityKey}"/> with <see cref="IdentityRole{TKey}"/>.</summary>
/// <typeparam name="TAppDbContext">The application's context type.</typeparam>
/// <typeparam name="TIdentityUser">The user type.</typeparam>
/// <typeparam name="TIdentityKey">The Identity key type.</typeparam>
[ System.Diagnostics.CodeAnalysis.SuppressMessage( "Design", "S2436:Types and methods should not have too many generic parameters", Justification = "Mirrors ASP.NET Core Identity's IdentityDbContext<TUser, TRole, TKey> plus the app's own context type." ) ]
public abstract class BaseIdentityDbContext< TAppDbContext, TIdentityUser, TIdentityKey >
    : BaseIdentityDbContext<TAppDbContext, TIdentityUser, IdentityRole<TIdentityKey>, TIdentityKey>
    where TAppDbContext : IdentityDbContext<TIdentityUser, IdentityRole<TIdentityKey>, TIdentityKey>
    where TIdentityUser : IdentityUser<TIdentityKey>
    where TIdentityKey : IEquatable<TIdentityKey>
{
    /// <inheritdoc cref="BaseIdentityDbContext{TAppDbContext, TIdentityUser, TIdentityRole, TIdentityKey}(Assembly)" />
    protected BaseIdentityDbContext( Assembly configurationAssembly ) : base( configurationAssembly ) { }

    /// <inheritdoc cref="BaseIdentityDbContext{TAppDbContext, TIdentityUser, TIdentityRole, TIdentityKey}(DbContextOptions{TAppDbContext}, Assembly)" />
    protected BaseIdentityDbContext( DbContextOptions<TAppDbContext> options, Assembly configurationAssembly ) : base( options, configurationAssembly ) { }
}

/// <summary>
/// ASP.NET Core Identity version of <see cref="BaseDbContext{TAppDbContext}"/>: same conventions and sealed <c>OnModelCreating</c>.
/// Put model configuration in <see cref="CustomConfiguration"/>; audit fields come from <c>WithAuditing&lt;TId&gt;()</c>.
/// </summary>
/// <remarks><typeparamref name="TIdentityKey"/> follows Identity (<see cref="string"/> by default), not the entity-key rule.</remarks>
/// <typeparam name="TAppDbContext">The application's context type.</typeparam>
/// <typeparam name="TIdentityUser">The user type.</typeparam>
/// <typeparam name="TIdentityRole">The role type.</typeparam>
/// <typeparam name="TIdentityKey">The Identity key type.</typeparam>
[ System.Diagnostics.CodeAnalysis.SuppressMessage( "Design", "S2436:Types and methods should not have too many generic parameters", Justification = "Mirrors ASP.NET Core Identity's IdentityDbContext<TUser, TRole, TKey> plus the app's own context type." ) ]
public abstract class BaseIdentityDbContext< TAppDbContext, TIdentityUser, TIdentityRole, TIdentityKey >
    : IdentityDbContext<TIdentityUser, TIdentityRole, TIdentityKey>
    where TAppDbContext : IdentityDbContext<TIdentityUser, TIdentityRole, TIdentityKey>
    where TIdentityUser : IdentityUser<TIdentityKey>
    where TIdentityRole : IdentityRole<TIdentityKey>
    where TIdentityKey : IEquatable<TIdentityKey>
{
    private readonly Assembly _configurationAssembly;


    /// <summary>Creates the context; configure the provider in <c>OnConfiguring</c>.</summary>
    /// <param name="configurationAssembly">The assembly whose <see cref="IEntityTypeConfiguration{TEntity}"/> classes are applied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="configurationAssembly"/> is <see langword="null"/>.</exception>
    protected BaseIdentityDbContext( Assembly configurationAssembly )
    {
        ArgumentNullException.ThrowIfNull( configurationAssembly );

        _configurationAssembly = configurationAssembly;
    }

    /// <summary>Creates the context with options from DI.</summary>
    /// <param name="options">The context options.</param>
    /// <param name="configurationAssembly">The assembly whose <see cref="IEntityTypeConfiguration{TEntity}"/> classes are applied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="configurationAssembly"/> is <see langword="null"/>.</exception>
    protected BaseIdentityDbContext( DbContextOptions<TAppDbContext> options, Assembly configurationAssembly ) : base( options )
    {
        ArgumentNullException.ThrowIfNull( configurationAssembly );

        _configurationAssembly = configurationAssembly;
    }


    /// <summary>Override to configure the model. Runs after the shared conventions and before the assembly configurations.</summary>
    /// <param name="modelBuilder">The model builder.</param>
    public virtual void CustomConfiguration( ModelBuilder modelBuilder ) { }

    /// <summary>Stores every enum property by name as Unicode text of 50 (<c>nvarchar(50)</c> on SQL Server). Call it from <see cref="CustomConfiguration"/> if wanted.</summary>
    /// <param name="modelBuilder">The model builder.</param>
    protected virtual void ConfigureEnumsProperties( ModelBuilder modelBuilder )
    {
        ArgumentNullException.ThrowIfNull( modelBuilder );

        BaseDbContextConfiguration.ConfigureEnumsProperties( modelBuilder );
    }

    /// <summary>Stores every <see cref="ulong"/> property as Unicode text of 20 (<c>nvarchar(20)</c> on SQL Server). Call it from <see cref="CustomConfiguration"/> if wanted.</summary>
    /// <param name="modelBuilder">The model builder.</param>
    protected virtual void ConfigureUlongProperties( ModelBuilder modelBuilder )
    {
        ArgumentNullException.ThrowIfNull( modelBuilder );

        BaseDbContextConfiguration.ConfigureUlongProperties( modelBuilder );
    }

    /// <summary>Applies the shared conventions, <see cref="CustomConfiguration"/>, the assembly configurations and the Identity model.</summary>
    /// <param name="builder">The model builder.</param>
    protected sealed override void OnModelCreating( ModelBuilder builder )
    {
        ArgumentNullException.ThrowIfNull( builder );

        BaseDbContextConfiguration.OnModelCreating( builder, CustomConfiguration, _configurationAssembly, this.GetModelDefaultsProvider() );


        base.OnModelCreating( builder );
    }
}
