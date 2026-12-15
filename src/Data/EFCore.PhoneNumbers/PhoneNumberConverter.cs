using PhoneNumbers;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>Stores a <see cref="PhoneNumber"/> as E.164 text, e.g. <c>+966501234567</c>.</summary>
public class PhoneNumberConverter : ValueConverter<PhoneNumber, string>
{
    /// <summary>Creates the converter.</summary>
    /// <param name="defaultRegion">
    /// The region (ISO 3166-1 alpha-2, e.g. <c>SA</c>) used to read numbers stored without a country code.
    /// <see langword="null"/> means stored text must be in international format, with a leading <c>+</c>. The parameter is required (pass <see langword="null"/> explicitly): EF Core clones a converter through a parameterless constructor when one exists, which would silently drop the region.
    /// </param>
    public PhoneNumberConverter( string? defaultRegion ) : base( m => PhoneNumberUtil.GetInstance().Format( m, PhoneNumberFormat.E164 ),
                                                                          s => PhoneNumberUtil.GetInstance().Parse( s, defaultRegion ) ) { }
}
