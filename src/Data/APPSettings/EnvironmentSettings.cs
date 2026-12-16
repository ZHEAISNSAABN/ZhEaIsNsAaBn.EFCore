namespace ZhEaIsNsAaBn.APPSettings;

/// <summary>Which environment the app runs in. Bind it from the <c>EnvironmentSettings</c> configuration section.</summary>
public class EnvironmentSettings
{
    private const string DevelopmentName = "Development";


    /// <summary>
    /// Creates the settings. <see cref="IsDevelopment"/> starts as <see langword="true"/> when the hosting environment is
    /// <c>Development</c>: <c>ASPNETCORE_ENVIRONMENT</c>, or <c>DOTNET_ENVIRONMENT</c> if that isn't set (case-insensitive,
    /// same precedence as ASP.NET Core). Values bound from configuration override it.
    /// </summary>
    public EnvironmentSettings()
    {
        var environmentName = Environment.GetEnvironmentVariable( "ASPNETCORE_ENVIRONMENT" )
                           ?? Environment.GetEnvironmentVariable( "DOTNET_ENVIRONMENT" );


        if ( string.Equals( environmentName, DevelopmentName, StringComparison.OrdinalIgnoreCase ) )
        {
            IsDevelopment = true;
            IsProduction  = false;
        }
    }


    /// <summary>The configuration section name: <c>EnvironmentSettings</c>.</summary>
    public static string SettingName => "EnvironmentSettings";

    /// <summary>Whether the app runs in production.</summary>
    public bool IsProduction { get; set; }

    /// <summary>Whether the app runs in development. Checked before <see cref="IsProduction"/>.</summary>
    public bool IsDevelopment { get; set; }
}
