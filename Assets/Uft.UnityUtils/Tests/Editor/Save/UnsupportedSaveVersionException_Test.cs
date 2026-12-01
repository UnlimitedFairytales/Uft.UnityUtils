using NUnit.Framework;
using Uft.UnityUtils.Save;

namespace Uft.UnityUtils.Tests.Editor.Save
{
    internal class UnsupportedSaveVersionException_Test
    {
        [Test]
        public void C010_MessageOnly()
        {
            // Arrange
            // -
            // Act
            var ex = new UnsupportedSaveVersionException("msg");
            // Assert
            Assert.AreEqual("msg", ex.Message);
            Assert.IsNull(ex.InnerException);
        }
    }
}
