using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.EFCore.Tests;

/// <c>FilterAnyOrNone</c>: OR over the non-blank mapped values, no rows when every value is blank.
/// The combination is an internal predicate combiner (no LinqKit); these tests pin its semantics,
/// including parameter rebinding against nested lambdas.
[ TestFixture ]
public class FilterAnyOrNoneTests
{
    private static readonly string[] _a1G3 = [ "A1", "G3" ];
    private static readonly string[] _b2   = [ "B2" ];

    private static readonly FilterRow[] Rows =
    [
        new() { Name = "alpha", Code = "A1", Tags = [ "red" ] },
        new() { Name = "beta", Code = "B2", Tags = [ "blue" ] },
        new() { Name = "gamma", Code = "G3", Tags = [ "red", "green" ] }
    ];


    [ Test ]
    public void SingleCondition_MatchesThatColumnOnly()
    {
        var result = Query( new FilterRequest { Name = "beta" } );


        Assert.That( result.Select( r => r.Code ), Is.EqualTo( _b2 ) );
    }

    [ Test ]
    public void MultipleConditions_OrAcrossColumns()
    {
        var result = Query( new FilterRequest { Name = "alpha", Code = "G3" } );


        Assert.That( result.Select( r => r.Code ), Is.EqualTo( _a1G3 ) );
    }

    [ Test ]
    public void BlankValuesAreSkipped_AllBlankReturnsNoRows()
        => Assert.Multiple( () =>
        {
            Assert.That( Query( new FilterRequest { Name = " ", Code = "B2" } ).Select( r => r.Code ),
                         Is.EqualTo( _b2 ), "blank name skipped, code still applies" );
            Assert.That( Query( new FilterRequest() ), Is.Empty, "every value blank: no rows" );
        } );

    [ Test ]
    public void NestedLambdaInsideCondition_InnerParameterStaysBound()
    {
        // The selector body itself contains a lambda over Tags; rebinding must replace only the
        // outer row parameter, never the inner tag parameter.
        var request = new FilterRequest { Name = "alpha", Code = "yes" };

        var result = Rows.AsQueryable()
                         .FilterAnyOrNone( request,
                                           [
                                               ( r => r.Name, row => row.Name ),
                                               ( r => r.Code, row => row.Tags.Any( tag => tag == "red" ) ? "yes" : "no" )
                                           ] )
                         .ToList();


        Assert.That( result.Select( r => r.Code ), Is.EqualTo( _a1G3 ) );
    }


    private static List<FilterRow> Query( FilterRequest request )
        => [ .. Rows.AsQueryable()
                    .FilterAnyOrNone( request,
                                      [
                                          ( r => r.Name, row => row.Name ),
                                          ( r => r.Code, row => row.Code )
                                      ] ) ];

    private sealed class FilterRequest
    {
        public string Name { get; set; } = "";

        public string Code { get; set; } = "";
    }

    private sealed class FilterRow
    {
        public string Name { get; set; } = "";

        public string Code { get; set; } = "";

        public List<string> Tags { get; set; } = [];
    }
}
