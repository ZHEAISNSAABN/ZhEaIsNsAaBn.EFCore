namespace ZhEaIsNsAaBn.APPSettings;

/// <summary>One setting with a value per environment. Read the current one with <see cref="EnvironmentHelper.GetValue"/>.</summary>
public class EnvironmentBaseSettings
{
    /// <summary>Value used in production. Default: empty.</summary>
    public string Production { get; set; } = string.Empty;

    /// <summary>Value used in UAT, and whenever no environment is set. Default: empty.</summary>
    public string UAT { get; set; } = string.Empty;

    /// <summary>Value used in development. Default: empty.</summary>
    public string Dev { get; set; } = string.Empty;
}
