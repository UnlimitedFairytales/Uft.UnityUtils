using NUnit.Framework;
using System;
using System.Collections.Generic;
using Uft.UnityUtils.Save;

namespace Uft.UnityUtils.Tests.Editor.Save
{
    internal class SaveMigrator_Test
    {
        [Test]
        public void C010_AcceptsMap()
        {
            // Arrange
            var map = new Dictionary<int, Func<string, (string json, int nextVersion)>>();
            // Act
            // Assert
            Assert.DoesNotThrow(() => _ = new SaveMigrator(map));
        }

        [Test]
        public void T010_Migrate_SameVersion_ReturnsJsonWithoutMigration()
        {
            // Arrange
            var called = false;
            var map = new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => { called = true; return (json, 2); },
            };
            var migrator = new SaveMigrator(map);
            // Act
            var result = migrator.Migrate("{\"a\":1}", 1, 1);
            // Assert
            Assert.AreEqual("{\"a\":1}", result);
            Assert.IsFalse(called);
        }

        [Test]
        public void T011_Migrate_OneStep_AppliesMigration()
        {
            // Arrange
            var map = new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => (json + "+v1", 2),
            };
            var migrator = new SaveMigrator(map);
            // Act
            var result = migrator.Migrate("j", 1, 2);
            // Assert
            Assert.AreEqual("j+v1", result);
        }

        [Test]
        public void T012_Migrate_MultipleSteps_AppliesInOrder()
        {
            // Arrange
            var map = new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => (json + "+v1", 2),
                [2] = json => (json + "+v2", 3),
            };
            var migrator = new SaveMigrator(map);
            // Act
            var result = migrator.Migrate("j", 1, 3);
            // Assert
            Assert.AreEqual("j+v1+v2", result);
        }

        [Test]
        public void T013_Migrate_SkipsVersions_Succeeds()
        {
            // Arrange
            var map = new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => (json + "+v1", 3),
            };
            var migrator = new SaveMigrator(map);
            // Act
            var result = migrator.Migrate("j", 1, 3);
            // Assert
            Assert.AreEqual("j+v1", result);
        }

        [Test]
        public void T014_Migrate_TargetLowerThanSaveData_Throws()
        {
            // Arrange
            var migrator = new SaveMigrator(new Dictionary<int, Func<string, (string json, int nextVersion)>>());
            // Act
            // Assert
            Assert.Throws<SaveMigrationException>(() => migrator.Migrate("j", 3, 2));
        }

        [Test]
        public void T015_Migrate_MapMissingForFirstStep_Throws()
        {
            // Arrange
            var migrator = new SaveMigrator(new Dictionary<int, Func<string, (string json, int nextVersion)>>());
            // Act
            // Assert
            Assert.Throws<SaveMigrationException>(() => migrator.Migrate("j", 1, 2));
        }

        [Test]
        public void T016_Migrate_MapMissingForMiddleStep_Throws()
        {
            // Arrange
            var map = new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => (json, 2),
            };
            var migrator = new SaveMigrator(map);
            // Act
            // Assert
            Assert.Throws<SaveMigrationException>(() => migrator.Migrate("j", 1, 3));
        }

        [TestCase(1)]
        [TestCase(0)]
        public void T017_Migrate_NextVersionDoesNotAdvance_Throws(int nextVersion)
        {
            // Arrange
            var map = new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => (json, nextVersion),
            };
            var migrator = new SaveMigrator(map);
            // Act
            // Assert
            Assert.Throws<SaveMigrationException>(() => migrator.Migrate("j", 1, 3));
        }

        [Test]
        public void T018_Migrate_NextVersionExceedsTarget_Throws()
        {
            // Arrange
            var map = new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => (json, 4),
            };
            var migrator = new SaveMigrator(map);
            // Act
            // Assert
            Assert.Throws<SaveMigrationException>(() => migrator.Migrate("j", 1, 3));
        }

        [Test]
        public void T019_Migrate_FunctionThrowsOtherException_WrapsAsInnerException()
        {
            // Arrange
            var original = new InvalidOperationException("boom");
            var map = new Dictionary<int, Func<string, (string json, int nextVersion)>>
            {
                [1] = json => throw original,
            };
            var migrator = new SaveMigrator(map);
            // Act
            var ex = Assert.Throws<SaveMigrationException>(() => migrator.Migrate("j", 1, 2));
            // Assert
            Assert.AreSame(original, ex.InnerException);
        }
    }
}
