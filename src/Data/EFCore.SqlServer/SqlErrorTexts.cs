using System.Resources;

namespace ZhEaIsNsAaBn.EFCore.SqlServer;

/// <summary>
/// The built-in SQL Server error texts, keyed by <see cref="Error.Code"/>: English in the neutral
/// resources, Arabic in the <c>ar</c> satellite. Register them with error localization so a
/// classified error answers in the request culture:
/// <code>services.AddErrorLocalization( o =&gt; o.AddResources( SqlErrorTexts.ResourceManager ) );</code>
/// App sources registered before this one win, so any text can be overridden per app.
/// </summary>
public static class SqlErrorTexts
{
    /// <summary>The resource manager over <c>SqlErrors.resx</c> / <c>SqlErrors.ar.resx</c>.</summary>
    public static ResourceManager ResourceManager { get; } =
        new( "ZhEaIsNsAaBn.EFCore.SqlServer.SqlErrors", typeof( SqlErrorTexts ).Assembly );
}
