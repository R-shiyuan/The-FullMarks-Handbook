using System;
using System.IO;
using UnityEngine;

namespace University
{
    // 存档保存剧情节点。多个学年可以进入同一个 Campus 场景。
    public enum StoryNode { OpeningGraduation = 0, FreshmanArrival = 100 }

    [Serializable]
    internal sealed class GameSave
    {
        public int version;
        public StoryNode node;
    }

    internal sealed class CheckpointStore
    {
        const int Version = 1;
        readonly string _file;
        bool _readOnly;

        internal CheckpointStore(string file) => _file = file;

        internal StoryNode Read()
        {
            if (!File.Exists(_file)) return StoryNode.OpeningGraduation;
            try
            {
                var data = JsonUtility.FromJson<GameSave>(File.ReadAllText(_file));
                if (data != null && data.version == Version && data.node == StoryNode.FreshmanArrival)
                    return data.node;

                Protect("版本或剧情节点无法识别");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Protect(e.Message);
            }
            return StoryNode.OpeningGraduation;
        }

        void Protect(string reason)
        {
            _readOnly = true;
            Debug.LogWarning($"读档失败，本次从礼堂开始并保留原存档。{reason}（{_file}）");
        }

        internal void SaveArrival()
        {
            if (_readOnly) return;
            try
            {
                var data = new GameSave { version = Version, node = StoryNode.FreshmanArrival };
                string temp = _file + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(_file)) File.Replace(temp, _file, null);
                else File.Move(temp, _file);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                Debug.LogWarning($"已进入校园，但未能保存进度。{e.Message}");
            }
        }
    }
}
