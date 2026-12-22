using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using University.Characters;

namespace University.EditorTools
{
    /// <summary>Creates the initial reusable Student assets without overwriting existing GUIDs.</summary>
    internal static class StudentAnimationAssets
    {
        const string Root = "Assets/Art/Characters/Student";
        const string Clips = Root + "/Animations";
        const string Prefabs = "Assets/Prefabs/Characters";
        const string SideController = Root + "/Student.controller";
        const string TopController = Root + "/StudentTopDown.controller";
        const string MaterialPath = Root + "/StudentUnlit.mat";

        [MenuItem("Tools/角色动画/创建公共学生动画资源（仅首次）")]
        static void BuildMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请在Edit Mode创建公共资源。");
            Build();
        }

        internal static void Build()
        {
            foreach (string path in new[] { SideController, TopController, MaterialPath,
                         Prefabs + "/Student.prefab", Prefabs + "/StudentTopDown.prefab" })
                if (File.Exists(path)) throw new InvalidOperationException("已有资源，不覆盖：" + path);
            if (Directory.Exists(Clips) && Directory.EnumerateFiles(Clips, "*.anim").Any())
                throw new InvalidOperationException("动画目录已有文件，不覆盖。");
            Directory.CreateDirectory(Clips);
            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string path in Directory.GetFiles(Root + "/Sprites", "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                var textureSettings = new TextureImporterSettings();
                importer.ReadTextureSettings(textureSettings);
                textureSettings.spriteMeshType = SpriteMeshType.FullRect;
                textureSettings.spriteAlignment = (int)SpriteAlignment.Custom;
                textureSettings.spritePivot = Path.GetFileName(path).StartsWith("TopDown_", StringComparison.Ordinal)
                    ? new Vector2(.5f, .5f) : new Vector2(.5f, 16f / 448f);
                importer.SetTextureSettings(textureSettings);
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 512;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            // Source sheets are retained for re-extraction, never used by the runtime Prefabs.
            foreach (string path in Directory.GetFiles(Root + "/Sources", "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }
            var side = AnimatorController.CreateAnimatorControllerAtPath(SideController);
            foreach (string direction in new[] { "Front", "Back", "Left" })
            {
                AddState(side, direction + "_Idle", 1, direction + "_Walk", new[] { 0 });
                AddState(side, direction + "_Walk", 8, direction + "_Walk", new[] { 1, 0, 2, 0 });
                AddState(side, direction + "_Run", 10, direction + "_Run", new[] { 0, 1 });
            }
            var top = AnimatorController.CreateAnimatorControllerAtPath(TopController);
            AddState(top, "TopDown_Idle", 1, "TopDown_Walk", new[] { 0 });
            AddState(top, "TopDown_Walk", 8, "TopDown_Walk", new[] { 1, 0, 2, 0 });
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (!shader) shader = Shader.Find("Sprites/Default");
            if (!shader) throw new InvalidOperationException("No unlit sprite shader available.");
            var material = new Material(shader) { name = "StudentUnlit" };
            AssetDatabase.CreateAsset(material, MaterialPath);
            MakePrefab("Student", side, material, false);
            MakePrefab("StudentTopDown", top, material, true);
            AssetDatabase.SaveAssets();
            Verify();
        }

        static Sprite Frame(string prefix, int frame)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/" + prefix + "_" + frame + ".png");
            if (!sprite) throw new InvalidOperationException("Missing frame " + prefix + "_" + frame);
            return sprite;
        }

        static void AddState(AnimatorController controller, string name, float fps, string prefix, int[] frames)
        {
            var clip = new AnimationClip { name = name, frameRate = fps };
            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = Frame(prefix, frames[i]) };
            // Sprite curves already hold the final pose for one frame; a closing key adds an extra beat.
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.startTime = 0f;
            settings.stopTime = frames.Length / fps;
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, Clips + "/" + name + ".anim");
            var machine = controller.layers[0].stateMachine;
            var state = machine.AddState(name);
            state.motion = clip;
            state.writeDefaultValues = false;
            if (name.EndsWith("Idle", StringComparison.Ordinal) && machine.states.Length == 1)
                machine.defaultState = state;
        }

        static void MakePrefab(string name, AnimatorController controller, Material material, bool topDown)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var go = new GameObject(name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.SetActive(false);
            try
            {
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = Frame(topDown ? "TopDown_Walk" : "Front_Walk", 0);
                renderer.sharedMaterial = material;
                var animator = go.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var player = go.AddComponent<StudentAnimationPlayer>();
                var serialized = new SerializedObject(player);
                serialized.FindProperty("topDown").boolValue = topDown;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                go.SetActive(true);
                PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "/" + name + ".prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [MenuItem("Tools/角色动画/自检公共学生动画")]
        internal static void Verify()
        {
            int sampled = 0;
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var go = new GameObject("StudentAnimationAssetCheck", typeof(SpriteRenderer), typeof(Animator));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                string[] clipPaths = Directory.GetFiles(Clips, "*.anim");
                if (clipPaths.Length != 11) throw new InvalidOperationException("Expected 11 clips, got " + clipPaths.Length);
                foreach (string path in clipPaths)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                    if (bindings.Length != 1 || bindings[0].type != typeof(SpriteRenderer) || bindings[0].path != "")
                        throw new InvalidOperationException("Unexpected binding " + path);
                    var keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
                    if (!AnimationUtility.GetAnimationClipSettings(clip).loopTime || keys.Length < 1 || clip.length <= 0)
                        throw new InvalidOperationException("Invalid loop duration " + path);
                    float expectedLength = keys.Length / clip.frameRate;
                    if (Mathf.Abs(clip.length - expectedLength) > .0001f)
                        throw new InvalidOperationException("Uneven loop duration " + path);
                    for (int i = 0; i < keys.Length; i++)
                        if (Mathf.Abs(keys[i].time - i / clip.frameRate) > .0001f)
                            throw new InvalidOperationException("Uneven frame interval " + path);
                    foreach (var key in keys)
                    {
                        if (!(key.value is Sprite sprite)) throw new InvalidOperationException("Missing sprite " + path);
                        if (sprite.rect.size != new Vector2(448, 448) || Mathf.Abs(sprite.pixelsPerUnit - 100f) > .001f)
                            throw new InvalidOperationException("Inconsistent canvas " + path);
                        var expected = sprite.name.StartsWith("TopDown_", StringComparison.Ordinal)
                            ? new Vector2(224, 224) : new Vector2(224, 16);
                        if (Vector2.Distance(sprite.pivot, expected) > .01f)
                            throw new InvalidOperationException("Inconsistent anchor " + path);
                        clip.SampleAnimation(go, key.time + .001f);
                        if (go.GetComponent<SpriteRenderer>().sprite != sprite)
                            throw new InvalidOperationException("Sample mismatch " + path + " at " + key.time);
                        sampled++;
                    }
                }
                foreach (string path in new[] { Prefabs + "/Student.prefab", Prefabs + "/StudentTopDown.prefab" })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!prefab || !prefab.GetComponent<StudentAnimationPlayer>() ||
                        !prefab.GetComponent<Animator>().runtimeAnimatorController ||
                        !prefab.GetComponent<SpriteRenderer>().sharedMaterial)
                        throw new InvalidOperationException("Incomplete prefab " + path);
                    if (AssetDatabase.GetDependencies(path, true).Any(p => p.Contains("/Exam/")))
                        throw new InvalidOperationException("Exam dependency " + path);
                }
                Debug.Log("[角色动画] 自检通过：11个循环动画、" + sampled + "个采样关键帧，统一尺寸与锚点，2个独立Prefab，无考试关依赖。");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
