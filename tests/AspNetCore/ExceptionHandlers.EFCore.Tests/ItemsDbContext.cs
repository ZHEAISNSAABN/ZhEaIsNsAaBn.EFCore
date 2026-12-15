using Microsoft.EntityFrameworkCore;

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.EFCore.Tests;

public sealed class Item
{
    public int    Id   { get; set; }
    public string Code { get; set; } = string.Empty;
}

/// A plain context with one unique column.
public sealed class ItemsDbContext : DbContext
{
    public ItemsDbContext( DbContextOptions<ItemsDbContext> options ) : base( options ) { }


    public DbSet<Item> Items => Set<Item>();


    protected override void OnModelCreating( ModelBuilder modelBuilder )
    {
        ArgumentNullException.ThrowIfNull( modelBuilder );

        modelBuilder.Entity<Item>( item =>
        {
            item.Property( i => i.Code ).HasMaxLength( 20 );
            item.HasIndex( i => i.Code ).IsUnique();
        } );
    }
}
