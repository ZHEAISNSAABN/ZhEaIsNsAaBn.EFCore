using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;

namespace ZhEaIsNsAaBn.EFCore.Tests.Integration;

/// A clock the tests move.
public sealed class TestClock : TimeProvider
{
    public DateTime Now { get; set; }

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => new( DateTime.SpecifyKind( Now, DateTimeKind.Utc ) );
}

/// A singleton user provider the tests switch (ambient, like one reading IHttpContextAccessor).
public sealed class TestUser : ICurrentUserProvider<int>
{
    public int?    Id   { get; private set; }
    public string? Name { get; private set; }

    public void Set( int? id, string? name )
    {
        Id   = id;
        Name = name;
    }
}

/// Auditing on SQL Server (Docker): <see cref="AuditDbContext"/> has WithAuditing + WithSoftDeleteFilter (factory pool),
/// <see cref="PlainDbContext"/> has the same model without either.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public sealed class AuditingTests : IAsyncDisposable
{
    private const string Database = "AuditingTests";

    private static readonly DateTime T0 = new( 2026, 1, 2, 3, 4, 5, DateTimeKind.Local );
    private static readonly DateTime T1 = new( 2026, 2, 3, 4, 5, 6, DateTimeKind.Local );

    private readonly TestClock        _clock = new();
    private readonly TestUser         _user  = new();
    private          ServiceProvider? _root;


    [ OneTimeSetUp ]
    public async Task CreateDatabaseAsync()
    {
        var connectionString = SqlServerContainerFixture.ConnectionString( Database );
        var services         = new ServiceCollection();

        services.AddSingleton<ICurrentUserProvider<int>>( _user );
        services.AddEFCore()
                .WithDbContext<AuditDbContext>( o => o.UseSqlServer( connectionString ) )
                .WithSqlServer()
                .WithAuditing<int>( o =>
                {
                    o.SystemUser( 1, "system" ).HardDelete<LogEntry>();
                    o.TimeProvider = _clock;
                } )
                .WithSoftDeleteFilter()
                .AsFactoryPool( 4 )
                .WithDbContext<PlainDbContext>( o => o.UseSqlServer( connectionString ) )
                .WithSqlServer()
                .AsFactoryPool( 4 )
                .Build();

        _root = services.BuildServiceProvider( new ServiceProviderOptions { ValidateScopes = true } );


        await using var plain = Plain();
        await plain.Database.EnsureDeletedAsync();
        await plain.Database.EnsureCreatedAsync();
    }

    [ SetUp ]
    public async Task ResetAsync()
    {
        _clock.Now = T0;
        _user.Set( 7, "alice" );

        await using var plain = Plain();
        await plain.Notes.ExecuteDeleteAsync();
        await plain.Tags.ExecuteDeleteAsync();
        await plain.Logs.ExecuteDeleteAsync();
        await plain.Memos.ExecuteDeleteAsync();
        await plain.Database.ExecuteSqlRawAsync( "DELETE FROM [ContactPhones]" );
        await plain.Contacts.ExecuteDeleteAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if ( _root is not null ) { await _root.DisposeAsync(); }
    }


    // ---- SaveChanges (interceptor) ----

    [ Test ]
    public async Task Add_StampsTheCreatedFields_WithTheCurrentUser()
    {
        var id = await AddNoteAsync( "a" );

        var row = await NoteAsync( id );

        Assert.Multiple( () =>
        {
            Assert.That( row.CreatedDate, Is.EqualTo( T0 ) );
            Assert.That( row.CreatedById, Is.EqualTo( 7 ) );
            Assert.That( row.CreatedByUser, Is.EqualTo( "alice" ) );
            Assert.That( row.UpdatedDate, Is.Null );
            Assert.That( row.UpdatedById, Is.Null );
            Assert.That( row.UpdatedByUser, Is.Null );
            Assert.That( row.IsDeleted, Is.False );
        } );
    }

    [ Test ]
    public async Task Add_WithoutCurrentUser_StampsTheSystemUser()
    {
        _user.Set( null, null );

        var row = await NoteAsync( await AddNoteAsync( "a" ) );

        Assert.Multiple( () =>
        {
            Assert.That( row.CreatedById, Is.EqualTo( 1 ) );
            Assert.That( row.CreatedByUser, Is.EqualTo( "system" ) );
        } );
    }

    [ Test ]
    public async Task Add_WithoutCurrentUser_KeepsACreatorTheAppSet()
    {
        _user.Set( null, null );

        int both, idOnly, nameOnly;

        await using ( var db = Audited() )
        {
            var a = new Note { Text = "job", CreatedById = 42, CreatedByUser = "importer" };
            var b = new Note { Text = "id", CreatedById = 43 };
            var c = new Note { Text = "name", CreatedByUser = "nightly" };
            db.Notes.AddRange( a, b, c );
            await db.SaveChangesAsync();
            (both, idOnly, nameOnly) = (a.Id, b.Id, c.Id);
        }

        var rowBoth     = await NoteAsync( both );
        var rowIdOnly   = await NoteAsync( idOnly );
        var rowNameOnly = await NoteAsync( nameOnly );

        Assert.Multiple( () =>
        {
            Assert.That( (rowBoth.CreatedById, rowBoth.CreatedByUser), Is.EqualTo( (42, "importer") ) );
            Assert.That( (rowIdOnly.CreatedById, rowIdOnly.CreatedByUser), Is.EqualTo( (43, "43") ), "an id without a name: the id's text" );
            Assert.That( (rowNameOnly.CreatedById, rowNameOnly.CreatedByUser), Is.EqualTo( (1, "nightly") ), "a name without an id: the system user's id" );
            Assert.That( rowBoth.CreatedDate, Is.EqualTo( T0 ), "the date is always the clock" );
        } );
    }

    [ Test ]
    public async Task Add_WithCurrentUser_OverwritesACreatorTheAppSet()
    {
        int id;

        await using ( var db = Audited() )
        {
            var note = new Note { Text = "x", CreatedById = 42, CreatedByUser = "importer" };
            db.Notes.Add( note );
            await db.SaveChangesAsync();
            id = note.Id;
        }

        var row = await NoteAsync( id );

        Assert.That( (row.CreatedById, row.CreatedByUser), Is.EqualTo( (7, "alice") ) );
    }

    [ Test ]
    public async Task Update_WithoutCurrentUser_StampsTheSystemUser()
    {
        var id = await AddNoteAsync( "a" );
        _user.Set( null, null );

        await using ( var db = Audited() )
        {
            var note = await db.Notes.SingleAsync( n => n.Id == id );
            note.Text          = "b";
            note.UpdatedById   = 42;
            note.UpdatedByUser = "importer";
            await db.SaveChangesAsync();
        }

        var row = await NoteAsync( id );

        Assert.That( (row.UpdatedById, row.UpdatedByUser), Is.EqualTo( ((int?) 1, "system") ), "updated fields always come from the system user" );
    }

    [ Test ]
    public async Task Delete_SoftDelete_SavesEditsMadeBeforeRemove_ButNotTheCreatedFields()
    {
        var id = await AddNoteAsync( "before" );
        Later();

        await using ( var db = Audited() )
        {
            var note = await db.Notes.SingleAsync( n => n.Id == id );
            note.Text          = "edited, then removed";
            note.CreatedByUser = "mallory";
            db.Notes.Remove( note );
            await db.SaveChangesAsync();
        }

        var row = await NoteAsync( id );

        Assert.Multiple( () =>
        {
            Assert.That( (row.IsDeleted, row.DeletedByUser), Is.EqualTo( (true, "bob") ) );
            Assert.That( row.Text, Is.EqualTo( "edited, then removed" ), "the pending edit is saved" );
            Assert.That( row.CreatedByUser, Is.EqualTo( "alice" ), "created fields stay protected" );
            Assert.That( row.UpdatedDate, Is.Null, "a soft delete still stamps the deleted fields only" );
        } );
    }

    [ Test ]
    public async Task Update_StampsTheUpdatedFields_AndNeverRewritesTheCreatedOnes()
    {
        var id = await AddNoteAsync( "a" );
        Later();

        await using ( var db = Audited() )
        {
            var note = await db.Notes.SingleAsync( n => n.Id == id );
            note.Text          = "b";
            note.CreatedById   = 99;
            note.CreatedByUser = "mallory";
            note.CreatedDate   = T1;
            await db.SaveChangesAsync();
        }

        var row = await NoteAsync( id );

        Assert.Multiple( () =>
        {
            Assert.That( row.Text, Is.EqualTo( "b" ) );
            Assert.That( (row.CreatedDate, row.CreatedById, row.CreatedByUser), Is.EqualTo( (T0, 7, "alice") ) );
            Assert.That( (row.UpdatedDate, row.UpdatedById, row.UpdatedByUser), Is.EqualTo( ((DateTime?) T1, (int?) 8, "bob") ) );
        } );
    }

    /// The source interceptor set IsDeleted on update, which brought soft-deleted rows back. An update never touches it now.
    [ Test ]
    public async Task Update_NeverChangesIsDeleted()
    {
        var id = await AddNoteAsync( "a" );
        await DeleteNoteAsync( id );

        await using ( var db = Audited() )
        {
            var note = await db.Notes.IgnoreQueryFilters().SingleAsync( n => n.Id == id );
            note.Text        = "edited";
            note.IsDeleted   = false;
            note.DeletedDate = null;
            await db.SaveChangesAsync();
        }

        var row = await NoteAsync( id );

        Assert.Multiple( () =>
        {
            Assert.That( row.Text, Is.EqualTo( "edited" ) );
            Assert.That( row.IsDeleted, Is.True, "still deleted" );
            Assert.That( row.DeletedDate, Is.EqualTo( T0 ) );
            Assert.That( row.DeletedByUser, Is.EqualTo( "alice" ) );
        } );
    }

    [ Test ]
    public async Task Update_Disconnected_KeepsTheCreatedAndDeletedFields()
    {
        var id = await AddNoteAsync( "a" );
        await DeleteNoteAsync( id );

        await using ( var db = Audited() )
        {
            db.Update( new Note { Id = id, Text = "replaced" } );   // CreatedDate default, IsDeleted false, CreatedByUser ""
            await db.SaveChangesAsync();
        }

        var row = await NoteAsync( id );

        Assert.Multiple( () =>
        {
            Assert.That( row.Text, Is.EqualTo( "replaced" ) );
            Assert.That( (row.CreatedDate, row.CreatedById, row.CreatedByUser), Is.EqualTo( (T0, 7, "alice") ) );
            Assert.That( row.IsDeleted, Is.True );
        } );
    }

    [ Test ]
    public async Task Delete_SoftDeletes_AndTheFilterHidesTheRow()
    {
        var id = await AddNoteAsync( "a" );
        Later();

        await DeleteNoteAsync( id );

        var row = await NoteAsync( id );
        await using var db = Audited();

        await Assert.MultipleAsync( async () =>
        {
            Assert.That( row.IsDeleted, Is.True );
            Assert.That( (row.DeletedDate, row.DeletedById, row.DeletedByUser), Is.EqualTo( ((DateTime?) T1, (int?) 8, "bob") ) );
            Assert.That( row.UpdatedDate, Is.Null, "a soft delete stamps the deleted fields only" );
            Assert.That( await db.Notes.CountAsync(), Is.Zero, "hidden by the filter" );
            Assert.That( await db.Notes.IgnoreQueryFilters().CountAsync(), Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public async Task Delete_SoftDeletingAnOwner_KeepsItsOwnedEntities()
    {
        int id;

        await using ( var db = Audited() )
        {
            var contact = new Contact
                              {
                                  Name    = "c",
                                  Address = new ContactAddress { City = "Riyadh", Street = "King Fahd" },
                                  Phones  = [ new ContactPhone { Number = "0500000001", Kind = "mobile" }, new ContactPhone { Number = "0110000002", Kind = "work" } ]
                              };

            db.Contacts.Add( contact );
            await db.SaveChangesAsync();
            id = contact.Id;
        }

        Later();

        EntityState[] ownedStates;

        await using ( var db = Audited() )
        {
            var contact = await db.Contacts.SingleAsync( c => c.Id == id );

            db.Contacts.Remove( contact );
            await db.SaveChangesAsync();

            ownedStates = [ db.Entry( contact.Address ).State, .. contact.Phones.Select( p => db.Entry( p ).State ) ];
        }

        await using var plain = Plain();
        var             row   = await plain.Contacts.AsNoTracking().SingleAsync( c => c.Id == id );

        Assert.Multiple( () =>
        {
            Assert.That( (row.IsDeleted, row.DeletedDate, row.DeletedByUser), Is.EqualTo( (true, (DateTime?) T1, "bob") ) );
            Assert.That( ownedStates, Has.Length.EqualTo( 3 ).And.All.EqualTo( EntityState.Unchanged ), "owned entries go back to Unchanged" );
            Assert.That( (row.Address.City, row.Address.Street), Is.EqualTo( ("Riyadh", "King Fahd") ) );
            Assert.That( row.Phones.OrderBy( p => p.Number, StringComparer.Ordinal ).Select( p => (p.Number, p.Kind) ),
                         Is.EqualTo( new List<(string, string)> { ("0110000002", "work"), ("0500000001", "mobile") } ) );
        } );
    }

    [ Test ]
    public async Task Delete_HardDeleteType_RemovesTheRow()
    {
        await using ( var db = Audited() )
        {
            var log = new LogEntry { Message = "m" };
            db.Logs.Add( log );
            await db.SaveChangesAsync();

            db.Logs.Remove( log );
            await db.SaveChangesAsync();
        }

        await using var plain = Plain();

        Assert.That( await plain.Logs.CountAsync(), Is.Zero );
    }

    [ Test ]
    public async Task Delete_WithoutASoftDeleteFlag_RemovesTheRow()
    {
        await using ( var db = Audited() )
        {
            var memo = new Memo { Body = "m" };
            db.Memos.Add( memo );
            await db.SaveChangesAsync();

            db.Memos.Remove( memo );
            await db.SaveChangesAsync();
        }

        await using var plain = Plain();

        Assert.That( await plain.Memos.CountAsync(), Is.Zero );
    }

    [ Test ]
    public async Task Attributes_StampLikeTheInterfaces()
    {
        int id;

        await using ( var db = Audited() )
        {
            var tag = new Tag { Label = "t" };
            db.Tags.Add( tag );
            await db.SaveChangesAsync();
            id = tag.Id;

            Later();
            tag.Label = "u";
            await db.SaveChangesAsync();

            _clock.Now = T1.AddDays( 1 );
            db.Tags.Remove( tag );
            await db.SaveChangesAsync();
        }

        await using var plain = Plain();
        var             row   = await plain.Tags.SingleAsync( t => t.Id == id );
        await using var audited = Audited();

        await Assert.MultipleAsync( async () =>
        {
            Assert.That( (row.Made, row.MadeBy, row.MadeByName), Is.EqualTo( (T0, 7, "alice") ) );
            Assert.That( (row.Changed, row.ChangedBy, row.ChangedByName), Is.EqualTo( ((DateTime?) T1, (int?) 8, "bob") ) );
            Assert.That( (row.Hidden, row.HiddenAt, row.HiddenBy, row.HiddenByName), Is.EqualTo( (true, (DateTime?) T1.AddDays( 1 ), (int?) 8, "bob") ) );
            Assert.That( await audited.Tags.CountAsync(), Is.Zero, "the filter uses [SoftDeleteFlag]" );
        } );
    }

    [ Test ]
    public async Task ContextWithoutAuditing_StampsNothing_AndDeletesForReal()
    {
        int id;

        await using ( var plain = Plain() )
        {
            var note = new Note { Text = "p" };
            plain.Notes.Add( note );
            await plain.SaveChangesAsync();
            id = note.Id;

            note.Text = "q";
            await plain.SaveChangesAsync();
        }

        var row = await NoteAsync( id );

        await using ( var plain = Plain() )
        {
            plain.Notes.Remove( await plain.Notes.SingleAsync( n => n.Id == id ) );
            await plain.SaveChangesAsync();
        }

        await using var check = Plain();

        await Assert.MultipleAsync( async () =>
        {
            Assert.That( row.CreatedById, Is.Zero );
            Assert.That( row.CreatedByUser, Is.Empty );
            Assert.That( row.CreatedDate, Is.Not.EqualTo( T0 ), "the database default, not the test clock" );
            Assert.That( row.UpdatedDate, Is.Null, "BaseDbContext no longer stamps UpdatedDate" );
            Assert.That( await check.Notes.CountAsync(), Is.Zero, "a real delete" );
        } );
    }

    [ Test ]
    public async Task ScopedContext_IsAuditedToo()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserProvider<int>>( _user );
        services.AddEFCore()
                .WithDbContext<AuditDbContext>( o => o.UseSqlServer( SqlServerContainerFixture.ConnectionString( Database ) ) )
                .WithSqlServer()
                .WithAuditing<int>( o => o.SystemUser( 1, "system" ) )
                .AsScoped()
                .Build();

        await using var root  = services.BuildServiceProvider( new ServiceProviderOptions { ValidateScopes = true } );
        await using var scope = root.CreateAsyncScope();
        var             db    = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
        var             note  = new Note { Text = "scoped" };

        db.Notes.Add( note );
        await db.SaveChangesAsync();

        Assert.That( (await NoteAsync( note.Id )).CreatedByUser, Is.EqualTo( "alice" ) );
    }


    // ---- Bulk operations ----

    [ Test ]
    public async Task AuditedExecuteUpdate_SetsTheColumns_AndStampsTheUpdatedFields()
    {
        var a = await AddNoteAsync( "bulk-a" );
        var b = await AddNoteAsync( "bulk-b" );
        _ = await AddNoteAsync( "other" );
        Later();

        await using var db = Audited();

        var isAsync = await db.Notes.Where( n => n.Text.StartsWith( "bulk" ) ).AuditedExecuteUpdateAsync( db, s => s.SetProperty( n => n.Text, "done" ) );
        var sync  = db.Notes.Where( n => n.Id == a ).AuditedExecuteUpdate( db, s => s.SetProperty( n => n.Text, n => n.Text + "!" ) );

        var rowA = await NoteAsync( a );
        var rowB = await NoteAsync( b );

        Assert.Multiple( () =>
        {
            Assert.That( (isAsync.IsSuccess, isAsync.Result), Is.EqualTo( (true, 2) ) );
            Assert.That( (sync.IsSuccess, sync.Result), Is.EqualTo( (true, 1) ) );
            Assert.That( (rowA.Text, rowB.Text), Is.EqualTo( ("done!", "done") ) );
            Assert.That( (rowB.UpdatedDate, rowB.UpdatedById, rowB.UpdatedByUser), Is.EqualTo( ((DateTime?) T1, (int?) 8, "bob") ) );
            Assert.That( (rowB.CreatedDate, rowB.CreatedByUser), Is.EqualTo( (T0, "alice") ) );
        } );
    }

    [ Test ]
    public async Task AuditedExecuteUpdate_Attributes_StampTheirColumns()
    {
        await using ( var db = Audited() )
        {
            db.Tags.Add( new Tag { Label = "t" } );
            await db.SaveChangesAsync();
        }

        Later();

        await using var audited = Audited();
        var             result  = await audited.Tags.AuditedExecuteUpdateAsync( audited, s => s.SetProperty( t => t.Label, "u" ) );
        var             row     = await audited.Tags.AsNoTracking().SingleAsync();

        Assert.Multiple( () =>
        {
            Assert.That( result.Result, Is.EqualTo( 1 ) );
            Assert.That( (row.Label, row.Changed, row.ChangedBy, row.ChangedByName), Is.EqualTo( ("u", (DateTime?) T1, (int?) 8, "bob") ) );
        } );
    }

    [ Test ]
    public async Task AuditedExecuteDelete_SoftDeletes_AndLeavesRowsAlreadyDeleted()
    {
        var first  = await AddNoteAsync( "x" );
        var second = await AddNoteAsync( "y" );
        await DeleteNoteAsync( first );   // T0, alice
        Later();

        await using var db     = Audited();
        var             result = await db.Notes.IgnoreQueryFilters().AuditedExecuteDeleteAsync( db );

        var rowFirst  = await NoteAsync( first );
        var rowSecond = await NoteAsync( second );

        Assert.Multiple( () =>
        {
            Assert.That( result.Result, Is.EqualTo( 1 ), "only the row not yet deleted" );
            Assert.That( (rowFirst.DeletedDate, rowFirst.DeletedByUser), Is.EqualTo( ((DateTime?) T0, "alice") ) );
            Assert.That( (rowSecond.IsDeleted, rowSecond.DeletedDate, rowSecond.DeletedById, rowSecond.DeletedByUser),
                         Is.EqualTo( (true, (DateTime?) T1, (int?) 8, "bob") ) );
        } );
    }

    [ Test ]
    public async Task AuditedExecuteDelete_HardDeleteTypeAndTypeWithoutFlag_DeleteRows()
    {
        await using ( var db = Audited() )
        {
            db.Logs.Add( new LogEntry { Message = "m" } );
            db.Memos.Add( new Memo { Body = "m" } );
            await db.SaveChangesAsync();
        }

        await using var audited = Audited();
        var             logs    = await audited.Logs.AuditedExecuteDeleteAsync( audited );
        var             memos   = audited.Memos.AuditedExecuteDelete( audited );

        await using var plain = Plain();

        await Assert.MultipleAsync( async () =>
        {
            Assert.That( (logs.Result, memos.Result), Is.EqualTo( (1, 1) ) );
            Assert.That( await plain.Logs.CountAsync() + await plain.Memos.CountAsync(), Is.Zero );
        } );
    }

    [ Test ]
    public async Task Restore_ClearsTheDeletedFields_AndStampsTheUpdatedOnes()
    {
        var id = await AddNoteAsync( "r" );
        await DeleteNoteAsync( id );
        Later();

        await using var db     = Audited();
        var             result = await db.Notes.IgnoreQueryFilters().Where( n => n.Id == id ).RestoreAsync( db );

        var row = await NoteAsync( id );

        await Assert.MultipleAsync( async () =>
        {
            Assert.That( result.Result, Is.EqualTo( 1 ) );
            Assert.That( (row.IsDeleted, row.DeletedDate, row.DeletedById, row.DeletedByUser), Is.EqualTo( (false, (DateTime?) null, (int?) null, (string?) null) ) );
            Assert.That( (row.UpdatedDate, row.UpdatedById, row.UpdatedByUser), Is.EqualTo( ((DateTime?) T1, (int?) 8, "bob") ) );
            Assert.That( await db.Notes.CountAsync(), Is.EqualTo( 1 ), "visible again" );
        } );
    }

    [ Test ]
    public async Task Restore_Attributes_Sync()
    {
        await using ( var db = Audited() )
        {
            var tag = new Tag { Label = "t" };
            db.Tags.Add( tag );
            await db.SaveChangesAsync();
            db.Tags.Remove( tag );
            await db.SaveChangesAsync();
        }

        await using var audited = Audited();
        var             result  = audited.Tags.IgnoreQueryFilters().Restore( audited );
        var             row     = await audited.Tags.AsNoTracking().SingleAsync();

        Assert.Multiple( () =>
        {
            Assert.That( result.Result, Is.EqualTo( 1 ) );
            Assert.That( (row.Hidden, row.HiddenAt, row.HiddenBy, row.HiddenByName), Is.EqualTo( (false, (DateTime?) null, (int?) null, (string?) null) ) );
        } );
    }

    [ Test ]
    public async Task Bulk_Misuse_Throws()
    {
        await using var plain   = Plain();
        await using var audited = Audited();

        Assert.Multiple( () =>
        {
            Assert.That( () => plain.Notes.AuditedExecuteUpdate( plain, s => s.SetProperty( n => n.Text, "x" ) ),
                         Throws.InvalidOperationException.With.Message.Contains( "Auditing is not enabled" ) );
            Assert.That( () => plain.Notes.AuditedExecuteDeleteAsync( plain ), Throws.InvalidOperationException );
            Assert.That( () => audited.Memos.Restore( audited ), Throws.InvalidOperationException.With.Message.Contains( "no soft-delete flag" ) );
        } );
    }


    // ---- helpers ----

    private AuditDbContext Audited() => _root!.GetRequiredService<IDbContextFactory<AuditDbContext>>().CreateDbContext();

    private PlainDbContext Plain() => _root!.GetRequiredService<IDbContextFactory<PlainDbContext>>().CreateDbContext();

    /// Moves the clock to T1 and switches the user to 8 / bob.
    private void Later()
    {
        _clock.Now = T1;
        _user.Set( 8, "bob" );
    }

    private async Task<int> AddNoteAsync( string text )
    {
        await using var db   = Audited();
        var             note = new Note { Text = text };

        db.Notes.Add( note );
        await db.SaveChangesAsync();

        return note.Id;
    }

    private async Task DeleteNoteAsync( int id )
    {
        await using var db = Audited();

        db.Notes.Remove( await db.Notes.SingleAsync( n => n.Id == id ) );
        await db.SaveChangesAsync();
    }

    /// The row as stored (no filter).
    private async Task<Note> NoteAsync( int id )
    {
        await using var plain = Plain();

        return await plain.Notes.AsNoTracking().SingleAsync( n => n.Id == id );
    }
}
