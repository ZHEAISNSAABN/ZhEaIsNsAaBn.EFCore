using System.Reflection;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Model conventions shared by <see cref="BaseDbContext{TAppDbContext}"/> and the Identity variants. Provider-neutral: lengths,
/// Unicode and precision are facets; default-value SQL comes from the context's <see cref="IModelDefaultsProvider"/>.
/// </summary>
internal static class BaseDbContextConfiguration
{
    private const int EnumLength  = 50;
    private const int ULongLength = 20;


    internal static void OnModelCreating( ModelBuilder modelBuilder, Action<ModelBuilder> customConfiguration, Assembly configurationAssembly, IModelDefaultsProvider? defaults, ModelConventions conventions )
    {
        if ( conventions.BaseEntityDefaults ) { ConfigureBaseEntityDefaults( modelBuilder, defaults?.CreatedDateDefaultSql ); }

        if ( conventions.DecimalPrecision ) { ConfigureDecimalProperties( modelBuilder, conventions.DecimalPrecisionValue, conventions.DecimalScale ); }

        if ( conventions.RestrictDeleteBehaviors ) { ConfigureDeleteBehaviors( modelBuilder ); }


        customConfiguration( modelBuilder );

        if ( conventions.ApplyConfigurationsFromAssembly ) { modelBuilder.ApplyConfigurationsFromAssembly( configurationAssembly ); }


        if ( conventions.OwnershipClientCascade ) { ConfigureOwnershipDeleteBehaviors( modelBuilder ); }

        if ( conventions.EnumsAsText ) { ConfigureEnumsProperties( modelBuilder ); }

        if ( conventions.UlongAsText ) { ConfigureUlongProperties( modelBuilder ); }

        if ( conventions.StatusUserMaxLength ) { ConfigureStatus( modelBuilder, conventions.StatusUserMaxLengthValue ); }

        if ( conventions.GuidKeyDefaultSql ) { ConfigureGuidId( modelBuilder, defaults?.GuidKeyDefaultSql ); }
    }

    internal static void ConfigureEnumsProperties( ModelBuilder modelBuilder )
    {
        foreach ( var property in modelBuilder.Model.GetEntityTypes().SelectMany( t => t.GetProperties() ).Where( p => p.ClrType.IsEnum ) )
        {
            // Stored as the enum name: Unicode text of 50 (nvarchar(50) on SQL Server).
            property.SetProviderClrType( typeof( string ) );
            property.SetMaxLength( EnumLength );
            property.SetIsUnicode( true );
        }
    }

    internal static void ConfigureUlongProperties( ModelBuilder modelBuilder )
    {
        foreach ( var property in modelBuilder.Model.GetEntityTypes()
                                              .SelectMany( t => t.GetProperties() )
                                              .Where( p => p.ClrType == typeof( ulong ) || p.ClrType == typeof( ulong? ) ) )
        {
            property.SetMaxLength( ULongLength );
            property.SetIsUnicode( true );
            property.SetValueConverter( new ULongStringConverter() );
        }
    }

    private static void ConfigureBaseEntityDefaults( ModelBuilder modelBuilder, string? createdDateDefaultSql )
    {
        foreach ( var entity in modelBuilder.Model.GetEntityTypes() )
        {
            if ( entity.FindProperty( nameof( IBaseTrackableEntity.CreatedDate ) ) is { } createdDate )
            {
                createdDate.IsNullable = false;

                // The database fills it only when the provider supplies the SQL; otherwise the app sets it.
                if ( createdDateDefaultSql is null ) { continue; }


                createdDate.ValueGenerated = ValueGenerated.OnAdd;
                createdDate.SetDefaultValueSql( createdDateDefaultSql );
            }
        }
    }

    private static void ConfigureDecimalProperties( ModelBuilder modelBuilder, int precision, int scale )
    {
        foreach ( var property in modelBuilder.Model.GetEntityTypes()
                                              .SelectMany( t => t.GetProperties() )
                                              .Where( p => p.ClrType == typeof( decimal ) || p.ClrType == typeof( decimal? ) ) )
        {
            property.SetPrecision( precision );
            property.SetScale( scale );
        }
    }

    private static void ConfigureDeleteBehaviors( ModelBuilder modelBuilder )
    {
        foreach ( var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany( e => e.GetForeignKeys() ) )
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    // An owned entity goes with its owner: a Restrict ownership makes Remove( owner ) throw. ClientCascade deletes the tracked owned
    // entries and keeps the database foreign key at NO ACTION, so the schema (and the migration diff) doesn't change.
    private static void ConfigureOwnershipDeleteBehaviors( ModelBuilder modelBuilder )
    {
        foreach ( var foreignKey in modelBuilder.Model.GetEntityTypes()
                                                .SelectMany( e => e.GetForeignKeys() )
                                                .Where( k => k.IsOwnership && k.DeleteBehavior == DeleteBehavior.Restrict ) )
        {
            foreignKey.DeleteBehavior = DeleteBehavior.ClientCascade;
        }
    }

    private static void ConfigureGuidId( ModelBuilder modelBuilder, string? guidKeyDefaultSql )
    {
        if ( guidKeyDefaultSql is null ) { return; }


        foreach ( var property in modelBuilder.Model.GetEntityTypes()
                                              .Select( e => e.FindPrimaryKey() )
                                              .OfType<IMutableKey>()
                                              .SelectMany( k => k.Properties )
                                              .Where( p => p.ClrType == typeof( Guid ) ) )
        {
            property.SetDefaultValueSql( guidKeyDefaultSql );
        }
    }

    private static void ConfigureStatus( ModelBuilder modelBuilder, int maxLength )
    {
        foreach ( var entity in modelBuilder.Model.GetEntityTypes() )
        {
            entity.FindProperty( nameof( IStatusEntity.StatusUser ) )?.SetMaxLength( maxLength );
        }
    }
}
