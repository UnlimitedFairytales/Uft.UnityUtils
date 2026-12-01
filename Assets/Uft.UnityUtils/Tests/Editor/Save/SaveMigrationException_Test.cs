using NUnit.Framework;
using System;
using Uft.UnityUtils.Save;

namespace Uft.UnityUtils.Tests.Editor.Save
{
    internal class SaveMigrationException_Test
    {
        [Test]
        public void C010_MessageOnly()
        {
            // Arrange
            // -
            // Act
            var ex = new SaveMigrationException("msg");
            // Assert
            Assert.AreEqual("msg", ex.Message);
            Assert.IsNull(ex.InnerException);
        }

        [Test]
        public void C020_MessageAndInnerException()
        {
            // Arrange
            var inner = new InvalidOperationException("inner");
            // Act
            var ex = new SaveMigrationException("msg", inner);
            // Assert
            Assert.AreEqual("msg", ex.Message);
            Assert.AreSame(inner, ex.InnerException);
        }
    }
}
