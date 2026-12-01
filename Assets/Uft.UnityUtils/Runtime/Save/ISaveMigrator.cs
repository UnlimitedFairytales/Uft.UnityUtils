#nullable enable

namespace Uft.UnityUtils.Save
{
    public interface ISaveMigrator
    {
        string Migrate(string json, int saveDataVersion, int targetVersion);
    }
}
