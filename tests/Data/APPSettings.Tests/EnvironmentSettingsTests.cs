#region Usings
using NUnit.Framework;
using ZhEaIsNsAaBn.APPSettings;
#endregion

namespace ZhEaIsNsAaBn.APPSettings.Tests;

[ TestFixture ]
[ NonParallelizable ]
public class ViewModelsTests
{
    private const string AspNetCoreVariable = "ASPNETCORE_ENVIRONMENT";
    private const string DotNetVariable     = "DOTNET_ENVIRONMENT";

    private static readonly EnvironmentBaseSettings _values = new() { Dev = "dev", UAT = "uat", Production = "prod" };

    private string? _savedAspNetCore;
    private string? _savedDotNet;


    [ SetUp ]
    public void ClearEnvironment()
    {
        _savedAspNetCore = Environment.GetEnvironmentVariable( AspNetCoreVariable );
        _savedDotNet     = Environment.GetEnvironmentVariable( DotNetVariable );
        Environment.SetEnvironmentVariable( AspNetCoreVariable, null );
        Environment.SetEnvironmentVariable( DotNetVariable,     null );
    }

    [ TearDown ]
    public void ResetSettings()
    {
        EnvironmentHelper.Settings = null;
        Environment.SetEnvironmentVariable( AspNetCoreVariable, _savedAspNetCore );
        Environment.SetEnvironmentVariable( DotNetVariable,     _savedDotNet );
    }

    [ Test ]
    public void EnvironmentSettings_WithNoEnvironmentVariable_IsNotDevelopment()
        => Assert.That( new EnvironmentSettings().IsDevelopment, Is.False );

    [ TestCase( DotNetVariable,     "Development" ) ]
    [ TestCase( AspNetCoreVariable, "Development" ) ]
    [ TestCase( DotNetVariable,     "development" ) ]
    public void EnvironmentSettings_WhenEnvironmentIsDevelopment_IsDevelopment( string variable, string value )
    {
        Environment.SetEnvironmentVariable( variable, value );


        var settings = new EnvironmentSettings();


        Assert.Multiple( () =>
        {
            Assert.That( settings.IsDevelopment, Is.True );
            Assert.That( settings.IsProduction,  Is.False );
        } );
    }

    [ TestCase( "Production" ) ]
    [ TestCase( "Staging" ) ]
    public void EnvironmentSettings_WhenEnvironmentIsNotDevelopment_IsNotDevelopment( string value )
    {
        Environment.SetEnvironmentVariable( DotNetVariable, value );


        Assert.That( new EnvironmentSettings().IsDevelopment, Is.False );
    }

    [ Test ]
    public void EnvironmentSettings_AspNetCoreVariableWinsOverDotNetVariable()
    {
        Environment.SetEnvironmentVariable( AspNetCoreVariable, "Production" );
        Environment.SetEnvironmentVariable( DotNetVariable,     "Development" );


        Assert.That( new EnvironmentSettings().IsDevelopment, Is.False );
    }

    [ Test ]
    public void GetValue_WithoutSettings_ReturnsUat()
        => Assert.That( _values.GetValue(), Is.EqualTo( "uat" ) );

    [ Test ]
    public void GetValue_InDevelopment_ReturnsDev()
    {
        EnvironmentHelper.Settings = new EnvironmentSettings { IsDevelopment = true, IsProduction = true };


        Assert.That( _values.GetValue(), Is.EqualTo( "dev" ) );
    }

    [ Test ]
    public void GetValue_InProduction_ReturnsProduction()
    {
        EnvironmentHelper.Settings = new EnvironmentSettings { IsDevelopment = false, IsProduction = true };


        Assert.That( _values.GetValue(), Is.EqualTo( "prod" ) );
    }

    [ Test ]
    public void GetValue_WithNull_Throws()
        => Assert.Throws<ArgumentNullException>( () => EnvironmentHelper.GetValue( null! ) );

}
