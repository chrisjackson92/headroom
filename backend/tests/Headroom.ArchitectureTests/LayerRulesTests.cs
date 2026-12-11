using System.Reflection;
using Headroom.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace Headroom.ArchitectureTests;

/// <summary>Clean Architecture dependency rules (BLU-003 §3, GOV-003 §20; SPR-001-BE T-009).</summary>
public sealed class LayerRulesTests
{
    private static readonly Assembly Domain = typeof(IUserOwned).Assembly;
    private static readonly Assembly Application = typeof(Headroom.Application.Abstractions.ICurrentUser).Assembly;
    private static readonly Assembly Api = Assembly.Load("Headroom.Api");

    /// <summary>Domain depends on nothing else in the solution and on no framework.</summary>
    [Fact]
    public void DomainReferencesNothing()
    {
        var result = Types.InAssembly(Domain).ShouldNot().HaveDependencyOnAny(
            "Headroom.Application",
            "Headroom.Infrastructure",
            "Headroom.Api",
            "Headroom.Jobs",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "Npgsql").GetResult();
        AssertPassed(result);
    }

    /// <summary>Application does not depend on Infrastructure, Api, Jobs, ASP.NET Core, or Npgsql.</summary>
    [Fact]
    public void ApplicationDoesNotReferenceOuterLayers()
    {
        var result = Types.InAssembly(Application).ShouldNot().HaveDependencyOnAny(
            "Headroom.Infrastructure",
            "Headroom.Api",
            "Headroom.Jobs",
            "Microsoft.AspNetCore",
            "Npgsql").GetResult();
        AssertPassed(result);
    }

    /// <summary>Controllers use Application services only: no EF Core or persistence types.</summary>
    [Fact]
    public void ControllersDoNotReferenceEfCore()
    {
        var result = Types.InAssembly(Api).That().Inherit(typeof(ControllerBase))
            .ShouldNot().HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Headroom.Infrastructure.Persistence",
                "Npgsql")
            .GetResult();
        AssertPassed(result);
    }

    private static void AssertPassed(NetArchTest.Rules.TestResult result) =>
        result.IsSuccessful.ShouldBeTrue(
            "Violations: " + string.Join(", ", result.FailingTypeNames ?? []));
}
