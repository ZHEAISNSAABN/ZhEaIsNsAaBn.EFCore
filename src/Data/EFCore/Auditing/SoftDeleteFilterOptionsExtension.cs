using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Adds a model convention to one context: every root entity type with a soft-delete flag (<c>IDeletableEntity</c> or
/// <c>[SoftDeleteFlag]</c>) gets the query filter <c>!flag</c>, combined with any filter the model already has.
/// The model is built per internal service provider, so contexts without the extension keep an unfiltered model.
/// </summary>
internal sealed class SoftDeleteFilterOptionsExtension : IDbContextOptionsExtension
{
    public SoftDeleteFilterOptionsExtension() => Info = new ExtensionInfo( this );


    public DbContextOptionsExtensionInfo Info { get; }


    public void ApplyServices( IServiceCollection services ) => new EntityFrameworkServicesBuilder( services ).TryAdd<IConventionSetPlugin, SoftDeleteConventionSetPlugin>();

    public void Validate( IDbContextOptions options ) { }


    private sealed class ExtensionInfo : DbContextOptionsExtensionInfo
    {
        public ExtensionInfo( IDbContextOptionsExtension extension ) : base( extension ) { }


        public override bool IsDatabaseProvider => false;

        public override string LogFragment => "using ZhEaIsNsAaBn soft-delete filter ";

        public override int GetServiceProviderHashCode() => 0;

        public override bool ShouldUseSameServiceProvider( DbContextOptionsExtensionInfo other ) => other is ExtensionInfo;

        public override void PopulateDebugInfo( IDictionary<string, string> debugInfo )
        {
            ArgumentNullException.ThrowIfNull( debugInfo );

            debugInfo[ "ZhEaIsNsAaBn:SoftDeleteFilter" ] = "1";
        }
    }
}
