using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public class UserSessionServiceTests
{
    [TestMethod]
    public void CreateSession_ReturnsUniqueSessionId()
    {
        // Arrange
        var service = new UserSessionService();

        // Act
        string sessionId = service.CreateSession(1);

        // Assert
        Assert.IsNotNull(sessionId);
        Assert.IsFalse(string.IsNullOrWhiteSpace(sessionId));
    }

    [TestMethod]
    public void CreateSession_MultipleCalls_ReturnsUniqueIds()
    {
        // Arrange
        var service = new UserSessionService();

        // Act
        string id1 = service.CreateSession(1);
        string id2 = service.CreateSession(2);
        string id3 = service.CreateSession(1);

        // Assert
        Assert.AreNotEqual(id1, id2);
        Assert.AreNotEqual(id2, id3);
        Assert.AreNotEqual(id1, id3);
    }

    [TestMethod]
    public void GetUserId_ValidSession_ReturnsUserId()
    {
        // Arrange
        var service = new UserSessionService();
        string sessionId = service.CreateSession(42);

        // Act
        int? userId = service.GetUserId(sessionId);

        // Assert
        Assert.AreEqual(42, userId);
    }

    [TestMethod]
    public void GetUserId_NullSessionId_ReturnsNull()
    {
        // Arrange
        var service = new UserSessionService();

        // Act
        int? userId = service.GetUserId(null);

        // Assert
        Assert.IsNull(userId);
    }

    [TestMethod]
    public void GetUserId_EmptySessionId_ReturnsNull()
    {
        // Arrange
        var service = new UserSessionService();

        // Act
        int? userId = service.GetUserId(string.Empty);

        // Assert
        Assert.IsNull(userId);
    }

    [TestMethod]
    public void GetUserId_WhitespaceSessionId_ReturnsNull()
    {
        // Arrange
        var service = new UserSessionService();

        // Act
        int? userId = service.GetUserId("   ");

        // Assert
        Assert.IsNull(userId);
    }

    [TestMethod]
    public void GetUserId_UnknownSessionId_ReturnsNull()
    {
        // Arrange
        var service = new UserSessionService();

        // Act
        int? userId = service.GetUserId("unknown-session-id");

        // Assert
        Assert.IsNull(userId);
    }

    [TestMethod]
    public void GetUserId_RemovedSession_ReturnsNull()
    {
        // Arrange
        var service = new UserSessionService();
        string sessionId = service.CreateSession(10);

        // Act
        service.RemoveSession(sessionId);
        int? userId = service.GetUserId(sessionId);

        // Assert
        Assert.IsNull(userId);
    }

    [TestMethod]
    public void RemoveSession_NullSessionId_DoesNotThrow()
    {
        // Arrange
        var service = new UserSessionService();

        // Act & Assert
        service.RemoveSession(null);
        service.RemoveSession(string.Empty);
    }
}
