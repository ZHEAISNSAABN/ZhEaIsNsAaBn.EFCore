using PhoneNumbers;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Nullable version of <see cref="PhoneNumberConverter"/>; empty text reads as <see langword="null"/>. Text without a <c>+</c>
/// country code is read as a Saudi (<c>SA</c>) number.
/// </summary>
public class NullablePhoneNumberConverter : ValueConverter<PhoneNumber?, string?>
{
    /// <summary>Creates the converter.</summary>
    public NullablePhoneNumberConverter() : base( m => m != null ? PhoneNumberUtil.GetInstance().Format( m, PhoneNumberFormat.E164 ) : null,
                                                  s => !string.IsNullOrWhiteSpace( s ) ? PhoneNumberUtil.GetInstance().Parse( s, "SA" ) : null ) { }
}
