#nullable enable

using System;
using System.Collections.Generic;

namespace Uft.UnityUtils.Save
{
    public class SaveMigrator : ISaveMigrator
    {
        readonly Dictionary<int, Func<string, (string json, int nextVersion)>> _migrationMap;

        public SaveMigrator(Dictionary<int, Func<string, (string json, int nextVersion)>> migrationMap)
        {
            this._migrationMap = migrationMap;
        }

        public string Migrate(string json, int saveDataVersion, int targetVersion)
        {
            var v = 0;
            var lastVersion = 0;
            try
            {
                if (targetVersion < saveDataVersion)
                    throw new SaveMigrationException($"target < saveData: (target={targetVersion}, saveData={saveDataVersion})");
                v = saveDataVersion;
                while (v < targetVersion)
                {
                    lastVersion = v;
                    if (!this._migrationMap.TryGetValue(v, out var migration))
                        throw new SaveMigrationException($"Map is not found: (from={lastVersion})");
                    (json, v) = migration(json);
                    if (v <= lastVersion || targetVersion < v)
                        throw new SaveMigrationException($"Invalid toVersion: (from={lastVersion}, to={v}, target={targetVersion})");
                }
                return json;
            }
            catch (SaveMigrationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new SaveMigrationException($"Unknown: target={targetVersion}, saveDataVersion={saveDataVersion}, from={lastVersion}, to={v}", ex);
            }
        }
    }
}
