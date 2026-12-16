namespace ZhEaIsNsAaBn.APPSettings;

/// <summary>Picks the value for the current environment from an <see cref="EnvironmentBaseSettings"/>.</summary>
public static class EnvironmentHelper
{
    /// <summary>The current environment. Set it once at startup; if it isn't set, <see cref="GetValue"/> returns the UAT value.</summary>
    public static EnvironmentSettings? Settings { get; set; }


    /// <summary>Gets the value for the current environment.</summary>
    /// <param name="envSettings">The per-environment values.</param>
    /// <returns><see cref="EnvironmentBaseSettings.Dev"/> in development, <see cref="EnvironmentBaseSettings.Production"/> in production; otherwise <see cref="EnvironmentBaseSettings.UAT"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="envSettings"/> is <see langword="null"/>.</exception>
    public static string GetValue( this EnvironmentBaseSettings envSettings )
    {
        ArgumentNullException.ThrowIfNull( envSettings );


        return Settings switch
               {
                   { IsDevelopment: true } => envSettings.Dev,
                   { IsProduction: true }  => envSettings.Production,
                   _                       => envSettings.UAT
               };
    }
}
