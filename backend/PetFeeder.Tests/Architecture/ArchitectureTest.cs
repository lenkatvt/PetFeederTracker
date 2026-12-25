using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnit;
using PetFeeder.Api.Domain;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace PetFeeder.Tests.Architecture;

public class ArchitectureTest
{
    private static readonly ArchUnitNET.Domain.Architecture Api = new ArchLoader()
        .LoadAssemblies(
            typeof(DomainRuleException).Assembly,
            typeof(Microsoft.EntityFrameworkCore.DbContext).Assembly,
            typeof(Microsoft.AspNetCore.Mvc.ControllerBase).Assembly)
        .Build();

    private static IObjectProvider<IType> Layer(string name) =>
        Types().That().ResideInNamespaceMatching($@"^PetFeeder\.Api\.{name}(\.|$)").As(name);

    [Fact]
    public void DomainKnowsNoOtherLayerOrFramework() =>
        Types().That().Are(Layer("Domain")).Should()
            .NotDependOnAny(Types().That().ResideInNamespaceMatching(
                @"^(PetFeeder\.Api\.(Controllers|Services|Infrastructure)|Microsoft\.(AspNetCore|EntityFrameworkCore))(\.|$)"))
            .Because("business rules must not depend on the web or the database; declare an interface in Domain instead")
            .Check(Api);

    [Fact]
    public void ServicesKnowNoWebOrDatabase() =>
        Types().That().Are(Layer("Services")).Should()
            .NotDependOnAny(Types().That().ResideInNamespaceMatching(
                @"^(PetFeeder\.Api\.(Controllers|Infrastructure)|Microsoft\.(AspNetCore|EntityFrameworkCore))(\.|$)"))
            .Because("a service uses the interfaces of Domain; Infrastructure implements them")
            .Check(Api);

    [Fact]
    public void ControllersDoNotUseInfrastructure() =>
        Types().That().Are(Layer("Controllers")).Should().NotDependOnAny(Layer("Infrastructure"))
            .Because("a controller calls a service")
            .Check(Api);
}
