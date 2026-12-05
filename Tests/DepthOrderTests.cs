namespace Markwardt.CultManager;

internal sealed class DepthOrderTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void ALongPieceIsDrawnOverTheWallBehindItsFarEnd()
    {
        // The wall's middle is lower on screen than the bed's, which sorting by one point each got wrong.
        Footing bed = Covering(1, 0, 1, 2);
        Footing wall = Covering(1, 1, 0, 1);

        Order(bed, wall).ShouldBe([1, 0]);
    }

    [Test]
    public void AWallBeforeAPieceIsDrawnOverIt()
        => Order(Covering(2, 0, 0, 1), Covering(0, 0, 2, 1)).ShouldBe([1, 0]);

    [Test]
    public void SomebodyOnAPieceIsDrawnOverItAndSomebodyBehindIsNot()
    {
        Footing bed = Covering(1, 1, 1, 2);
        Footing lying = Covering(1.5f, 1.2f, 0, 0) with { Girth = 0.375f };
        Footing behind = Covering(0.8f, 2.5f, 0, 0) with { Girth = 0.375f };

        Order(lying, bed, behind).ShouldBe([2, 1, 0]);
    }

    private Footing Covering(float x, float y, float width, float depth)
        => new() { Ground = new Rect2(x, y, width, depth) };

    private IReadOnlyList<int> Order(params Footing[] footings)
        => new DepthOrder().Arrange(footings);
}
