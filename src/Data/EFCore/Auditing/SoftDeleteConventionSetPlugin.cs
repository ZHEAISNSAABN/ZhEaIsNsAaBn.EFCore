using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;

namespace ZhEaIsNsAaBn.EFCore;

[ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by EF Core through TryAdd<IConventionSetPlugin, SoftDeleteConventionSetPlugin>()." ) ]
internal sealed class SoftDeleteConventionSetPlugin : IConventionSetPlugin
{
    public ConventionSet ModifyConventions( ConventionSet conventionSet )
    {
        ArgumentNullException.ThrowIfNull( conventionSet );

        conventionSet.ModelFinalizingConventions.Add( new SoftDeleteQueryFilterConvention() );

        return conventionSet;
    }
}
