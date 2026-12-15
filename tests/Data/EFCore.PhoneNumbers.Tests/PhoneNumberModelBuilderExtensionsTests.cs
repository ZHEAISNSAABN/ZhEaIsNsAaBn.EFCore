using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using PhoneNumbers;

namespace ZhEaIsNsAaBn.EFCore.PhoneNumbers.Tests;

/// The opt-in convention on a plain <see cref="DbContext"/>: converters land on the properties,
/// <see cref="PhoneNumber"/> is not an entity, and forgetting the call fails model building.
[ TestFixture ]
public class PhoneNumberModelBuilderExtensionsTests
{
    private const string UnusedConnectionString = "Server=unused;Database=unused";


    [ Test ]
    public void ConfigurePhoneNumberProperties_PropertiesGetConverters_PhoneNumberIsNotAnEntity()
    {
        using var context = new ContactDbContext( Options<ContactDbContext>() );


        var contact = context.Model.FindEntityType( typeof( Contact ) );


        Assert.Multiple( () =>
        {
            Assert.That( contact, Is.Not.Null );
            Assert.That( contact!.FindProperty( nameof( Contact.Mobile ) )!.GetValueConverter(), Is.TypeOf<PhoneNumberConverter>() );
            Assert.That( contact.FindProperty( nameof( Contact.Backup ) )!.GetValueConverter(), Is.TypeOf<NullablePhoneNumberConverter>() );
            Assert.That( context.Model.FindEntityType( typeof( PhoneNumber ) ), Is.Null );
        } );
    }

    [ Test ]
    public void ConfigurePhoneNumberProperties_WithRegion_ConverterReadsNationalText()
    {
        // A distinct context type: EF Core caches the model per context type, so the region is fixed per type.
        using var context = new SaudiContactDbContext( Options<SaudiContactDbContext>() );

        var converter = context.Model.FindEntityType( typeof( Contact ) )!
                                     .FindProperty( nameof( Contact.Mobile ) )!
                                     .GetValueConverter()!;


        var read = converter.ConvertFromProvider( "0501234567" );


        Assert.That( PhoneNumberUtil.GetInstance().Format( (PhoneNumber)read!, PhoneNumberFormat.E164 ), Is.EqualTo( "+966501234567" ) );
    }

    [ Test ]
    public void ConfigurePhoneNumberProperties_NullModelBuilder_Throws()
    {
        ModelBuilder modelBuilder = null!;


        Assert.That( () => modelBuilder.ConfigurePhoneNumberProperties(), Throws.TypeOf<ArgumentNullException>() );
    }

    [ Test ]
    public void WithoutTheConvention_PhoneNumberProperties_FailModelBuilding()
    {
        using var context = new UnconfiguredContactDbContext( Options<UnconfiguredContactDbContext>() );


        Assert.That( () => _ = context.Model, Throws.TypeOf<InvalidOperationException>() );
    }


    private static DbContextOptions<TContext> Options<TContext>()
        where TContext : DbContext
        => new DbContextOptionsBuilder<TContext>().UseSqlServer( UnusedConnectionString ).Options;
}

/// A plain context (no ZhEaIsNsAaBn.EFCore) with the convention applied, international format only.
public sealed class ContactDbContext( DbContextOptions<ContactDbContext> options ) : DbContext( options )
{
    public DbSet<Contact> Contacts => Set<Contact>();


    protected override void OnModelCreating( ModelBuilder modelBuilder ) => modelBuilder.ConfigurePhoneNumberProperties();
}

/// The same model with a Saudi default region for national-format numbers.
public sealed class SaudiContactDbContext( DbContextOptions<SaudiContactDbContext> options ) : DbContext( options )
{
    public DbSet<Contact> Contacts => Set<Contact>();


    protected override void OnModelCreating( ModelBuilder modelBuilder ) => modelBuilder.ConfigurePhoneNumberProperties( "SA" );
}

/// The same model without the convention: building it must fail.
public sealed class UnconfiguredContactDbContext( DbContextOptions<UnconfiguredContactDbContext> options ) : DbContext( options )
{
    public DbSet<Contact> Contacts => Set<Contact>();
}

public sealed class Contact
{
    public int Id { get; set; }

    public PhoneNumber Mobile { get; set; } = null!;

    public PhoneNumber? Backup { get; set; }
}
