#nullable enable

using System;
using System.IO;
using UnityEngine;

namespace Uft.UnityUtils.Save
{
    public enum LoadResult
    {
        Success,
        /// <summary>初期化失敗（新規作成の失敗etc.）</summary>
        InitializeFailed,
        /// <summary>ファイル読込失敗（I/Oエラーetc.）</summary>
        ReadFailed,
        /// <summary>デシリアライズ失敗（破損ファイルetc.）</summary>
        CorruptedData,
        /// <summary>現在のアプリでは対応していないセーブバージョン</summary>
        UnsupportedVersion,
        /// <summary>旧バージョンからのMigration失敗</summary>
        MigrationFailed,
    }

    public class SaveManager<TSaveData> where TSaveData : new()
    {
        static readonly DevLogWithTag DevLog = new("[" + nameof(SaveManager<TSaveData>) + "]");

        readonly ISaveSerializer<TSaveData> _saveSerializer;
        readonly int _currentVersion;
        readonly string _filePath;
        readonly ISaveApi _saveApi;
        readonly byte[] _emptyRawData;

        TSaveData? _saveDataCache; public TSaveData? SaveDataCache => this._saveDataCache;

        public SaveManager(ISaveSerializer<TSaveData> saveSerializer, int currentVersion = 1, string? filePath = null, ISaveApi? saveApi = null)
        {
            this._saveSerializer = saveSerializer;
            this._currentVersion = currentVersion;
            this._filePath = filePath!;
            this._saveApi = saveApi!;
            this._emptyRawData = this._saveSerializer.Serialize(new TSaveData(), currentVersion);

#if UNITY_EDITOR_WIN || UNITY_EDITOR_OSX
            this._filePath ??= Path.Combine(Application.persistentDataPath, SaveApiStandalone.EDITOR_SAVE_DATA_NAME);
            this._saveApi ??= new SaveApiStandalone();
#elif UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX
            this._filePath ??= Path.Combine(Application.persistentDataPath, "SaveData.dat");
            this._saveApi ??= new SaveApiStandalone();
#elif UNITY_ANDROID
#error SaveApiAndroid is not implemented yet.
#elif UNITY_IOS
#error SaveApiIos is not implemented yet.
#else
#error Unsupported platform.
#endif
        }

        /// <summary>ファイル新規作成・読み込み・デシリアライズの各段階で例外が発生した場合、該当する<see cref="LoadResult"/>を返す。</summary>
        public LoadResult TryLoadOrCreate()
        {
            try
            {
                this._saveApi.EnsureInitialized(this._filePath, this._emptyRawData);
            }
            catch (Exception ex)
            {
                DevLog.LogException(ex);
                return LoadResult.InitializeFailed;
            }

            byte[] rawData;
            try
            {
                rawData = this._saveApi.ReadRaw(this._filePath);
            }
            catch (Exception ex)
            {
                DevLog.LogException(ex);
                return LoadResult.ReadFailed;
            }

            try
            {
                this._saveDataCache = this._saveSerializer.Deserialize(rawData, this._currentVersion);
                return LoadResult.Success;
            }
            catch (UnsupportedSaveVersionException ex)
            {
                DevLog.LogException(ex);
                return LoadResult.UnsupportedVersion;
            }
            catch (SaveMigrationException ex)
            {
                DevLog.LogException(ex);
                return LoadResult.MigrationFailed;
            }
            catch (Exception ex)
            {
                DevLog.LogException(ex);
                return LoadResult.CorruptedData;
            }
        }

        /// <summary>既存のセーブファイルを破損ファイルとして退避する。</summary>
        /// <remarks>
        /// <see cref="ISaveApi.MoveCorruptedFile"/>に委譲。<br/>
        /// 退避後にTryLoadOrCreate()を呼び直すと、ファイルが存在しないため新規データとして再作成される。
        /// </remarks>
        public bool TryBackupCorruptedFile()
        {
            try
            {
                this._saveApi.MoveCorruptedFile(this._filePath);
                return true;
            }
            catch (Exception ex)
            {
                DevLog.LogException(ex);
                return false;
            }
        }

        public bool TrySave()
        {
            if (this._saveDataCache == null)
            {
                if (this.TryLoadOrCreate() != LoadResult.Success) return false;
            }
            if (this._saveDataCache == null) return false;

            try
            {
                var rawData = this._saveSerializer.Serialize(this._saveDataCache, this._currentVersion);
                this._saveApi.WriteRaw(this._filePath, rawData);
                return true;
            }
            catch (Exception ex)
            {
                DevLog.LogException(ex);
                return false;
            }
        }
    }
}
