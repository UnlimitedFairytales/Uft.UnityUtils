#nullable enable

using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Uft.UnityUtils.Save
{
    /// <summary><see cref="JsonUtility"/> 経由シリアライザ</summary>
    /// <remarks>
    /// 1. 速度が気になる場合は、MemoryPack や MessagePack の導入を検討してください<br/>
    /// 2. <see cref="JsonUtility"/> は、<see cref="System.Collections.Generic.Dictionary{TKey, TValue}"/> をシリアライズできません<br/>
    /// 3. <see cref="JsonUtility"/> は、プロパティ をシリアライズできません
    /// </remarks>
    public class SaveSerializer<TSaveData> : ISaveSerializer<TSaveData>
    {
        const int DEFAULT_FIXED_SIZE_BYTE = 131072; // 128KiB

        // version(4byte), payload.Length(4byte), reserved(4byte) * 2
        const int HEADER_SIZE = SIZE_HEADER_VERSION + SIZE_HEADER_PAYLOAD_LENGTH + sizeof(int) * 2;
        const int SIZE_HEADER_VERSION = sizeof(int);
        const int SIZE_HEADER_PAYLOAD_LENGTH = sizeof(int);
        const int OFFSET_HEADER_VERSION = 0;
        const int OFFSET_HEADER_PAYLOAD_LENGTH = OFFSET_HEADER_VERSION + SIZE_HEADER_VERSION;

        readonly ISaveMigrator? _migrator;
        readonly int _fixedSize;

        /// <param name="fixedSize">出力するbyte[]の固定長(予約領域サイズ)</param>
        public SaveSerializer(int fixedSize = DEFAULT_FIXED_SIZE_BYTE, ISaveMigrator? migrator = null)
        {
            if (fixedSize < HEADER_SIZE)
            {
                throw new ArgumentOutOfRangeException(nameof(fixedSize), $"{HEADER_SIZE} <= fixedSize required.");
            }
            this._fixedSize = fixedSize;
            this._migrator = migrator;
        }

        public byte[] Serialize(TSaveData data, int currentVersion)
        {
            if (currentVersion <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(currentVersion), $"currentVersion={currentVersion}");
            }

            var json = JsonUtility.ToJson(data);
            var payload = Encoding.UTF8.GetBytes(json);
            if (payload.Length + HEADER_SIZE > this._fixedSize)
            {
                throw new InvalidOperationException(
                    $"Serialized data exceeds fixed size: (fixedSize={this._fixedSize}, actual={payload.Length + HEADER_SIZE})");
            }

            // NOTE: 先頭 へ header情報(version, payloadLength, 未使用8byte)を書き込んでから、続けてpayloadを書き込む
            var buffer = new byte[this._fixedSize];
            BitConverter.GetBytes(currentVersion).CopyTo(buffer, OFFSET_HEADER_VERSION);
            BitConverter.GetBytes(payload.Length).CopyTo(buffer, OFFSET_HEADER_PAYLOAD_LENGTH);
            payload.CopyTo(buffer, HEADER_SIZE);

            return buffer;
        }

        public TSaveData Deserialize(byte[] buffer, int currentVersion)
        {
            if (buffer.Length < HEADER_SIZE)
            {
                throw new InvalidDataException(
                    $"Save data is too short: (Length={buffer.Length}, Required={HEADER_SIZE})");
            }
            if (currentVersion <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(currentVersion), $"currentVersion={currentVersion}");
            }
            var saveDataVersion = BitConverter.ToInt32(buffer, OFFSET_HEADER_VERSION);
            if (saveDataVersion <= 0)
            {
                throw new InvalidDataException(
                    $"Invalid save version: (current={currentVersion}, saveData={saveDataVersion})");
            }
            if (currentVersion < saveDataVersion)
            {
                throw new UnsupportedSaveVersionException(
                    $"App is old: (current={currentVersion}, saveData={saveDataVersion})");
            }
            var payloadLength = BitConverter.ToInt32(buffer, OFFSET_HEADER_PAYLOAD_LENGTH);
            if (payloadLength < 0 || buffer.Length - HEADER_SIZE < payloadLength)
            {
                throw new InvalidDataException(
                    $"Invalid payload length: (bufferLength={buffer.Length}, headerSize={HEADER_SIZE}, payloadLength={payloadLength})");
            }

            var json = Encoding.UTF8.GetString(buffer, HEADER_SIZE, payloadLength);
            if (currentVersion != saveDataVersion)
            {
                if (this._migrator == null)
                    throw new SaveMigrationException($"Migration required but migrator is not configured: (saveData={saveDataVersion}, current={currentVersion})");
                json = this._migrator.Migrate(json, saveDataVersion, currentVersion);
                TSaveData migrated;
                try
                {
                    migrated = JsonUtility.FromJson<TSaveData>(json);
                }
                catch (Exception ex)
                {
                    throw new SaveMigrationException(
                        $"Migrated json is invalid: (saveData={saveDataVersion}, current={currentVersion})", ex);
                }
                if (migrated == null)
                    throw new SaveMigrationException(
                        $"Migrated save data is null: (saveData={saveDataVersion}, current={currentVersion})");
                return migrated;
            }
            var data = JsonUtility.FromJson<TSaveData>(json);
            return data == null ? throw new InvalidDataException("Deserialized save data is null.") : data;
        }
    }
}
