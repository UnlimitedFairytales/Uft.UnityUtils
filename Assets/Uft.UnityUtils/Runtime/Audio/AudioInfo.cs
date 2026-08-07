#nullable enable

using System;
using System.Collections.Generic;

namespace Uft.UnityUtils.Audio
{
    [Serializable]
    public class AudioInfo
    {
        // Static members ======================================================

        public static (float defaultClipVolume, int loopStart, int loopLength) GetValues(string name, Dictionary<string, AudioInfo> audioInfoDict)
        {
            if (audioInfoDict.TryGetValue(name, out var info)) return (info.defaultClipVolume, info.loopStart, info.loopLength);
            return (1.0f, -1, -1);
        }

        // Parameters ==========================================================

        public string name = "";
        public float defaultClipVolume = 1.0f;
        public int loopStart = -1;
        public int loopLength = -1;
    }
}
