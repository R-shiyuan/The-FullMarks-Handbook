using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using University.Act01;

namespace University
{
    [DisallowMultipleComponent, RequireComponent(typeof(ChapterTransition))]
    public sealed class GameFlow : MonoBehaviour
    {
        const string Boot = "Assets/Scenes/Bootstrap.unity";
        const string Ceremony = "Assets/Scenes/Act01_Ceremony.unity";
        const string Campus = "Assets/Scenes/Campus.unity";
        public StoryNode CurrentNode { get; private set; }
        public bool IsTransitioning { get; private set; }
        public bool IsCampusPreview { get; private set; }

        ChapterTransition _transition;
        CheckpointStore _save;
        Act01Director _director;

        void Awake()
        {
            IsCampusPreview = Application.isEditor && SceneManager.GetActiveScene().path == Campus;
            DontDestroyOnLoad(gameObject);
            _transition = GetComponent<ChapterTransition>();
        }

        IEnumerator Start()
        {
            string entry = SceneManager.GetActiveScene().path;
            if (entry == Boot)
            {
#if UNITY_EDITOR
                string path = Path.Combine(Application.dataPath, "../Library/University-Checkpoint.json");
#else
                string path = Path.Combine(Application.persistentDataPath, "checkpoint.json");
#endif
                _save = new CheckpointStore(path);
                CurrentNode = _save.Read();
                if (CurrentNode == StoryNode.FreshmanArrival)
                {
                    yield return EnterCampus(false);
                    yield break;
                }
                var load = Load(Ceremony);
                if (load == null) yield break;
                yield return load;
            }
            else if (entry == Campus)
            {
                CurrentNode = StoryNode.FreshmanArrival;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                yield break;
            }

            _director = FindAnyObjectByType<Act01Director>();
            if (!_director)
            {
                _transition.ShowError("无法开始毕业典礼，请检查礼堂的演出组件。");
                yield break;
            }
            _director.Finished += OnCeremonyFinished;
        }

        void OnCeremonyFinished()
        {
            _director.Finished -= OnCeremonyFinished;
            if (!IsTransitioning) StartCoroutine(EnterCampus(true));
        }

        IEnumerator EnterCampus(bool firstArrival)
        {
            IsTransitioning = true;
            _transition.Cover();
            var load = Load(Campus);
            if (load == null) yield break;

            // 提前读取校园，等标题落幕才激活场景。完整黑幕始终在旧场景之上。
            if (firstArrival)
            {
                load.allowSceneActivation = false;
                try { yield return _transition.FreshmanTitle(); }
                finally { load.allowSceneActivation = true; }
            }
            yield return load;
            CurrentNode = StoryNode.FreshmanArrival;
            yield return _transition.Reveal();
            IsTransitioning = false;
            if (firstArrival) _save?.SaveArrival();
        }

        AsyncOperation Load(string path)
        {
            if (Application.CanStreamedLevelBeLoaded(path))
                return SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);

            Debug.LogError($"场景未加入构建列表：{path}", this);
            _transition.ShowError("暂时无法进入下一幕，请检查场景配置。");
            return null;
        }

        void OnDestroy()
        {
            if (_director) _director.Finished -= OnCeremonyFinished;
        }

#if UNITY_EDITOR
        // 直接 Play 礼堂、校园或使用分段预览时，复用正式转场，但不读写进度。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void PreparePreview()
        {
            string scene = SceneManager.GetActiveScene().path;
            if ((scene != Ceremony && scene != Campus) || FindAnyObjectByType<GameFlow>()) return;
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameFlow>("Assets/Prefabs/GameFlow.prefab");
            if (prefab) Instantiate(prefab);
            else Debug.LogError("预览缺少 GameFlow.prefab。");
        }
#endif
    }
}
