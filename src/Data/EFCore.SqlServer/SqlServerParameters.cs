using System.Text.RegularExpressions;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>Parameterised <c>EXEC</c> commands for SQL Server stored procedures. Only validated names ever go into the SQL text.</summary>
public static partial class SqlServerParameters
{
    private const string CmdTypeName = "CmdType";


    /// <summary>
    /// Builds one <see cref="SqlParameter"/> per dictionary key (name <c>@Key</c>, value as given, <see langword="null"/> sent as
    /// <see cref="DBNull.Value"/>), plus <c>@CmdType</c> when <paramref name="cmdType"/> is given.
    /// </summary>
    /// <param name="parameterNames">The argument list for the <c>EXEC</c> text, e.g. <c>@A = @A, @B = @B</c>.</param>
    /// <param name="cmdType">The <c>@CmdType</c> value; <see langword="null"/> to leave it out.</param>
    /// <param name="parameters">The parameters; keys are names with or without <c>@</c>.</param>
    /// <returns>The SQL parameters.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A name isn't a plain SQL identifier, or appears twice.</exception>
    public static IReadOnlyList<SqlParameter> GetSqlParameters( out string parameterNames, int? cmdType = null, params Dictionary<object, object>[] parameters )
    {
        ArgumentNullException.ThrowIfNull( parameters );

        var sqlParameters = new List<SqlParameter>();
        var names         = new HashSet<string>( StringComparer.OrdinalIgnoreCase );


        foreach ( var (key, value) in parameters.Where( p => p is not null ).SelectMany( p => p ) )
        {
            var name = ParameterName( key );

            if ( !names.Add( name ) ) { throw new ArgumentException( $"The parameter '@{name}' is given more than once.", nameof( parameters ) ); }


            sqlParameters.Add( new SqlParameter( $"@{name}", value ?? DBNull.Value ) );
        }


        if ( cmdType is { } type )
        {
            if ( !names.Add( CmdTypeName ) ) { throw new ArgumentException( "Pass @CmdType through cmdType, not as a parameter as well.", nameof( parameters ) ); }


            sqlParameters.Add( new SqlParameter( $"@{CmdTypeName}", type ) );
        }


        parameterNames = string.Join( ", ", sqlParameters.Select( p => $"{p.ParameterName} = {p.ParameterName}" ) );

        return sqlParameters;
    }


    /// <summary>
    /// Builds a parameterised <c>EXEC [schema].[proc] @A = @A, ...</c> command. Only the validated procedure name and the
    /// parameter names go into the text; every value travels as a <see cref="SqlParameter"/>.
    /// </summary>
    internal static (string Sql, SqlParameter[] Parameters) StoredProcedureCommand(
            string storedName, int? cmdType, Dictionary<object, object>[] parameters, SqlParameter? output = null
        )
    {
        var procedure     = ProcedureName( storedName );
        var sqlParameters = GetSqlParameters( out var arguments, cmdType, parameters ).ToList();


        if ( output is not null )
        {
            var name = $"@{ParameterName( output.ParameterName )}";

            if ( sqlParameters.Exists( p => string.Equals( p.ParameterName, name, StringComparison.OrdinalIgnoreCase ) ) )
            {
                throw new ArgumentException( $"The parameter '{name}' is reserved for the output value.", nameof( parameters ) );
            }


            output.ParameterName = name;
            sqlParameters.Add( output );
            arguments = string.Join( ", ", new[] { arguments, $"{name} = {name} OUTPUT" }.Where( a => a.Length > 0 ) );
        }


        var sql = arguments.Length == 0 ? $"EXEC {procedure}" : $"EXEC {procedure} {arguments}";


        return ( sql, sqlParameters.ToArray() );
    }


    private static string ProcedureName( string storedName )
    {
        var parts = ( storedName ?? "" ).Split( '.' );

        if ( parts.Length is < 1 or > 2 || !parts.All( p => Identifier().IsMatch( p ) ) )
        {
            throw new ArgumentException( $"'{storedName}' is not a valid stored-procedure name. Use 'proc', 'schema.proc' or '[schema].[proc]'.", nameof( storedName ) );
        }


        return string.Join( ".", parts.Select( p => $"[{p.Trim( '[', ']' )}]" ) );
    }

    private static string ParameterName( object key )
    {
        var name = ( key?.ToString() ?? "" ).Trim().TrimStart( '@' );


        return PlainName().IsMatch( name ) ? name : throw new ArgumentException( $"'{key}' is not a valid SQL parameter name.", nameof( key ) );
    }

    [ GeneratedRegex( @"^(?:\[[A-Za-z_][A-Za-z0-9_]*\]|[A-Za-z_][A-Za-z0-9_]*)$", RegexOptions.None, matchTimeoutMilliseconds: 1000 ) ]
    private static partial Regex Identifier();

    [ GeneratedRegex( "^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.None, matchTimeoutMilliseconds: 1000 ) ]
    private static partial Regex PlainName();
}
