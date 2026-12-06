namespace Markwardt.CultManager;

internal sealed class IdentityTests(Node testScene) : TestClass(testScene)
{
    private readonly IIdentityCatalog identities = new IdentityCatalog(new SeededDice(5));

    [Test]
    public void ANewGameTakesTheNamesAndFaceThePlayerChose()
    {
        GameRig rig = new();
        CultIdentity chosen = new() { Name = "The Ninth Tide", Prophet = "Mother Ruth", Body = ProphetBody.Woman, Style = 1, Outfit = ProphetOutfit.Rags };

        rig.Session.New(7, chosen);

        rig.State.Identity.ShouldBe(chosen);
        rig.State.Prophet.Name.ShouldBe("Mother Ruth");
        rig.State.Prophet.Look.ShouldBe(chosen.Look(ProphetOutfit.Rags));
    }

    [Test]
    public void OutfitsAreEarnedAsTheCultClimbs()
    {
        CultState cult = new();
        identities.Outfits(cult).ShouldBe([ProphetOutfit.Rags]);

        cult.ReputationLevel = 5;
        identities.Outfits(cult).ShouldBe([ProphetOutfit.Rags, ProphetOutfit.Preacher]);

        cult.DarkLevel = 1;
        identities.Outfits(cult).ShouldBe([ProphetOutfit.Rags, ProphetOutfit.Preacher, ProphetOutfit.Vestments]);
    }

    [Test]
    public void TheProphetWearsWhatWasChosenOnceItIsEarned()
    {
        GameRig rig = new();
        CultIdentity woman = new() { Body = ProphetBody.Woman, Style = 3, Outfit = ProphetOutfit.Preacher };
        rig.Session.Adopt(woman);
        rig.State.Prophet.Look.ShouldBe(woman.Look(ProphetOutfit.Rags));

        rig.Cult.ReputationLevel = 7;
        rig.Get<IDarkArts>().Grow();
        rig.State.Prophet.Look.ShouldBe(woman.Look(ProphetOutfit.Rags));

        rig.Session.Adopt(woman);
        rig.State.Prophet.Look.ShouldBe(woman.Look(ProphetOutfit.Preacher));

        rig.Session.Adopt(woman with { Outfit = ProphetOutfit.Rags });
        rig.State.Prophet.Look.ShouldBe(woman.Look(ProphetOutfit.Rags));
    }

    [Test]
    public void AGameSavedWithoutAChoiceKeepsTheBestEarned()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 7;
        rig.State.Identity = new();

        rig.Session.Restore(rig.State);

