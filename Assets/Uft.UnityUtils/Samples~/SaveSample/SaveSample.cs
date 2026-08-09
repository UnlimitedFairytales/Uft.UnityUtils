using System;
using System.Collections.Generic;
using System.IO;
using Uft.UnityUtils.Save;
using UnityEngine;

namespace Uft.UnityUtils.Samples.SaveSample
{
    public class SaveSample : MonoBehaviour
    {
        static readonly DevLogWithTag DevLog = new("[" + nameof(SaveSample) + "]");

        void Start()
        {
            var path = Path.Combine(Application.persistentDataPath, SaveApiStandalone.EDITOR_SAVE_DATA_NAME);

            var saveSerializer = new SaveSerializer<SaveData>(4096); // 4K bytes
            var saveManager = new SaveManager<SaveData>(saveSerializer);

            // EnsureInitialized / Read
            saveManager.TryLoadOrCreate();
            DevLog.Log($"SaveData={saveManager.SaveDataCache}");

            // Update
            saveManager.SaveDataCache.stage++;
            if (saveManager.SaveDataCache.items.Contains("sword"))
            {
                saveManager.SaveDataCache.items.Add("potion");
            }
            else
            {
                saveManager.SaveDataCache.items.Add("sword");
            }

            // Write
            saveManager.TrySave();
            DevLog.Log($"SaveData={saveManager.SaveDataCache}");
        }
    }

    [Serializable]
    public class SaveData
    {
        public int stage;
        public List<string> items = new();

        public override string ToString() => $"{this.stage},{string.Join(',', this.items)}";
    }
}
