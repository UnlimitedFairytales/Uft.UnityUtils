using NUnit.Framework;
using System;
using System.IO;
using System.Text;
using Uft.UnityUtils.Save;

namespace Uft.UnityUtils.Tests.Editor.Save
{
    internal class SaveSerializer_Test
    {
        const int HEADER_SIZE = 16;
        const int OFFSET_VERSION = 0;
        const int OFFSET_PAYLOAD_LENGTH = 4;

        class FakeMigrator : ISaveMigrator
        {
            public int callCount = 0;
            public string receivedJson = null;
            public int receivedSaveDataVersion = 0;
            public int receivedTargetVersion = 0;
            public string resultJson = "";

            public string Migrate(string json, int saveDataVersion, int targetVersion)
            {
                this.callCount++;
                this.receivedJson = json;
                this.receivedSaveDataVersion = saveDataVersion;
                this.receivedTargetVersion = targetVersion;
                return this.resultJson;
            }
        }

        static int ReadInt(byte[] buffer, int offset) => BitConverter.ToInt32(buffer, offset);

        static void WriteInt(byte[] buffer, int offset, int value)
            => BitConverter.GetBytes(value).CopyTo(buffer, offset);

        [Test]
        public void C010_FixedSizeLessThanHeader_Throws()
        {
            // Arrange
            // -
            // Act
            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new SaveSerializer<SaveTestData>(HEADER_SIZE - 1));
        }

        [Test]
        public void C011_FixedSizeEqualsHeader_DoesNotThrow()
        {
            // Arrange
            // -
            // Act
            // Assert
            Assert.DoesNotThrow(() => _ = new SaveSerializer<SaveTestData>(HEADER_SIZE));
        }

        [Test]
        public void C012_DefaultArguments_DoesNotThrow()
        {
            // Arrange
            // -
            // Act
            // Assert
            Assert.DoesNotThrow(() => _ = new SaveSerializer<SaveTestData>());
        }

        [Test]
        public void T010_Serialize_WritesHeaderAndFixedLength()
        {
            // Arrange
            var serializer = new SaveSerializer<SaveTestData>(256);
            var data = new SaveTestData { value = 7, name = "abc" };
            var expectedPayload = Encoding.UTF8.GetBytes(UnityEngine.JsonUtility.ToJson(data));
            // Act
            var buffer = serializer.Serialize(data, 3);
            // Assert
            Assert.AreEqual(256, buffer.Length);
            Assert.AreEqual(3, ReadInt(buffer, OFFSET_VERSION));
            Assert.AreEqual(expectedPayload.Length, ReadInt(buffer, OFFSET_PAYLOAD_LENGTH));
            var actualPayload = new byte[expectedPayload.Length];
            Array.Copy(buffer, HEADER_SIZE, actualPayload, 0, actualPayload.Length);
            CollectionAssert.AreEqual(expectedPayload, actualPayload);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void T011_Serialize_NonPositiveVersion_Throws(int currentVersion)
        {
            // Arrange
            var serializer = new SaveSerializer<SaveTestData>(256);
            // Act
            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => serializer.Serialize(new SaveTestData(), currentVersion));
        }

        [Test]
        public void T012_Serialize_ExceedsCapacity_Throws()
        {
            // Arrange
            var data = new SaveTestData { name = "abc" };
            var payloadLength = Encoding.UTF8.GetByteCount(UnityEngine.JsonUtility.ToJson(data));
            var serializer = new SaveSerializer<SaveTestData>(HEADER_SIZE + payloadLength - 1);
            // Act
            // Assert
            Assert.Throws<InvalidOperationException>(() => serializer.Serialize(data, 1));
        }

        [Test]
        public void T013_Serialize_ExactlyFits_DoesNotThrow()
        {
            // Arrange
            var data = new SaveTestData { name = "abc" };
            var payloadLength = Encoding.UTF8.GetByteCount(UnityEngine.JsonUtility.ToJson(data));
            var serializer = new SaveSerializer<SaveTestData>(HEADER_SIZE + payloadLength);
            // Act
            var buffer = serializer.Serialize(data, 1);
            // Assert
            Assert.AreEqual(HEADER_SIZE + payloadLength, buffer.Length);
        }

        [Test]
        public void T020_Deserialize_SameVersion_RoundTrips()
        {
            // Arrange
            var serializer = new SaveSerializer<SaveTestData>(256);
            var buffer = serializer.Serialize(new SaveTestData { value = 7, name = "日本語" }, 2);
            // Act
            var result = serializer.Deserialize(buffer, 2);
            // Assert
            Assert.AreEqual(7, result.value);
            Assert.AreEqual("日本語", result.name);
        }

