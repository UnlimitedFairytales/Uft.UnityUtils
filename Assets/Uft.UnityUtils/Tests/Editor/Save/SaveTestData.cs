using System;

namespace Uft.UnityUtils.Tests.Editor.Save
{
    /// <summary><see cref="UnityEngine.JsonUtility"/>で往復できるテスト用セーブデータ</summary>
    [Serializable]
    internal class SaveTestData
    {
        public int value;
        public string name = "";
    }
}
