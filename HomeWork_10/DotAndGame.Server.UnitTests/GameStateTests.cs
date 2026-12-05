using DotAndGame.Server;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public sealed class GameStateTests
{
    [TestMethod]
    public void FirstPlayerReceivesFirstPaletteColor()
    {
        var state = new GameState();

        var player = state.AddPlayer("p1", "Alex");

        Assert.AreEqual("#E74C3C", player.Color);
    }

    [TestMethod]
    public void ActivePlayersReceiveDifferentColors()
    {
        var state = new GameState();

        var first = state.AddPlayer("p1", "Alex");
        var second = state.AddPlayer("p2", "Maria");

        Assert.AreNotEqual(first.Color, second.Color);
    }

    [TestMethod]
    public void PointKeepsOwnerAndColor()
    {
        var state = new GameState();
        var player = state.AddPlayer("p1", "Alex");

        var point = state.AddPoint(player.Id, 0.25f, 0.4f);

        Assert.IsNotNull(point);
        Assert.AreEqual(player.Id, point.PlayerId);
        Assert.AreEqual(player.Color, point.Color);
    }

    [TestMethod]
    public void InvalidCoordinatesAreRejected()
    {
        var state = new GameState();
        var player = state.AddPlayer("p1", "Alex");

        Assert.IsNull(state.AddPoint(player.Id, 1.1f, 0.5f));
        Assert.IsNull(state.AddPoint(player.Id, float.NaN, 0.5f));
        Assert.AreEqual(0, state.PointCount);
    }

    [TestMethod]
    public void PointsRemainWhenOneOfSeveralPlayersDisconnects()
    {
        var state = new GameState();
        var alex = state.AddPlayer("p1", "Alex");
        state.AddPlayer("p2", "Maria");
        state.AddPoint(alex.Id, 0.2f, 0.3f);

        var reset = state.RemovePlayer(alex.Id);

        Assert.IsFalse(reset);
        Assert.AreEqual(1, state.PlayerCount);
        Assert.AreEqual(1, state.PointCount);
        Assert.AreEqual(alex.Color, state.CreateSnapshot().Points![0].Color);
    }

    [TestMethod]
    public void LastDisconnectClearsPointsAndStartsEmptySession()
    {
        var state = new GameState();
        var alex = state.AddPlayer("p1", "Alex");
        state.AddPoint(alex.Id, 0.2f, 0.3f);

        var reset = state.RemovePlayer(alex.Id);
        var snapshot = state.CreateSnapshot();

        Assert.IsTrue(reset);
        Assert.AreEqual(0, state.PlayerCount);
        Assert.AreEqual(0, state.PointCount);
        Assert.AreEqual(0, snapshot.Players!.Count);
        Assert.AreEqual(0, snapshot.Points!.Count);

        var next = state.AddPlayer("p2", "Ivan");
        Assert.AreEqual("#E74C3C", next.Color);
    }

    [TestMethod]
    public void FreedColorCanBeReused()
    {
        var state = new GameState();
        var alex = state.AddPlayer("p1", "Alex");
        var maria = state.AddPlayer("p2", "Maria");

        state.RemovePlayer(alex.Id);
        var ivan = state.AddPlayer("p3", "Ivan");

        Assert.AreEqual(alex.Color, ivan.Color);
        Assert.AreNotEqual(maria.Color, ivan.Color);
    }

    [TestMethod]
    public void NewClientSnapshotContainsExistingPlayersAndPoints()
    {
        var state = new GameState();
        var alex = state.AddPlayer("p1", "Alex");
        state.AddPoint(alex.Id, 0.6f, 0.7f);
        state.AddPlayer("p2", "Maria");

        var snapshot = state.CreateSnapshot();

        Assert.AreEqual(2, snapshot.Players!.Count);
        Assert.AreEqual(1, snapshot.Points!.Count);
    }
}
