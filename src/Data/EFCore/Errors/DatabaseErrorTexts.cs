using System.Resources;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// The built-in database error texts, keyed by <see cref="Error.Code"/>: English in the neutral
/// resources, Arabic in the <c>ar</c> satellite. Register them with error localization so a
/// classified error answers in the request culture:
/// <code>services.AddErrorLocalization( o =&gt; o.AddResources( DatabaseErrorTexts.ResourceManager ) );</code>
/// App sources registered before this one win, so any text can be overridden per app.
/// </summary>
public static class DatabaseErrorTexts
{
    /// <summary>The resource manager over <c>DatabaseErrors.resx</c> / <c>DatabaseErrors.ar.resx</c>.</summary>
    public static ResourceManager ResourceManager { get; } =
        new( "ZhEaIsNsAaBn.EFCore.Errors.DatabaseErrors", typeof( DatabaseErrorTexts ).Assembly );
}
