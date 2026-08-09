#nullable enable

using System;

namespace Uft.UnityUtils.Save
{
    public interface ISaveApi : IDisposable
    {
        void EnsureInitialized(string filePath, byte[] emptyData);
        byte[] ReadRaw(string filePath);
        void WriteRaw(string filePath, byte[] buffer);
        void MoveCorruptedFile(string filePath);
    }
}
