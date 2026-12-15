using System.Reflection;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace ZhEaIsNsAaBn.EFCore;

internal static class AuditStamperExtensions
{
    /// <summary>The auditing interceptor added to this context's options, or <see langword="null"/>.</summary>
    internal static IAuditStamper? FindAuditStamper( this DbContext context )
        => context.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.Interceptors?.OfType<IAuditStamper>().LastOrDefault();

    /// <summary>The interceptor, or a clear <see cref="InvalidOperationException"/>.</summary>
    internal static IAuditStamper RequireAuditStamper( this DbContext context )
        => context.FindAuditStamper()
           ?? throw new InvalidOperationException( $"Auditing is not enabled for {context.GetType().Name}: add .WithAuditing<TId>( o => ... ) after its WithDbContext<T>() "
                                                   + "(or options.UseAuditing<TId>( ... ))." );

    /// <summary>Checks that a *ById property holds the stamper's key type (TId or TId?).</summary>
    internal static void CheckIdType( this IAuditStamper stamper, Type entityType, PropertyInfo property )
    {
        var type = Nullable.GetUnderlyingType( property.PropertyType ) ?? property.PropertyType;

        if ( type != stamper.IdType )
        {
            throw new InvalidOperationException( $"{entityType.Name}.{property.Name} is {property.PropertyType.Name}, but auditing stamps {stamper.IdType.Name} user keys." );
        }
    }
}
