#nullable enable

using System;

namespace Uft.UnityUtils.Save
{
    public class UnsupportedSaveVersionException : Exception
    {
        public UnsupportedSaveVersionException(string message) : base(message) { }
    }
}
