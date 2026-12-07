using System.Reflection;
using System.Runtime.CompilerServices;

using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

using Assembly = System.Reflection.Assembly;

namespace SatisfactoryLedger.ArchitectureTests;

public class EvalToolTests
{
    private static readonly Assembly Tool = Assembly.Load("SatisfactoryLedger.Assistant.Evals");
    private static readonly Assembly Assistant = Assembly.Load("SatisfactoryLedger.Assistant");
    private static readonly Assembly Mcp = Assembly.Load("SatisfactoryLedger.Mcp");

    private static readonly Assembly[] AppAssembliesTheToolCouldReach = [.. SolutionAssemblies.All, Assistant, Mcp];

    private const string NamespacesTheToolMayRead =
        @"^SatisfactoryLedger\.(World\.Snapshots|World\.Tracing|Assistant\.Explaining|Assistant\.LedgerTools|Catalog\.GameData\.DocsFile(\.\w+)*|Catalog\.GameData\.Translator)$";

    private static readonly Architecture Architecture = new ArchLoader().LoadAssemblies([Tool, .. AppAssembliesTheToolCouldReach]).Build();

    [Fact]
    public void The_eval_tool_reaches_only_the_internals_ADR_0035_names()
    {
        IObjectProvider<IType> others = Types().That().ResideInAssembly(AppAssembliesTheToolCouldReach[0], AppAssembliesTheToolCouldReach[1..])
            .And().AreNotPublic()
            .And().DoNotResideInNamespaceMatching(NamespacesTheToolMayRead)
            .As("the app's other internals");

        Types().That().ResideInAssembly(Tool).As("the eval tool")
            .Should().NotDependOnAny(others)
            .Because("the eval tool may read only what ADR-0035 names")
            .Check(Architecture);
    }

    [Fact]
    public void Only_the_World_the_Catalog_and_the_Assistant_name_the_eval_tool_as_a_friend()
    {
        List<string> friends =
        [
            .. AppAssembliesTheToolCouldReach
                .Where(assembly => assembly.GetCustomAttributes<InternalsVisibleToAttribute>().Any(friend => friend.AssemblyName == Tool.GetName().Name))
                .Select(assembly => assembly.GetName().Name!)
                .Order(StringComparer.Ordinal),
        ];

        Assert.Equal(["SatisfactoryLedger.Assistant", "SatisfactoryLedger.Catalog", "SatisfactoryLedger.World"], friends);
    }
}
