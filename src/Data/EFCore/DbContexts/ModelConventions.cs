namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Which shared model conventions <see cref="BaseDbContext{TAppDbContext}"/> and the Identity variants apply.
/// Override <c>Conventions</c> on the context to change them; not overriding keeps every convention at its
/// default - the full-support fallback. Start from the defaults and turn off what the app does not want:
/// <code>
/// protected override ModelConventions Conventions =&gt; new() { DecimalPrecision = false, EnumsAsText = true };
/// </code>
/// Or take <see cref="None"/> and turn on only what is wanted. The conventions run around
/// <c>CustomConfiguration</c> and the assembly configurations; each property below says where.
/// </summary>
public sealed class ModelConventions
{
    /// <summary>Every convention at its default: the behavior when <c>Conventions</c> is not overridden.</summary>
    public static ModelConventions Default => new();

    /// <summary>Every convention off: the context applies only <c>CustomConfiguration</c> (and the Identity model, on the Identity variants).</summary>
    public static ModelConventions None => new()
    {
        BaseEntityDefaults              = false,
        DecimalPrecision                = false,
        RestrictDeleteBehaviors         = false,
        OwnershipClientCascade          = false,
        StatusUserMaxLength             = false,
        GuidKeyDefaultSql               = false,
        ApplyConfigurationsFromAssembly = false,
        EnumsAsText                     = false,
        UlongAsText                     = false,
    };


    /// <summary>
    /// <c>CreatedDate</c> is required and, when the provider package supplies one, gets its database default SQL
    /// (e.g. <c>getdate()</c> on SQL Server). Runs before <c>CustomConfiguration</c>. Default: <see langword="true"/>.
    /// </summary>
    public bool BaseEntityDefaults { get; init; } = true;

    /// <summary>
    /// Every <see cref="decimal"/> property gets <see cref="DecimalPrecisionValue"/> / <see cref="DecimalScale"/>.
    /// Runs before <c>CustomConfiguration</c>. Default: <see langword="true"/>.
    /// </summary>
    public bool DecimalPrecision { get; init; } = true;

    /// <summary>The decimal precision (total digits), 1 to 38. Default: 18.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 38.</exception>
    public int DecimalPrecisionValue
    {
        get;
        init => field = value is >= 1 and <= 38
                            ? value
                            : throw new ArgumentOutOfRangeException( nameof( value ), value, "Decimal precision must be between 1 and 38." );
    } = 18;

    /// <summary>The decimal scale (digits after the point), 0 to 38. Default: 2.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 0 to 38.</exception>
    public int DecimalScale
    {
        get;
        init => field = value is >= 0 and <= 38
                            ? value
                            : throw new ArgumentOutOfRangeException( nameof( value ), value, "Decimal scale must be between 0 and 38." );
    } = 2;

    /// <summary>
    /// Every foreign key deletes with <see cref="DeleteBehavior.Restrict"/> - no database cascades unless the app
    /// configures them. Runs before <c>CustomConfiguration</c>, so a configuration can still set a cascade on a
    /// specific relationship. Default: <see langword="true"/>.
    /// </summary>
    public bool RestrictDeleteBehaviors { get; init; } = true;

    /// <summary>
    /// An ownership foreign key still at <see cref="DeleteBehavior.Restrict"/> after the configurations becomes
    /// <see cref="DeleteBehavior.ClientCascade"/>: the owned entity goes with its owner in the change tracker while
    /// the database foreign key stays <c>NO ACTION</c>. Only touches ownership keys that are <c>Restrict</c> at that
    /// point, so with <see cref="RestrictDeleteBehaviors"/> off it applies to ownership keys a configuration set to
    /// <c>Restrict</c> itself. Runs after the assembly configurations. Default: <see langword="true"/>.
    /// </summary>
    public bool OwnershipClientCascade { get; init; } = true;

    /// <summary>
    /// <c>StatusUser</c> gets <see cref="StatusUserMaxLengthValue"/> as its maximum length. Runs after the assembly
    /// configurations. Default: <see langword="true"/>.
    /// </summary>
    public bool StatusUserMaxLength { get; init; } = true;

    /// <summary>The <c>StatusUser</c> maximum length, at least 1. Default: 50.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 1.</exception>
    public int StatusUserMaxLengthValue
    {
        get;
        init => field = value >= 1
                            ? value
                            : throw new ArgumentOutOfRangeException( nameof( value ), value, "StatusUser maximum length must be at least 1." );
    } = 50;

    /// <summary>
    /// Guid primary keys get the provider package's default SQL (e.g. <c>NEWSEQUENTIALID()</c> on SQL Server).
    /// A no-op without a provider package. Runs after the assembly configurations. Default: <see langword="true"/>.
    /// </summary>
    public bool GuidKeyDefaultSql { get; init; } = true;

    /// <summary>
    /// Every <see cref="IEntityTypeConfiguration{TEntity}"/> in the configuration assembly is applied, after
    /// <c>CustomConfiguration</c>. Default: <see langword="true"/>.
    /// </summary>
    public bool ApplyConfigurationsFromAssembly { get; init; } = true;

    /// <summary>
    /// Every enum property is stored by name as Unicode text of 50 (<c>nvarchar(50)</c> on SQL Server). Opt-in,
    /// as it was before conventions were configurable. Runs after the assembly configurations, so it also covers
    /// entities a configuration introduced. Default: <see langword="false"/>.
    /// </summary>
    public bool EnumsAsText { get; init; }

    /// <summary>
    /// Every <see cref="ulong"/> property is stored as Unicode text of 20 (<c>nvarchar(20)</c> on SQL Server).
    /// Opt-in, as it was before conventions were configurable. Runs after the assembly configurations, so it also
    /// covers entities a configuration introduced. Default: <see langword="false"/>.
    /// </summary>
    public bool UlongAsText { get; init; }
}
