namespace Markwardt.CultManager;

internal sealed class AttentionTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void GoingBackReturnsToTheListFirstLeft()
    {
        Attention attention = new();
        attention.Toggle(PageKind.Flock);
        attention.PickPerson(1);
        attention.PickSite(2);

        attention.Origin.ShouldBe(PageKind.Flock);

        attention.Return();

        attention.Page.ShouldBe(PageKind.Flock);
        attention.Origin.ShouldBe(PageKind.None);
        attention.Site.ShouldBe(-1);
    }

    [Test]
    public void NothingLeadsBackFromSomebodyPickedInTheTown()
    {
        Attention attention = new();
        attention.PickPerson(1);

        attention.Origin.ShouldBe(PageKind.None);
    }
}
