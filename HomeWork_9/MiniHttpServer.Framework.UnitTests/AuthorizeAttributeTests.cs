using System;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniHttpServer.Framework.Attributes;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public class AuthorizeAttributeTests
{
    [TestMethod]
    public void AuthorizeAttribute_CanBeAppliedToClass()
    {
        // Arrange & Act
        var attribute = new AuthorizeAttribute();

        // Assert
        Assert.IsNotNull(attribute);
        Assert.IsInstanceOfType(attribute, typeof(Attribute));
    }

    [TestMethod]
    public void AuthorizeAttribute_AttributeUsage_AllowsClassAndMethod()
    {
        // Arrange
        var attributeUsage = typeof(AuthorizeAttribute)
            .GetCustomAttribute<AttributeUsageAttribute>();

        // Act & Assert
        Assert.IsNotNull(attributeUsage);
        Assert.IsTrue(attributeUsage.ValidOn.HasFlag(AttributeTargets.Class));
        Assert.IsTrue(attributeUsage.ValidOn.HasFlag(AttributeTargets.Method));
    }

    [TestMethod]
    public void AuthorizeAttribute_HasNoCustomProperties()
    {
        // Arrange
        var attribute = new AuthorizeAttribute();

        // Act & Assert
        var properties = attribute.GetType().GetProperties(
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.AreEqual(0, properties.Length);
    }
}
