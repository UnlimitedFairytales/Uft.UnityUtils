using System;
using Uft.UnityUtils.Save;

namespace Uft.UnityUtils.Tests.Editor.Save
{
    /// <summary>メモリ上で読み書きする<see cref="ISaveApi"/>のテスト用の偽物</summary>
    internal class FakeSaveApi : ISaveApi
    {
        public byte[] data = null;
        public byte[] lastEmptyData = null;
        public string lastFilePath = null;
        public int writeCount = 0;
        public int moveCount = 0;

        public bool throwOnEnsureInitialized = false;
        public bool throwOnReadRaw = false;
        public bool throwOnWriteRaw = false;
        public bool throwOnMoveCorruptedFile = false;

        public void EnsureInitialized(string filePath, byte[] emptyData)
        {
            this.lastFilePath = filePath;
            this.lastEmptyData = emptyData;
            if (this.throwOnEnsureInitialized) throw new InvalidOperationException("ensure failed");
            this.data ??= (byte[])emptyData.Clone();
        }

        public byte[] ReadRaw(string filePath)
        {
            if (this.throwOnReadRaw) throw new InvalidOperationException("read failed");
            return (byte[])this.data.Clone();
        }

        public void WriteRaw(string filePath, byte[] buffer)
        {
            if (this.throwOnWriteRaw) throw new InvalidOperationException("write failed");
            this.data = (byte[])buffer.Clone();
            this.writeCount++;
        }

        public void MoveCorruptedFile(string filePath)
        {
            if (this.throwOnMoveCorruptedFile) throw new InvalidOperationException("move failed");
            this.moveCount++;
            this.data = null;
        }

        public void Dispose() { }
    }
}
