namespace SatisfactoryLedger.ArchitectureTests;

public class RuleCoverageTests
{
    private const string BusinessRules = """
        # Business rules

        | ID | Rule |
        |----|------|
        | **BR-Z1** | A **machine** asks for each input at its recipe rate. |
        | **BR-Z2** | A **provider** offers its extraction rate. |
        """;

    [Fact]
    public void A_live_rule_that_a_test_carries_as_its_rule_trait_is_covered()
    {
        TestSource test = new("tests/MachineTests.cs", """
            public class MachineTests
            {
                [Fact]
                [Trait("Rule", "BR-Z1")]
                public void A_machine_asks_for_its_recipe_rate() { }

                [Fact]
                [Trait("Rule", "BR-Z2")]
                public void A_provider_offers_its_extraction_rate() { }
            }
            """);

        Assert.Empty(RuleCoverage.Uncovered(BusinessRules, [test]));
    }

    [Fact]
    public void A_live_rule_that_no_test_carries_is_uncovered()
    {
        TestSource test = new("tests/MachineTests.cs", """
            public class MachineTests
            {
                [Fact]
                [Trait("Rule", "BR-Z1")]
                public void A_machine_asks_for_its_recipe_rate() { }

                [Fact]
                public void A_provider_offers_its_extraction_rate() { }
            }
            """);

        Assert.Equal(["BR-Z2"], RuleCoverage.Uncovered(BusinessRules, [test]));
    }

    [Fact]
    public void A_superseded_rule_needs_no_test()
    {
        const string withSuperseded = """
            | ID | Rule |
            |----|------|
            | **BR-Z6** | A factory's output can feed **another factory**. |
            | **BR-Z7** | *Superseded 2026-11-09:* with several outputs per factory (BR-Z4), there's no single output item any more. |
            | **BR-Z12** | *Superseded 2026-11-12: the old define request was removed.* ~~A **candidate output belt** is a belt.~~ |
            """;
        TestSource test = new("tests/FactoryTests.cs", """
            [Fact]
            [Trait("Rule", "BR-Z6")]
            public void A_factory_feeds_another_factory() { }
            """);

        Assert.Empty(RuleCoverage.Uncovered(withSuperseded, [test]));
    }

    [Fact]
    public void A_rule_named_in_a_describe_title_of_a_web_spec_is_covered()
    {
        TestSource spec = new("web/src/app/world/machines.spec.ts", """
            describe('machine rates (BR-Z1, BR-Z2)', () => {
              it('asks for its recipe rate', () => {});
            });
            """);

        Assert.Empty(RuleCoverage.Uncovered(BusinessRules, [spec]));
    }

    [Fact]
    public void A_rule_named_in_a_describe_title_of_an_end_to_end_journey_is_covered()
    {
        TestSource journey = new("web/e2e/machines.spec.ts", """
            test.describe(`BR-Z1: the machine's rate`, () => {});
            test.describe("BR-Z2: the provider's rate", () => {});
            """);

        Assert.Empty(RuleCoverage.Uncovered(BusinessRules, [journey]));
    }

    [Fact]
    public void A_rule_named_only_in_a_web_test_s_own_title_is_uncovered()
    {
        TestSource spec = new("web/src/app/world/machines.spec.ts", """
            describe('machine rates (BR-Z1)', () => {
              it('offers the extraction rate (BR-Z2)', () => {});
            });
            """);

        Assert.Equal(["BR-Z2"], RuleCoverage.Uncovered(BusinessRules, [spec]));
    }
}
