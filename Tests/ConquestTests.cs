namespace Markwardt.CultManager;

/// <summary>
/// Tests for the war for the city: scouting, claiming, fighting rivals and the order, outposts and raids on the valley.
/// </summary>
internal sealed class ConquestTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IConquest conquest = null!;
    private IBattlefield battlefield = null!;

    /// <summary>
    /// Sets up a city with four followers at the prophet's side and funds to spend.
    /// </summary>
    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        rig.Cult.ReputationLevel = 14;
        rig.Cult.SanctumLevel = 3;
        rig.Cult.Funds = 500000;
        rig.Cult.Supplies = 200;
        rig.Cult.Essence = 100;
        foreach (Person person in rig.State.People.Where(person => person.Role == Role.Student).Take(10))
        {
            rig.Get<IFlock>().Join(person);
            person.Entourage = true;
            person.Rank = Rank.Acolyte;
            person.Skills = [3, 3, 3, 3];
        }

        rig.State.Minutes = (2 * 1440) + (10 * 60);
        rig.Get<ITravel>().Go(Destination.City);
        conquest = rig.Get<IConquest>();
        battlefield = rig.Get<IBattlefield>();
    }

    /// <summary>
    /// Nobody can be looked into before standing is high enough, and what is found comes in order.
    /// </summary>
    [Test]
    public void ScoutingFindsRivalsThenTheirHomesThenTheOrder()
    {
        conquest.ScoutRefusal().ShouldNotBeNull();
        ConquestState war = rig.State.Conquest;
        for (int round = 0; round < 60 && !war.OrderKnown; round++)
        {
            rig.Cult.ReputationLevel = 13 + (war.Rivals.Any(rival => !rival.Known) ? 3 : war.Rivals.Any(rival => !rival.HomeKnown) ? 5 : 9);
            rig.State.Minutes += 1440;
            conquest.Scout();
        }

        war.Rivals.ShouldAllBe(rival => rival.Known && rival.HomeKnown);
        war.OrderKnown.ShouldBeTrue();
        war.LastScoutDay.ShouldBe(rig.State.Day);
    }

    /// <summary>
    /// A district nobody holds can be claimed for funds, and it then pays each midnight.
    /// </summary>
    [Test]
    public void AFreeDistrictCanBeClaimedAndPays()
    {
        conquest.Held.ShouldBe(1);
        conquest.ClaimRefusal(7).ShouldBeNull();
        int funds = rig.Cult.Funds;
        conquest.Claim(7);
        conquest.Held.ShouldBe(2);
        rig.Cult.Funds.ShouldBeLessThan(funds);
        conquest.ClaimRefusal(7).ShouldNotBeNull();
        int after = rig.Cult.Funds;
        conquest.Midnight();
        rig.Cult.Funds.ShouldBeGreaterThan(after);
    }

    /// <summary>
    /// A district held by a rival cannot be claimed until its guard is beaten in a raid.
    /// </summary>
    [Test]
    public void ARivalDistrictNeedsABrokenGuard()
    {
        rig.Cult.ReputationLevel = 13 + (4);
        rig.State.Conquest.Rivals[0].Known = true;
        conquest.ClaimRefusal(3).ShouldNotBeNull();
        conquest.RaidRefusal(3).ShouldBeNull();
        conquest.Raid(3);
        battlefield.Current.ShouldNotBeNull();
        battlefield.Current.Cause.ShouldBe(SkirmishCause.Turf);
        foreach (Fighter foe in battlefield.Current.Fighters.Where(fighter => fighter.Police))
        {
            foe.Health = 0;
        }

        int strength = rig.State.Conquest.Rivals[0].Strength;
        battlefield.Update(1);
        battlefield.Current.ShouldBeNull();
        rig.State.Conquest.Districts[3].Broken.ShouldBeTrue();
        rig.State.Conquest.Rivals[0].Strength.ShouldBeLessThan(strength);
        conquest.ClaimRefusal(3).ShouldBeNull();
        conquest.Claim(3);
        rig.State.Conquest.Districts[3].Owner.ShouldBe(Hold.Cult);
    }

    /// <summary>
    /// A rival's home town can be stormed only once it is known, and destroying the rival frees its districts.
    /// </summary>
    [Test]
    public void DestroyingARivalFreesItsDistricts()
    {
        rig.Cult.ReputationLevel = 13 + (6);
        ConquestState war = rig.State.Conquest;
        war.Rivals[1].Known = true;
        conquest.AssaultRefusal(1).ShouldNotBeNull();
        war.Rivals[1].HomeKnown = true;
        rig.Cult.ReputationLevel = 13 + (5);
        conquest.AssaultRefusal(1).ShouldNotBeNull();
        rig.Cult.ReputationLevel = 13 + (6);
        conquest.AssaultRefusal(1).ShouldBeNull();
        conquest.Assault(1);
        battlefield.Current.ShouldNotBeNull();
        foreach (Fighter foe in battlefield.Current.Fighters.Where(fighter => fighter.Police))
        {
            foe.Health = 0;
        }

        battlefield.Update(1);
        war.Rivals[1].Destroyed.ShouldBeTrue();
        war.Districts[0].Owner.ShouldBe(Hold.Free);
        conquest.AssaultRefusal(1).ShouldNotBeNull();
    }

    /// <summary>
    /// The order's cathedral can only be stormed once the order is known and the cult is great enough, and breaking it frees its districts.
    /// </summary>
    [Test]
    public void BreakingTheOrderFreesItsDistricts()
    {
        ConquestState war = rig.State.Conquest;
        conquest.PurgeRefusal().ShouldNotBeNull();
        war.OrderKnown = true;
        rig.Cult.ReputationLevel = 13 + (9);
        conquest.PurgeRefusal().ShouldNotBeNull();
        rig.Cult.ReputationLevel = 13 + (10);
        conquest.PurgeRefusal().ShouldBeNull();
        conquest.ClaimRefusal(1).ShouldNotBeNull();
        conquest.Purge();
        foreach (Fighter foe in battlefield.Current!.Fighters.Where(fighter => fighter.Police))
        {
            foe.Health = 0;
        }

        battlefield.Update(1);
        war.OrderBroken.ShouldBeTrue();
        war.Districts.ShouldNotContain(district => district.Owner == Hold.Order);
        conquest.PurgeRefusal().ShouldNotBeNull();
    }

    /// <summary>
    /// A claimed outpost pays out each midnight, costs time, and cannot be claimed twice.
    /// </summary>
    [Test]
    public void AnOutpostPaysEachMidnight()
    {
        conquest.OutpostRefusal(Destination.HollowFarm).ShouldBeNull();
        double minutes = rig.State.Minutes;
        conquest.Outpost(Destination.HollowFarm);
        rig.State.Minutes.ShouldBeGreaterThan(minutes + 60);
        rig.State.Conquest.Claimed.ShouldContain(Destination.HollowFarm);
        conquest.OutpostRefusal(Destination.HollowFarm).ShouldNotBeNull();
        conquest.OutpostRefusal(Destination.City).ShouldNotBeNull();
        int supplies = rig.Cult.Supplies;
        conquest.Midnight();
        rig.Cult.Supplies.ShouldBeGreaterThan(supplies);
    }

    /// <summary>
    /// A place that has not yet been told of cannot be claimed, and the map grows with the climb.
    /// </summary>
    [Test]
    public void PlacesShowOnTheMapAsTheClimbGoesOn()
    {
        rig.Cult.ReputationLevel = 14;
        conquest.OutpostRefusal(Destination.RidgeLookout).ShouldNotBeNull();
        rig.Cult.ReputationLevel = 17;
        conquest.OutpostRefusal(Destination.RidgeLookout).ShouldBeNull();
        new Atlas().All.Where(place => place.Reveal <= 13).Select(place => place.Destination).ShouldBe([Destination.PineValley, Destination.City], ignoreOrder: true);
    }

    /// <summary>
    /// The lookout lowers police attention each midnight and the market brings in pamphlets.
    /// </summary>
    [Test]
    public void TheLookoutAndTheMarketGiveWhatTheyPromise()
    {
        rig.Cult.ReputationLevel = 18;
        conquest.Outpost(Destination.RidgeLookout);
        rig.State.Conquest.Claimed.ShouldContain(Destination.RidgeLookout);
        conquest.Outpost(Destination.CrossroadsMarket);
        rig.Cult.Heat = 50;
        int pamphlets = rig.Cult.Pamphlets;
        conquest.Midnight();
        rig.Cult.Heat.ShouldBeLessThan(50);
        rig.Cult.Pamphlets.ShouldBeGreaterThan(pamphlets);
    }

    /// <summary>
    /// Rivals only march on the valley from a high enough standing, and when the cult is away those left behind decide it.
    /// </summary>
    [Test]
    public void RaidsOnTheValleyComeLateAndResolveWhileAway()
    {
        ConquestState war = rig.State.Conquest;
        war.Rivals[0].Known = true;
        rig.Cult.ReputationLevel = 13 + (5);
        for (int day = 0; day < 40; day++)
        {
            rig.State.Minutes += 1440;
            conquest.Midnight();
        }

        war.Threat.ShouldBeNull();
        rig.Cult.ReputationLevel = 13 + (6);
        for (int day = 0; day < 80 && war.Threat is null; day++)
        {
            rig.State.Minutes += 1440;
            conquest.Midnight();
        }

        war.Threat.ShouldNotBeNull();
        int funds = rig.Cult.Funds;
        rig.State.Minutes = war.Threat.Day * 1440.0;
        conquest.Hour(19);
        war.Threat.ShouldBeNull();
        (war.Defended + war.Overrun).ShouldBe(1);
        if (war.Overrun == 1)
        {
            rig.Cult.Funds.ShouldBeLessThan(funds);
        }
    }

    /// <summary>
    /// Nothing of the war can be done from the valley.
    /// </summary>
    [Test]
    public void TheWarIsFoughtFromTheCity()
    {
        rig.Get<ITravel>().Go(Destination.PineValley);
        conquest.ClaimRefusal(7).ShouldNotBeNull();
        conquest.ScoutRefusal().ShouldNotBeNull();
        conquest.PurgeRefusal().ShouldNotBeNull();
    }

    /// <summary>
    /// A cult that does everything the war offers, in any order the rules allow, reaches the last level and takes the city.
    /// </summary>
    [Test]
    public void TheWholeWarCanBeWon()
    {
        IReputation reputation = rig.Get<IReputation>();
        IProgression progression = rig.Get<IProgression>();
        IFlock flock = rig.Get<IFlock>();
        foreach (Person official in rig.State.People.Where(person => person.Role is Role.Mayor or Role.Councillor).Take(3))
        {
            flock.Join(official);
            official.Entourage = false;
        }

        ConquestState war = rig.State.Conquest;
        Deed[] daily = [Deed.Convert, Deed.Takeover, Deed.Blackmail, Deed.Racket, Deed.Discovery, Deed.Meeting];
        for (int day = 0; day < 600 && !rig.State.Finished; day++)
        {
            rig.State.Minutes += 1440;
            rig.Cult.Funds = 900000;
            rig.Cult.Supplies = 300;
            rig.Cult.Essence = 100;
            foreach (Person person in rig.State.Followers)
            {
                person.Entourage = false;
                person.Away = false;
            }

            reputation.Earn(daily[day % daily.Length]);
            progression.Check();
            conquest.Midnight();
            if (war.Threat is not null)
            {
                rig.State.Minutes = Math.Max(rig.State.Minutes, (war.Threat.Day * 1440.0) + 1200);
                conquest.Hour(19);
                Win();
            }

            conquest.Scout();
            for (int district = 0; district < war.Districts.Count; district++)
            {
                if (conquest.RaidRefusal(district) is null)
                {
                    conquest.Raid(district);
                    Win();
                }

                conquest.Claim(district);
            }

            for (int rival = 0; rival < war.Rivals.Count; rival++)
            {
                if (conquest.AssaultRefusal(rival) is null)
                {
                    conquest.Assault(rival);
                    Win();
                }
            }

            if (conquest.PurgeRefusal() is null)
            {
                conquest.Purge();
                Win();
            }

            progression.Check();
        }

        rig.State.Finished.ShouldBeTrue();
        rig.Cult.ReputationLevel.ShouldBe(23);
    }

    private void Win()
    {
        if (battlefield.Current is null)
        {
            return;
        }

        foreach (Fighter foe in battlefield.Current.Fighters.Where(fighter => fighter.Police))
        {
            foe.Health = 0;
        }

        battlefield.Update(1);
        rig.Get<IProgression>().Check();
    }
}
