#region Usings
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
#endregion

namespace ZhEaIsNsAaBn.ViewModels.Tests;

[ TestFixture ]
public class ViewModelsTests
{
    [ TestCase( 1, 3, true ) ]
    [ TestCase( 3, 3, false ) ]
    public void PagedResult_HasNextPage( int pageNumber, int totalPages, bool expected )
        => Assert.That( new PagedResult<string> { PageNumber = pageNumber, TotalPages = totalPages }.HasNextPage, Is.EqualTo( expected ) );

    [ Test ]
    public void PagedResult_ItemsDefaultToEmpty()
        => Assert.That( new PagedResult<string>().Items, Is.Empty );
}
