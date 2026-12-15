// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// Turns SQL Server exceptions into an <see cref="Error"/> by error number. Additional data holds SQL details for logs only
/// (<see cref="Error.AdditionalData"/> is never serialized). No connection string, password or token is ever included.
/// </summary>
public static class SqlServerDbExceptionExtensions
{
    /// <summary>
    /// Classifies a failed save by the inner <see cref="SqlException"/> number. Additional data: <c>Number</c>, <c>LineNumber</c>,
    /// <c>Message</c> (server message), <c>Procedure</c>; plus <c>Database</c> and <c>User</c> when <see cref="Exception.Data"/> holds a
    /// <c>ConnectionString</c>. The connection string, password and tokens are never copied.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns>
    /// One of <c>UniqueConstraintViolation</c>, <c>ConstraintViolation</c>, <c>RequiredFieldMissing</c>, <c>DataTooLong</c>,
    /// <c>NumericOverflow</c>, <c>InvalidDataType</c>, <c>Deadlock</c>, <c>Timeout</c>, <c>UnexpectedError</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    public static Error Classify( this DbUpdateException exception )
    {
        ArgumentNullException.ThrowIfNull( exception );

        if ( exception.InnerException is not SqlException sqlException ) { return DbUpdateExceptions.UnexpectedError( exception ); }


        var additionalData = new Dictionary<string, object>( StringComparer.Ordinal )
                                 {
                                     [ "Number" ]     = sqlException.Number,
                                     [ "Message" ]    = sqlException.Message,
                                     [ "Procedure" ]  = sqlException.Procedure,
                                     [ "LineNumber" ] = sqlException.LineNumber
                                 };

        AddDatabaseAndUser( additionalData, exception.Data[ "ConnectionString" ] as string );


        return sqlException.Number switch
                   {
                       2627 or 2601      => DbUpdateExceptions.UniqueConstraintViolation( exception, additionalData ),
                       547               => DbUpdateExceptions.ConstraintViolation( exception, additionalData ),
                       515               => DbUpdateExceptions.RequiredFieldMissing( exception, additionalData ),
                       8152              => DbUpdateExceptions.DataTooLong( exception, additionalData ),
                       8115              => DbUpdateExceptions.NumericOverflow( exception, additionalData ),
                       245 or 241 or 242 => DbUpdateExceptions.InvalidDataType( exception, additionalData ),
                       1205              => DbUpdateExceptions.Deadlock( exception, additionalData ),
                       -2                => DbUpdateExceptions.Timeout( exception, additionalData ),
                       _                 => DbUpdateExceptions.UnexpectedError( exception, additionalData )
                   };
    }

    /// <summary>Classifies a <see cref="SqlException"/> by its number. Additional data: <c>Number</c>, <c>LineNumber</c>, <c>Procedure</c>.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>An error from <see cref="SqlExceptions"/>; <c>Unknown</c> when the number isn't mapped.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    public static Error Classify( this SqlException exception )
    {
        ArgumentNullException.ThrowIfNull( exception );

        var additionalData = new Dictionary<string, object>( StringComparer.Ordinal )
                                 {
                                     [ "Number" ]     = exception.Number,
                                     [ "LineNumber" ] = exception.LineNumber,
                                     [ "Procedure" ]  = exception.Procedure
                                 };


        return exception.Number switch
                   {
                       -1 or 2 or 1225 or 4060      => SqlExceptions.DatabaseNotAccessible( exception, additionalData ),
                       -2 or 8645 or 30053 or 1222  => SqlExceptions.RequestTimeout( exception, additionalData ),
                       18456                        => SqlExceptions.DataBaseAuthenticationFailed( exception, additionalData ),
                       241                          => SqlExceptions.InvalidData( exception, additionalData ),
                       512 or 511                   => SqlExceptions.TooManyRows( exception, additionalData ),
                       515                          => SqlExceptions.Null( exception, additionalData ),
                       1205                         => SqlExceptions.DeadlockVictim( exception, additionalData ),
                       2627 or 2601                 => SqlExceptions.UniqueConstraint( exception, additionalData ),
                       547                          => SqlExceptions.ForeignKey( exception, additionalData ),
                       8152                         => SqlExceptions.StringTooLong( exception, additionalData ),
                       8115                         => SqlExceptions.InvalidType( exception, additionalData ),
                       50000                        => SqlExceptions.CustomException( exception, additionalData ),
                       701 or 8651                  => SqlExceptions.OutOfMemory( exception, additionalData ),
                       1204                         => SqlExceptions.OutOfLocks( exception, additionalData ),
                       _                            => SqlExceptions.Unknown( exception, additionalData )
                   };
    }


    /// <summary>
    /// Adds <c>Database</c> (initial catalog) and <c>User</c> (user ID, else the authentication mode) from a connection string.
    /// The string itself, the password and any token are never stored; an unreadable string adds nothing.
    /// </summary>
    private static void AddDatabaseAndUser( Dictionary<string, object> additionalData, string? connectionString )
    {
        if ( string.IsNullOrWhiteSpace( connectionString ) ) { return; }


        SqlConnectionStringBuilder builder;

        try { builder = new SqlConnectionStringBuilder( connectionString ); }
        catch ( ArgumentException ) { return; }                       // malformed: nothing safe to extract
        catch ( FormatException ) { return; }


        if ( !string.IsNullOrWhiteSpace( builder.InitialCatalog ) ) { additionalData[ "Database" ] = builder.InitialCatalog; }


        if ( UserOf( builder ) is { } user ) { additionalData[ "User" ] = user; }
    }

    // Who connects: the user ID, else the authentication mode, else Integrated Security; null for none.
    private static string? UserOf( SqlConnectionStringBuilder builder )
    {
        if ( !string.IsNullOrWhiteSpace( builder.UserID ) ) { return builder.UserID; }

        if ( builder.Authentication != SqlAuthenticationMethod.NotSpecified ) { return builder.Authentication.ToString(); }

        return builder.IntegratedSecurity ? "Integrated Security" : null;
    }
}
