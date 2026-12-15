using System.Reflection;
using PhoneNumbers;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// The opt-in <see cref="PhoneNumber"/> model convention. It lives in this package, not in
/// ZhEaIsNsAaBn.EFCore, so an app without phone columns never carries the libphonenumber dependency.
/// </summary>
public static class PhoneNumberModelBuilderExtensions
{
    /// <summary>
    /// Stores every <see cref="PhoneNumber"/> property as E.164 text: <see cref="PhoneNumberConverter"/> for required
    /// properties, <see cref="NullablePhoneNumberConverter"/> for nullable ones, and ignores the <see cref="PhoneNumber"/>
    /// type itself as an entity. Call it from <c>CustomConfiguration</c> (or <c>OnModelCreating</c> on a plain
    /// <see cref="DbContext"/>). EF Core discovery alone treats a <see cref="PhoneNumber"/> property as a navigation, so
    /// this convention also creates the scalar property where discovery did not. Without this call, a model with
    /// <see cref="PhoneNumber"/> properties fails to build - <see cref="PhoneNumber"/> has no key - so a forgotten call
    /// is loud, never a silent wrong mapping. An entity introduced only by an <c>IEntityTypeConfiguration</c> after this
    /// call needs <c>HasConversion</c> in that configuration instead.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <param name="defaultRegion">
    /// The region (ISO 3166-1 alpha-2, e.g. <c>SA</c>) used to read numbers stored in national format, without a
    /// country code. <see langword="null"/> (the default) means stored text must be in international format, with a
    /// leading <c>+</c>. The region is converter state, not model state: changing it produces no migration diff.
    /// </param>
    /// <returns>The same <paramref name="modelBuilder"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="modelBuilder"/> is <see langword="null"/>.</exception>
    public static ModelBuilder ConfigurePhoneNumberProperties( this ModelBuilder modelBuilder, string? defaultRegion = null )
    {
        ArgumentNullException.ThrowIfNull( modelBuilder );

        // Scalar PhoneNumber properties a configuration already declared.
        foreach ( var property in modelBuilder.Model.GetEntityTypes()
                                              .SelectMany( t => t.GetProperties() )
                                              .Where( p => p.ClrType == typeof( PhoneNumber ) ) )
        {
            property.SetValueConverter( Converter( property.IsNullable, defaultRegion ) );
        }

        // PhoneNumber CLR properties discovery left as navigations: create the scalar property.
        var nullability = new NullabilityInfoContext();

        foreach ( var entityType in modelBuilder.Model.GetEntityTypes()
                                                       .Where( t => t.ClrType != typeof( PhoneNumber ) && !t.HasSharedClrType )
                                                       .ToList() )
        {
            foreach ( var clrProperty in entityType.ClrType.GetProperties()
                                                           .Where( p => p.PropertyType == typeof( PhoneNumber ) && p.CanRead && p.CanWrite ) )
            {
                if ( entityType.FindProperty( clrProperty.Name ) is not null ) { continue; }

                var isNullable = nullability.Create( clrProperty ).ReadState == NullabilityState.Nullable;

                modelBuilder.Entity( entityType.ClrType )
                            .Property<PhoneNumber>( clrProperty.Name )
                            .HasConversion( Converter( isNullable, defaultRegion ) )
                            .IsRequired( !isNullable );
            }
        }


        modelBuilder.Ignore<PhoneNumber>();

        return modelBuilder;
    }


    private static ValueConverter Converter( bool isNullable, string? defaultRegion )
        => isNullable ? new NullablePhoneNumberConverter( defaultRegion ) : new PhoneNumberConverter( defaultRegion );
}
