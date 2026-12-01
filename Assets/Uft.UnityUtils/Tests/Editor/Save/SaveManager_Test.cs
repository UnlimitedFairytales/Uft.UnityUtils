using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Uft.UnityUtils.Save;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uft.UnityUtils.Tests.Editor.Save
{
    internal class SaveManager_Test
    {
        const string FILE_PATH = "test_save.dat";
        const int FIXED_SIZE = 256;

        static SaveManager<SaveTestData> CreateManager(
            FakeSaveApi api, int currentVersion = 1, ISaveMigrator migrator = null)
        {
            var serializer = new SaveSerializer<SaveTestData>(FIXED_SIZE, migrator);
            return new SaveManager<SaveTestData>(serializer, currentVersion, FILE_PATH, api);
        }

        static byte[] Serialize(SaveTestData data, int version)
            => new SaveSerializer<SaveTestData>(FIXED_SIZE).Serialize(data, version);

        /// <summary>SaveManagerが失敗時に出す例外ログを、テスト失敗にしないよう期待する</summary>
        static void ExpectExceptionLog(string messagePart)
            => LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(messagePart)));

        [Test]
        public void C010_PassesSerializedEmptyDataToApi()
        {
            // Arrange
            var api = new FakeSaveApi();
            var manager = CreateManager(api, 2);
            // Act
            manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(FILE_PATH, api.lastFilePath);
            CollectionAssert.AreEqual(Serialize(new SaveTestData(), 2), api.lastEmptyData);
        }

        [Test]
        public void C011_NonPositiveCurrentVersion_Throws()
        {
            // Arrange
            var api = new FakeSaveApi();
            // Act
            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateManager(api, 0));
        }

        [Test]
        public void T010_TryLoadOrCreate_NewFile_InitializesWithEmptyData()
        {
            // Arrange
            var api = new FakeSaveApi();
            var manager = CreateManager(api);
            // Act
            var result = manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(LoadResult.Success, result);
            Assert.IsNotNull(manager.SaveDataCache);
            Assert.AreEqual(0, manager.SaveDataCache.value);
            Assert.AreEqual("", manager.SaveDataCache.name);
        }

        [Test]
        public void T011_TryLoadOrCreate_ExistingFile_LoadsData()
        {
            // Arrange
            var api = new FakeSaveApi { data = Serialize(new SaveTestData { value = 5, name = "x" }, 1) };
            var manager = CreateManager(api);
            // Act
            var result = manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(LoadResult.Success, result);
            Assert.AreEqual(5, manager.SaveDataCache.value);
            Assert.AreEqual("x", manager.SaveDataCache.name);
        }

        [Test]
        public void T012_TryLoadOrCreate_EnsureInitializedThrows_ReturnsInitializeFailed()
        {
            // Arrange
            var api = new FakeSaveApi { throwOnEnsureInitialized = true };
            var manager = CreateManager(api);
            ExpectExceptionLog("ensure failed");
            // Act
            var result = manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(LoadResult.InitializeFailed, result);
            Assert.IsNull(manager.SaveDataCache);
        }

        [Test]
        public void T013_TryLoadOrCreate_ReadRawThrows_ReturnsReadFailed()
        {
            // Arrange
            var api = new FakeSaveApi { throwOnReadRaw = true };
            var manager = CreateManager(api);
            ExpectExceptionLog("read failed");
            // Act
            var result = manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(LoadResult.ReadFailed, result);
            Assert.IsNull(manager.SaveDataCache);
        }

        [Test]
        public void T014_TryLoadOrCreate_NewerVersion_ReturnsUnsupportedVersion()
        {
            // Arrange
            var api = new FakeSaveApi { data = Serialize(new SaveTestData(), 2) };
            var manager = CreateManager(api, 1);
            ExpectExceptionLog("App is old");
            // Act
            var result = manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(LoadResult.UnsupportedVersion, result);
            Assert.IsNull(manager.SaveDataCache);
        }

        [Test]
        public void T015_TryLoadOrCreate_MigrationFails_ReturnsMigrationFailed()
        {
            // Arrange
            var api = new FakeSaveApi { data = Serialize(new SaveTestData(), 1) };
            var migrator = new SaveMigrator(new Dictionary<int, Func<string, (string json, int nextVersion)>>());
            var manager = CreateManager(api, 2, migrator);
            ExpectExceptionLog("Map is not found");
            // Act
            var result = manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(LoadResult.MigrationFailed, result);
            Assert.IsNull(manager.SaveDataCache);
        }

        [Test]
        public void T016_TryLoadOrCreate_OldVersionWithMigrator_ReturnsSuccess()
        {
            // Arrange
            var api = new FakeSaveApi { data = Serialize(new SaveTestData { value = 1 }, 1) };
            var migrator = new SaveMigrator(new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => ("{\"value\":9,\"name\":\"m\"}", 2),
            });
            var manager = CreateManager(api, 2, migrator);
            // Act
            var result = manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(LoadResult.Success, result);
            Assert.AreEqual(9, manager.SaveDataCache.value);
        }

        [Test]
        public void T017_TryLoadOrCreate_CorruptedData_ReturnsCorruptedData()
        {
            // Arrange
            var api = new FakeSaveApi { data = new byte[FIXED_SIZE] };
            var manager = CreateManager(api);
            ExpectExceptionLog("Invalid save version");
            // Act
            var result = manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(LoadResult.CorruptedData, result);
            Assert.IsNull(manager.SaveDataCache);
        }

        [Test]
        public void T019_TryLoadOrCreate_MigratedJsonInvalid_ReturnsMigrationFailed()
        {
            // Arrange
            var api = new FakeSaveApi { data = Serialize(new SaveTestData(), 1) };
            var migrator = new SaveMigrator(new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => ("{broken", 2),
            });
            var manager = CreateManager(api, 2, migrator);
            ExpectExceptionLog("ArgumentException"); // innerExceptionの型名が出る
            // Act
            var result = manager.TryLoadOrCreate();
            // Assert
            Assert.AreEqual(LoadResult.MigrationFailed, result);
            Assert.IsNull(manager.SaveDataCache);
        }

        [Test]
        public void T020_TryBackupCorruptedFile_Succeeds_ReturnsTrue()
        {
            // Arrange
            var api = new FakeSaveApi();
            var manager = CreateManager(api);
            // Act
            var result = manager.TryBackupCorruptedFile();
            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(1, api.moveCount);
        }

        [Test]
        public void T021_TryBackupCorruptedFile_MoveThrows_ReturnsFalse()
        {
            // Arrange
            var api = new FakeSaveApi { throwOnMoveCorruptedFile = true };
            var manager = CreateManager(api);
            ExpectExceptionLog("move failed");
            // Act
            var result = manager.TryBackupCorruptedFile();
            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public void T030_TrySave_WritesCache_ReloadsSameData()
        {
            // Arrange
            var api = new FakeSaveApi();
            var manager = CreateManager(api);
            manager.TryLoadOrCreate();
            manager.SaveDataCache.value = 11;
            manager.SaveDataCache.name = "saved";
            // Act
            var result = manager.TrySave();
            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(1, api.writeCount);
            var reloaded = CreateManager(api);
            Assert.AreEqual(LoadResult.Success, reloaded.TryLoadOrCreate());
            Assert.AreEqual(11, reloaded.SaveDataCache.value);
            Assert.AreEqual("saved", reloaded.SaveDataCache.name);
        }

        [Test]
        public void T031_TrySave_CacheNotLoaded_LoadsFirst()
        {
            // Arrange
            var api = new FakeSaveApi { data = Serialize(new SaveTestData { value = 3, name = "n" }, 1) };
            var manager = CreateManager(api);
            // Act
            var result = manager.TrySave();
            // Assert
            Assert.IsTrue(result);
            Assert.IsNotNull(manager.SaveDataCache);
            Assert.AreEqual(3, manager.SaveDataCache.value);
            CollectionAssert.AreEqual(Serialize(new SaveTestData { value = 3, name = "n" }, 1), api.data);
        }

        [Test]
        public void T032_TrySave_WriteRawThrows_ReturnsFalse()
        {
            // Arrange
            var api = new FakeSaveApi();
            var manager = CreateManager(api);
            manager.TryLoadOrCreate();
            api.throwOnWriteRaw = true;
            ExpectExceptionLog("write failed");
            // Act
            var result = manager.TrySave();
            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public void T033_TrySave_CacheNotLoadedAndLoadFails_ReturnsFalseWithoutWriting()
        {
            // Arrange
            var api = new FakeSaveApi { throwOnEnsureInitialized = true };
            var manager = CreateManager(api);
            ExpectExceptionLog("ensure failed");
            // Act
            var result = manager.TrySave();
            // Assert
            Assert.IsFalse(result);
            Assert.AreEqual(0, api.writeCount);
        }
    }
}
