using PhoneNumbers;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>Stores a <see cref="PhoneNumber"/> as E.164 text, e.g. <c>+966501234567</c>.</summary>
public class PhoneNumberConverter : ValueConverter<PhoneNumber, string>
{
    /// <summary>Creates the converter.</summary>
    public PhoneNumberConverter() : base( m => PhoneNumberUtil.GetInstance().Format( m, PhoneNumberFormat.E164 ),
                                          s => PhoneNumberUtil.GetInstance().Parse( s, null ) ) { }
}
