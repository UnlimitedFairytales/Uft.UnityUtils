#nullable enable

namespace Uft.UnityUtils.Save
{
    public interface ISaveSerializer<TSaveData>
    {
        byte[] Serialize(TSaveData data);
        TSaveData Deserialize(byte[] buffer);
    }
}
