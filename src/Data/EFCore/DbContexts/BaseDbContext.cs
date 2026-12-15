using System.Reflection;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Base <see cref="DbContext"/> with the shared model conventions: required <c>CreatedDate</c>, decimals with precision 18 and
/// scale 2, restrict-delete foreign keys, and every <see cref="IEntityTypeConfiguration{TEntity}"/> in the configuration
/// assembly. <c>PhoneNumber</c> columns are opt-in through the ZhEaIsNsAaBn.EFCore.PhoneNumbers package
/// (<c>modelBuilder.ConfigurePhoneNumberProperties()</c> in <see cref="CustomConfiguration"/>); this package carries no
/// libphonenumber dependency. Database defaults (<c>CreatedDate</c>, sequential Guid keys) come from the provider package, e.g.
/// <c>UseEFCoreSqlServer()</c> (<c>getdate()</c>, <c>NEWSEQUENTIALID()</c>). Audit fields (<c>UpdatedDate</c> included) are stamped
/// only by <see cref="AuditInterceptor{TId}"/> (<c>WithAuditing&lt;TId&gt;()</c>).
/// </summary>
/// <remarks>
/// <c>OnModelCreating</c> is sealed. Put model configuration in <see cref="CustomConfiguration"/>.
/// </remarks>
/// <typeparam name="TAppDbContext">The application's context type (for typed <see cref="DbContextOptions{TContext}"/>).</typeparam>
public abstract class BaseDbContext< TAppDbContext > : DbContext
    where TAppDbContext : DbContext
{
    private readonly Assembly _configurationAssembly;


    /// <summary>Creates the context; configure the provider in <c>OnConfiguring</c>.</summary>
    /// <param name="configurationAssembly">The assembly whose <see cref="IEntityTypeConfiguration{TEntity}"/> classes are applied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="configurationAssembly"/> is <see langword="null"/>.</exception>
    protected BaseDbContext( Assembly configurationAssembly )
    {
        ArgumentNullException.ThrowIfNull( configurationAssembly );

        _configurationAssembly = configurationAssembly;
    }

    /// <summary>Creates the context with options from DI.</summary>
    /// <param name="options">The context options.</param>
    /// <param name="configurationAssembly">The assembly whose <see cref="IEntityTypeConfiguration{TEntity}"/> classes are applied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="configurationAssembly"/> is <see langword="null"/>.</exception>
    protected BaseDbContext( DbContextOptions<TAppDbContext> options, Assembly configurationAssembly ) : base( options )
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

    /// <summary>Applies the shared conventions, <see cref="CustomConfiguration"/> and the assembly configurations.</summary>
    /// <param name="modelBuilder">The model builder.</param>
    protected sealed override void OnModelCreating( ModelBuilder modelBuilder )
    {
        ArgumentNullException.ThrowIfNull( modelBuilder );

        BaseDbContextConfiguration.OnModelCreating( modelBuilder, CustomConfiguration, _configurationAssembly, this.GetModelDefaultsProvider() );


        base.OnModelCreating( modelBuilder );
    }
}