        [Test]
        public void T021_Deserialize_SameVersion_DoesNotCallMigrator()
        {
            // Arrange
            var migrator = new FakeMigrator();
            var serializer = new SaveSerializer<SaveTestData>(256, migrator);
            var buffer = serializer.Serialize(new SaveTestData(), 2);
            // Act
            serializer.Deserialize(buffer, 2);
            // Assert
            Assert.AreEqual(0, migrator.callCount);
        }

        [Test]
        public void T022_Deserialize_OldVersion_ReadsViaMigrator()
        {
            // Arrange
            var migrator = new FakeMigrator { resultJson = "{\"value\":42,\"name\":\"migrated\"}" };
            var serializer = new SaveSerializer<SaveTestData>(256, migrator);
            var oldData = new SaveTestData { value = 1, name = "old" };
            var buffer = serializer.Serialize(oldData, 1);
            // Act
            var result = serializer.Deserialize(buffer, 3);
            // Assert
            Assert.AreEqual(1, migrator.callCount);
            Assert.AreEqual(UnityEngine.JsonUtility.ToJson(oldData), migrator.receivedJson);
            Assert.AreEqual(1, migrator.receivedSaveDataVersion);
            Assert.AreEqual(3, migrator.receivedTargetVersion);
            Assert.AreEqual(42, result.value);
            Assert.AreEqual("migrated", result.name);
        }

        [Test]
        public void T023_Deserialize_OldVersionWithoutMigrator_Throws()
        {
            // Arrange
            var serializer = new SaveSerializer<SaveTestData>(256);
            var buffer = serializer.Serialize(new SaveTestData(), 1);
            // Act
            // Assert
            Assert.Throws<SaveMigrationException>(() => serializer.Deserialize(buffer, 2));
        }

        [Test]
        public void T024_Deserialize_NewerVersion_Throws()
        {
            // Arrange
            var serializer = new SaveSerializer<SaveTestData>(256);
            var buffer = serializer.Serialize(new SaveTestData(), 3);
            // Act
            // Assert
            Assert.Throws<UnsupportedSaveVersionException>(() => serializer.Deserialize(buffer, 2));
        }

        [Test]
        public void T025_Deserialize_BufferShorterThanHeader_Throws()
        {
            // Arrange
            var serializer = new SaveSerializer<SaveTestData>(256);
            var buffer = new byte[HEADER_SIZE - 1];
            // Act
            // Assert
            Assert.Throws<InvalidDataException>(() => serializer.Deserialize(buffer, 1));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void T026_Deserialize_NonPositiveSaveDataVersion_Throws(int saveDataVersion)
        {
            // Arrange
            var serializer = new SaveSerializer<SaveTestData>(256);
            var buffer = serializer.Serialize(new SaveTestData(), 1);
            WriteInt(buffer, OFFSET_VERSION, saveDataVersion);
            // Act
            // Assert
            Assert.Throws<InvalidDataException>(() => serializer.Deserialize(buffer, 1));
        }

        [TestCase(-1)]
        [TestCase(256 - HEADER_SIZE + 1)]
        public void T027_Deserialize_InvalidPayloadLength_Throws(int payloadLength)
        {
            // Arrange
            var serializer = new SaveSerializer<SaveTestData>(256);
            var buffer = serializer.Serialize(new SaveTestData(), 1);
            WriteInt(buffer, OFFSET_PAYLOAD_LENGTH, payloadLength);
            // Act
            // Assert
            Assert.Throws<InvalidDataException>(() => serializer.Deserialize(buffer, 1));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void T028_Deserialize_NonPositiveCurrentVersion_Throws(int currentVersion)
        {
            // Arrange
            var serializer = new SaveSerializer<SaveTestData>(256);
            var buffer = serializer.Serialize(new SaveTestData(), 1);
            // Act
            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => serializer.Deserialize(buffer, currentVersion));
        }

        [TestCase("{broken")]
        [TestCase(null)]
        public void T029_Deserialize_MigratedJsonInvalid_ThrowsSaveMigrationException(string migratedJson)
        {
            // Arrange
            var migrator = new FakeMigrator { resultJson = migratedJson };
            var serializer = new SaveSerializer<SaveTestData>(256, migrator);
            var buffer = serializer.Serialize(new SaveTestData(), 1);
            // Act
            // Assert
            Assert.Throws<SaveMigrationException>(() => serializer.Deserialize(buffer, 2));
        }
    }
}
