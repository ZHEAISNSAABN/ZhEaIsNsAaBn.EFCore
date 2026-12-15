namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.EFCore;

// Compiled log messages (CA1848). Event id 3.
internal static partial class Log
{
    [ LoggerMessage( EventId = 3, Level = LogLevel.Critical, Message = "A database exception occurred. Error code: {ErrorCode}" ) ]
    public static partial void DatabaseError( ILogger logger, Exception exception, string errorCode );
}
