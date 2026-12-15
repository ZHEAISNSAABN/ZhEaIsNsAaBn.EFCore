namespace ZhEaIsNsAaBn.EFCore;

/// <summary>Stores a <see cref="ulong"/> as invariant-culture text (SQL Server has no unsigned 64-bit type).</summary>
public class ULongStringConverter : ValueConverter<ulong, string>
{
    /// <summary>Creates the converter.</summary>
    public ULongStringConverter() : base( m => m.ToString( CultureInfo.InvariantCulture ), s => ulong.Parse( s, CultureInfo.InvariantCulture ) ) { }
}
