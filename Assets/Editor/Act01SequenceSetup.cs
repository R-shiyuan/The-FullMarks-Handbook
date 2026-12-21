using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using University.Act01;

namespace University.EditorTools
{
    internal static class Act01SequenceSetup
    {
        const string BindMenu = Act01Setup.Menu + "修复演出引用";
        const string ProjectionMenu = Act01Setup.Menu + "修复投影与阴影";
        const string ProfilePath = "Assets/Settings/Act01TransitionProfile.asset";
        const string MaterialPath = "Assets/Art/Materials/M_Screen_Surface.mat";

        [MenuItem(BindMenu, true)]
        static bool ValidateBind() => Act01Setup.CanEdit();

        [MenuItem(BindMenu, false, 30)]
        static void Bind() => Act01Setup.Edit("修复演出引用", () =>
        {
            var camera = Act01Setup.Require<Camera>("Main Camera");
            var look = Act01Setup.Require<FirstPersonLook>("PlayerRig");
            var screen = Act01Setup.Require<Renderer>("Screen_Surface");
            var curtain = Act01Setup.Require<Renderer>("Curtain_Main");
            var lights = Act01Setup.Require<Transform>("Lighting").GetComponentsInChildren<Light>(true);
            if (lights.Length == 0) throw new InvalidOperationException("请先补齐舞台灯。");

            var post = Act01Setup.Find("Post_Volume") ?? Act01Setup.Create("Post_Volume");
            var volume = post.GetComponent<Volume>() ?? Undo.AddComponent<Volume>(post);
            if (volume.sharedProfile == null)
            {
                var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
                if (profile == null) throw new InvalidOperationException($"未找到 {ProfilePath}。");
                Undo.RecordObject(volume, "恢复礼堂后期");
                volume.isGlobal = true;
                volume.weight = 0;
                volume.sharedProfile = profile;
            }

            var go = Act01Setup.Find("VisionSequence") ?? Act01Setup.Create("VisionSequence");
            var sequence = go.GetComponent<Act01VisionSequence>() ?? Undo.AddComponent<Act01VisionSequence>(go);
            Undo.RecordObject(sequence, "连接演出组件");
            sequence.StageLights = lights;
            sequence.PostVolume = volume;
            sequence.ScreenRenderer = screen;
            sequence.Lectern = Act01Setup.Require<Renderer>("Podium_Extracted");
            sequence.StageCurtain = curtain;
            sequence.MainCam = camera;
            sequence.FpsLook = look;
            if (!go.TryGetComponent<Act01Director>(out _)) Undo.AddComponent<Act01Director>(go);
        });

        [MenuItem(ProjectionMenu, true)]
        static bool ValidateProjection() => Act01Setup.CanEdit();

        [MenuItem(ProjectionMenu, false, 40)]
        static void RepairProjection() => Act01Setup.Edit("修复投影与阴影", () =>
        {
            var screen = Act01Setup.Require<Renderer>("Screen_Surface");
            var curtain = Act01Setup.Require<Renderer>("Curtain_Main");
            var lighting = Act01Setup.Require<Transform>("Lighting");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) throw new InvalidOperationException($"未找到 {MaterialPath}。");

            // 只修复礼堂实例，保留项目共享材质的美术参数。
            foreach (var item in new[] { screen, curtain })
            {
                Undo.RecordObject(item, "修复投影幕");
                item.shadowCastingMode = ShadowCastingMode.Off;
                if (item == screen) item.sharedMaterial = material;
                if (PrefabUtility.IsPartOfPrefabInstance(item))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }

            // 避免转头时移出视锥的物体突然停止投影。
            foreach (var light in lighting.GetComponentsInChildren<Light>(true))
            {
                if (!light.useViewFrustumForShadowCasterCull) continue;
                Undo.RecordObject(light, "修复灯光阴影");
                light.useViewFrustumForShadowCasterCull = false;
            }
        });
    }
}
