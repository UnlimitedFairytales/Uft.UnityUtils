#nullable enable

namespace Uft.UnityUtils.Save
{
    public interface ISaveSerializer<TSaveData>
    {
        byte[] Serialize(TSaveData data, int currentVersion);
        TSaveData Deserialize(byte[] buffer, int currentVersion);
    }
}