        rig.State.Identity.Outfit.ShouldBe(ProphetOutfit.Preacher);
    }

    [Test]
    public void AProphetInAFightChangesAtOnce()
    {
        GameRig rig = new();
        Fighter prophet = new() { Person = 0, Look = 16 };
        Fighter other = new() { Person = -1, Look = 11 };
        rig.State.Skirmishes.Add(new Skirmish { Fighters = [prophet, other] });
        CultIdentity woman = new() { Body = ProphetBody.Woman };

        rig.Session.Adopt(woman);

        prophet.Look.ShouldBe(woman.Look(ProphetOutfit.Rags));
        other.Look.ShouldBe(11);
    }

    [Test]
    public void EveryAppearanceHasItsOwnRowOnThePeopleSheet()
    {
        List<int> rows = [.. Enum.GetValues<ProphetBody>().SelectMany(body => Enumerable.Range(0, 4).SelectMany(style => Enum.GetValues<ProphetOutfit>().Select(outfit => new CultIdentity { Body = body, Style = style }.Look(outfit))))];

        rows.Distinct().Count().ShouldBe(24);
        rows.Max().ShouldBeLessThan(Size("res://Assets/Characters/People.png").Y / 80);
        new CultIdentity().Look(ProphetOutfit.Rags).ShouldBe(16);
    }

    [Test]
    public void NamesAreMadeFitForUse()
    {
        CultIdentity settled = identities.Settle(new() { Name = "   ", Prophet = "  {cult}\nA name that runs on far too long to be shown  ", Style = 9, Symbol = (CultSymbol)99 });

        settled.Name.ShouldBe("The Open Eye");
        settled.Prophet.ShouldBe("cultA name that runs on");
        settled.Style.ShouldBe(3);
        settled.Symbol.ShouldBe(CultSymbol.Eye);
    }

    [Test]
    public void AnInventedIdentityNeedsNoMending()
    {
        for (int i = 0; i < 40; i++)
        {
            CultIdentity invented = identities.Invent();
            identities.Settle(invented).ShouldBe(invented);
        }
    }

    [Test]
    public void StoriesSpeakOfTheCultByName()
    {
        CultIdentity identity = new() { Name = "The Quiet Door" };
        List<string> stories = [.. new ReputationCatalog().All.Select(step => identity.Speak($"{step.Story} {step.Advice}"))];

        stories.ShouldContain(story => story.Contains("The Quiet Door"));
        stories.ShouldNotContain(story => story.Contains('{'));
    }

    [Test]
    public async Task TheIdentityIsSavedAndASaveWithoutOneHasThePlainOne()
    {
        GameRig rig = new();
        ISaveStore saves = rig.Get<ISaveStore>();
        await saves.Write(rig.State);
        string path = Directory.GetFiles(rig.Get<SaveOptions>().Folder, "*.json").Single();
        CultIdentity chosen = new() { Name = "Daughters of Ash", Symbol = CultSymbol.Flame, Cloth = ClothColor.Teal, Hair = HairColor.White, Outfit = ProphetOutfit.Rags };
        rig.Session.Adopt(chosen);

        await saves.Write(rig.State);
        (await saves.Read()).ShouldNotBeNull().Identity.ShouldBe(chosen);

        System.Text.Json.Nodes.JsonObject bare = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
        bare.Remove(nameof(GameState.Identity)).ShouldBeTrue();
        await File.WriteAllTextAsync(path, bare.ToJsonString());
        (await saves.Read()).ShouldNotBeNull().Identity.ShouldBe(new CultIdentity());
        File.Delete(path);
    }

    [Test]
    public void ThePlainColoursLeaveThePictureAsDrawn()
    {
        byte[] pixels = [146, 34, 40, 254, 10, 20, 30, 255, 0, 0, 0, 0];

        new Dye(identities).Apply(pixels, new CultIdentity());

        pixels.ShouldBe(new byte[] { 146, 34, 40, 255, 10, 20, 30, 255, 0, 0, 0, 0 });
    }

    [Test]
    public void OnlyMarkedPixelsTakeTheCultsColoursAndKeepTheirShading()
    {
        // Cloth in its middle tone, the same cloth in shadow, and an unmarked pixel of the same colour.
        byte[] pixels = [146, 34, 40, 254, 73, 17, 20, 254, 146, 34, 40, 255];

        new Dye(identities).Apply(pixels, new CultIdentity { Cloth = ClothColor.Emerald });

        Color emerald = identities.Of(ClothColor.Emerald);
        pixels[..4].ShouldBe(new byte[] { (byte)emerald.R8, (byte)emerald.G8, (byte)emerald.B8, 255 });
        ((int)pixels[5]).ShouldBeInRange((emerald.G8 / 2) - 2, (emerald.G8 / 2) + 2);
        pixels[8..].ShouldBe(new byte[] { 146, 34, 40, 255 });
    }

    [Test]
    public void DeepClothTakesTheHueButKeepsItsDepth()
    {
        // One button face of the interface, marked as the deep cloth.
        byte[] pixels = [73, 17, 20, 249];

        new Dye(identities).Apply(pixels, new CultIdentity { Cloth = ClothColor.Bone });

        ((int)pixels[0]).ShouldBeInRange(34, 40);
        ((int)pixels[2]).ShouldBeLessThan(pixels[0]);
        Luminance(pixels).ShouldBe(Luminance([73, 17, 20]), 2);
        pixels[3].ShouldBe((byte)255);
    }

    [Test]
    public void TheImportedFramesHoldEveryPartAndTakeTheCultsColours()
    {
        using Image image = Sheet("res://Assets/Ui/Frames.png");
        byte[] pixels = image.GetData();

        foreach (UiPart part in Enum.GetValues<UiPart>())
        {
            Rect2I region = (Rect2I)part.Region;
            new Rect2I(Vector2I.Zero, image.GetSize()).Encloses(region).ShouldBeTrue(part.ToString());
            using Image drawn = image.GetRegion(region);
            drawn.IsInvisible().ShouldBeFalse(part.ToString());
        }

        HashSet<int> marks = [.. pixels.Where((_, index) => index % 4 == 3).Where(alpha => alpha is >= 249 and < 255).Select(alpha => 255 - alpha)];
        marks.ShouldBe([1, 2, 6], ignoreOrder: true);
    }

    [Test]
    public void TheImportedPeopleCarryEveryPartThatCanBeRecoloured()
    {
        using Image image = Sheet("res://Assets/Characters/People.png");
        byte[] pixels = image.GetData();

        HashSet<int> parts = [.. pixels.Where((_, index) => index % 4 == 3).Where(alpha => alpha is > 0 and < 255).Select(alpha => 255 - alpha)];

        parts.ShouldBe([1, 2, 3, 4, 5], ignoreOrder: true);
    }

    [Test]
    public void EverySymbolIsDrawnToTheSameSizeSoItCanBeRepaintedInPlace()
    {
        foreach (string name in new[] { "HqShack", "HqHouse", "HqCompound", "HqTemple", "BillboardCult", "RitualCircle", "Soapbox" })
        {
            Vector2I size = Size($"res://Assets/Cult/{CultSymbol.Eye}/{name}.png");
            foreach (CultSymbol symbol in Enum.GetValues<CultSymbol>())
            {
                Size($"res://Assets/Cult/{symbol}/{name}.png").ShouldBe(size);
            }
        }

        Size("res://Assets/Ui/Symbols.png").X.ShouldBe(Enum.GetValues<CultSymbol>().Length * 32);
        Size("res://Assets/Ui/Banners.png").X.ShouldBe(Enum.GetValues<CultSymbol>().Length * 21);
    }

    [Test]
    public void DressingRepaintsThePicturesAlreadyHandedOut()
    {
        using FakeShelf shelf = new();
        Livery livery = new(shelf, new Dye(identities));
        Texture2D people = livery.People;
        Texture2D shack = livery.Sanctum(3);

        livery.Dress(new CultIdentity { Cloth = ClothColor.Sapphire, Symbol = CultSymbol.Skull });

        livery.People.ShouldBeSameAs(people);
        livery.Sanctum(3).ShouldBeSameAs(shack);
        livery.Banner().Region.Position.X.ShouldBe((int)CultSymbol.Skull * 21);
        livery.Symbol(CultSymbol.Moon).Region.Position.X.ShouldBe(32);
        livery.Identity.Symbol.ShouldBe(CultSymbol.Skull);
        // Disposed here, so nothing of the engine is left to be freed as it shuts down.
        people.Dispose();
        shack.Dispose();
    }

    private double Luminance(ReadOnlySpan<byte> pixel)
        => (0.299 * pixel[0]) + (0.587 * pixel[1]) + (0.114 * pixel[2]);

    private Vector2I Size(string path)
    {
        using Image image = Sheet(path);
        return image.GetSize();
    }

    private Image Sheet(string path)
    {
        Image image = GD.Load<Texture2D>(path).GetImage();
        image.Convert(Image.Format.Rgba8);
        return image;
    }
}
