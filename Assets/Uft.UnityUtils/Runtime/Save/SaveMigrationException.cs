#nullable enable

using System;

namespace Uft.UnityUtils.Save
{
    public class SaveMigrationException : Exception
    {
        public SaveMigrationException(string message) : base(message) { }
        public SaveMigrationException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
