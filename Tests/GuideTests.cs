namespace Markwardt.CultManager;

internal sealed class GuideTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IGuide guide = null!;
    private IAttention attention = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        guide = rig.Get<IGuide>();
        attention = rig.Get<IAttention>();
    }

    [Test]
    public void NoWayOfEarningLeadsToWhatIsNotYetInView()
    {
        IUnlocks unlocks = rig.Get<IUnlocks>();
        Dictionary<PageKind, Feature> pages = new()
        {
            [PageKind.Prospects] = Feature.Prospects,
            [PageKind.Flock] = Feature.Followers,
            [PageKind.Sanctum] = Feature.Home,
            [PageKind.Missions] = Feature.Missions,
            [PageKind.Duties] = Feature.Duties,
            [PageKind.Town] = Feature.Town,
            [PageKind.Spells] = Feature.DarkArts,
        };
        foreach (ReputationStep step in rig.Get<IReputationCatalog>().All)
        {
            rig.Cult.ReputationLevel = step.Level;
            foreach (Lead lead in step.Sources.Select(source => source.Lead).OfType<Lead>())
            {
                if (lead.Page != PageKind.None)
                {
                    unlocks.Has(pages[lead.Page]).ShouldBeTrue($"{step.Level}: {lead.Page}");
                }

                if (lead.Plan is MissionKind mission)
                {
                    rig.Get<IMissionCatalog>().Get(mission).ReputationLevel.ShouldBeLessThanOrEqualTo(step.Level, $"{step.Level}: {mission}");
                    rig.Get<IMissionCatalog>().Get(mission).Direct.ShouldBeFalse($"{step.Level}: {mission}");
                }
            }
        }
    }

    [Test]
    public void EveryLevelHasSomewhereToGo()
        => rig.Get<IReputationCatalog>().All.Where(step => step.Sources.All(source => source.Lead is null)).ShouldBeEmpty();

    [Test]
    public void AnObjectiveWithAPlanBeginsIt()
    {
        attention.PickPerson(3);

        guide.Follow(new Lead { Plan = MissionKind.Meeting, Hint = "Plan." });

        attention.Page.ShouldBe(PageKind.Plan);
        attention.Plan.ShouldBe(MissionKind.Meeting);
        attention.Person.ShouldBe(-1);
    }

    [Test]
    public void AnOpenPageStaysOpenWhenFollowedAgain()
    {
        Lead lead = new() { Page = PageKind.Town, Hint = "Town." };

        guide.Follow(lead);
        guide.Follow(lead);

        attention.Page.ShouldBe(PageKind.Town);
    }

    [Test]
    public void AKindOfPersonIsShownFurthestAlongFirst()
    {
        Person officer = rig.State.People.Where(person => person.Role == Role.Officer).Last();
        officer.Confidence = 30;
        List<int> looks = [];
        attention.Looked += (person, _) => looks.Add(person);

        guide.Follow(new Lead { Role = Role.Officer, Hint = "Officer." });

        attention.Page.ShouldBe(PageKind.Person);
        attention.Person.ShouldBe(officer.Id);
        looks.ShouldBe([officer.Id]);
    }

    [Test]
    public void ThoseWhoWillNotYetListenAreShownLast()
    {
        rig.Cult.ReputationLevel = 7;

        guide.Follow(new Lead { Role = Role.Officer, Hint = "Officer." });

        rig.Get<IRecruiting>().Reluctance(rig.State.People[attention.Person]).ShouldBeNull();
    }

    [Test]
    public void TreatingLeadsToTheProspectWhoseOwnPageOffersIt()
    {
        Person near = rig.State.People.First(person => person.Role == Role.Drifter);
        near.Known = true;
        near.Confidence = 40;
        rig.Cult.ReputationLevel = 2;

        guide.Follow(rig.Get<IReputationCatalog>().Get(2).Sources[0].Lead!);

        attention.Page.ShouldBe(PageKind.Person);
        attention.Person.ShouldBe(near.Id);
    }

    [Test]
    public void WithNoStrangerAboutThePageIsOpenedInstead()
    {
        foreach (Person person in rig.State.People.Skip(1))
        {
            person.Known = true;
        }

        guide.Stranger().ShouldBeNull();
        guide.Follow(new Lead { Stranger = true, Page = PageKind.Prospects, Hint = "Stranger." });

        attention.Page.ShouldBe(PageKind.Prospects);
    }
}
