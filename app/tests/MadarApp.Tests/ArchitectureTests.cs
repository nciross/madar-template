using MadarApp.Application.Common;
using MadarApp.Domain.Notes;
using MadarApp.Infrastructure.Persistence;
using NetArchTest.Rules;
using Xunit;

namespace MadarApp.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Domain_depends_on_no_other_layer() =>
        AssertNoDependency(typeof(Note), "MadarApp.Application", "MadarApp.Infrastructure", "MadarApp.Api", "Microsoft.EntityFrameworkCore");

    [Fact]
    public void Application_does_not_depend_on_outer_layers() =>
        AssertNoDependency(typeof(IAppDbContext), "MadarApp.Infrastructure", "MadarApp.Api", "Npgsql");

    [Fact]
    public void Infrastructure_does_not_depend_on_the_api() =>
        AssertNoDependency(typeof(AppDbContext), "MadarApp.Api");

    private static void AssertNoDependency(Type layer, params string[] forbidden)
    {
        var result = Types.InAssembly(layer.Assembly).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }
}
