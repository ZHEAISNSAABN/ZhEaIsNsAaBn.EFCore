using NUnit.Framework;
using PhoneNumbers;

namespace ZhEaIsNsAaBn.EFCore.PhoneNumbers.Tests;

/// The converters on their own: E.164 round trips, the configurable default region, and the
/// no-region default (stored text must be international).
[ TestFixture ]
public class PhoneNumberConverterTests
{
    private const string SaudiE164     = "+966501234567";
    private const string SaudiNational = "0501234567";


    [ Test ]
    public void PhoneNumberConverter_InternationalText_RoundTripsAsE164()
    {
        var converter = new PhoneNumberConverter( null );

        var stored = converter.ConvertToProvider( PhoneNumberUtil.GetInstance().Parse( SaudiE164, null ) );
        var read   = converter.ConvertFromProvider( SaudiE164 );


        Assert.Multiple( () =>
        {
            Assert.That( stored, Is.EqualTo( SaudiE164 ) );
            Assert.That( PhoneNumberUtil.GetInstance().Format( (PhoneNumber)read!, PhoneNumberFormat.E164 ), Is.EqualTo( SaudiE164 ) );
        } );
    }

    [ Test ]
    public void PhoneNumberConverter_NationalTextWithRegion_ReadsAsThatRegion()
    {
        var converter = new PhoneNumberConverter( "SA" );


        var read = converter.ConvertFromProvider( SaudiNational );


        Assert.That( PhoneNumberUtil.GetInstance().Format( (PhoneNumber)read!, PhoneNumberFormat.E164 ), Is.EqualTo( SaudiE164 ) );
    }

    [ Test ]
    public void PhoneNumberConverter_NationalTextWithoutRegion_Throws()
    {
        var converter = new PhoneNumberConverter( null );


        Assert.That( () => converter.ConvertFromProvider( SaudiNational ), Throws.TypeOf<NumberParseException>() );
    }

    [ Test ]
    public void NullablePhoneNumberConverter_EmptyText_ReadsAsNull()
    {
        var converter = new NullablePhoneNumberConverter( null );


        Assert.Multiple( () =>
        {
            Assert.That( converter.ConvertFromProvider( null ), Is.Null );
            Assert.That( converter.ConvertFromProvider( "" ), Is.Null );
            Assert.That( converter.ConvertFromProvider( "  " ), Is.Null );
            Assert.That( converter.ConvertToProvider( null ), Is.Null );
        } );
    }

    [ Test ]
    public void NullablePhoneNumberConverter_NationalTextWithRegion_ReadsAsThatRegion()
    {
        var converter = new NullablePhoneNumberConverter( "SA" );


        var read = converter.ConvertFromProvider( SaudiNational );


        Assert.That( read, Is.Not.Null );
        Assert.That( PhoneNumberUtil.GetInstance().Format( (PhoneNumber)read!, PhoneNumberFormat.E164 ), Is.EqualTo( SaudiE164 ) );
    }

    [ Test ]
    public void NullablePhoneNumberConverter_NationalTextWithoutRegion_Throws()
    {
        // No silent Saudi fallback: without a configured region, national-format text is an error.
        var converter = new NullablePhoneNumberConverter( null );


        Assert.That( () => converter.ConvertFromProvider( SaudiNational ), Throws.TypeOf<NumberParseException>() );
    }

    [ Test ]
    public void NullablePhoneNumberConverter_InternationalText_RoundTripsAsE164()
    {
        var converter = new NullablePhoneNumberConverter( null );

        var stored = converter.ConvertToProvider( PhoneNumberUtil.GetInstance().Parse( SaudiE164, null ) );
        var read   = converter.ConvertFromProvider( SaudiE164 );


        Assert.Multiple( () =>
        {
            Assert.That( stored, Is.EqualTo( SaudiE164 ) );
            Assert.That( read, Is.Not.Null );
            Assert.That( PhoneNumberUtil.GetInstance().Format( (PhoneNumber)read!, PhoneNumberFormat.E164 ), Is.EqualTo( SaudiE164 ) );
        } );
    }
}
