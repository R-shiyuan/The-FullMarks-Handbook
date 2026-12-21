using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using University.Act01;

namespace University.EditorTools
{
    // 维护命令只操作当前礼堂，不能在播放、切换播放状态或编辑 Prefab 时运行。
    internal static class Act01Setup
    {
        internal const string Menu = "Tools/Act01/场景维护/";
        const string ScenePath = "Assets/Scenes/Act01_Ceremony.unity";
        const string RepairMenu = Menu + "补齐舞台灯与玩家视角";

        internal static bool CanEdit() =>
            !EditorApplication.isPlayingOrWillChangePlaymode &&
            PrefabStageUtility.GetCurrentPrefabStage() == null &&
            SceneManager.GetActiveScene().path == ScenePath;

        // 所有查询均限定到目标场景，包括暂时关闭的物体。禁止在叠加场景中按全局名字查找。
        internal static GameObject Find(string name)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var item in root.GetComponentsInChildren<Transform>(true))
                    if (item.name == name) return item.gameObject;
            return null;
        }

        internal static T Require<T>(string name) where T : Component
        {
            var component = Find(name)?.GetComponent<T>();
            if (component == null)
                throw new InvalidOperationException($"缺少 {name} 的 {typeof(T).Name} 组件。");
            return component;
        }

        internal static void Edit(string title, Action action)
        {
            if (!CanEdit()) return;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(title);
            try
            {
                action();
                Undo.CollapseUndoOperations(group);
                Debug.Log($"[Act01] {title}完成。");
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogError($"[Act01] 操作已撤销。{error.Message}");
            }
        }

        internal static GameObject Create(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "创建 " + name);
            if (parent != null)
            {
                Undo.SetTransformParent(go.transform, parent, "设置层级");
                go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            return go;
        }

        [MenuItem(RepairMenu, true)]
        static bool ValidateRepair() => CanEdit();

        [MenuItem(RepairMenu, false, 10)]
        static void Repair() => Edit("补齐舞台灯与玩家视角", () =>
        {
            RepairPlayer();
            var lights = (Find("Lighting") ?? Create("Lighting")).transform;
            AddLight(lights, "Ceiling_Stage_Front", new Vector3(0, 4.4f, -0.9f), new Color(.93f, .95f, 1), 7, 7.5f, true);
            AddLight(lights, "Ceiling_Stage_Back", new Vector3(0, 4.4f, 1.7f), new Color(.93f, .95f, 1), 5.5f, 7, true);
            AddLight(lights, "Spot_Podium", new Vector3(0, 4.85f, Act01Layout.PodiumZ), new Color(1, .94f, .84f), 22, 7, true, true);
            AddLight(lights, "Screen_Spill", new Vector3(0, 2.7f, .6f), new Color(.82f, .88f, 1), 3.5f, 6);
            AddLight(lights, "Crowd_Fill", new Vector3(0, 3.6f, 9.5f), new Color(.66f, .74f, .92f), 1.6f, 13);
            AddLight(lights, "Rear_Cool", new Vector3(0, 2.2f, 16.5f), new Color(.6f, .7f, .95f), 2, 9);

            var sequence = Find("VisionSequence")?.GetComponent<Act01VisionSequence>();
            if (sequence == null) return;
            Undo.RecordObject(sequence, "更新灯光与视角引用");
            sequence.StageLights = lights.GetComponentsInChildren<Light>(true);
            sequence.FpsLook = Require<FirstPersonLook>("PlayerRig");
            sequence.MainCam = Require<Camera>("Main Camera");
        });

        static void RepairPlayer()
        {
            var camera = Require<Camera>("Main Camera");
            var rig = Find("PlayerRig");
            if (rig == null)
            {
                rig = Create("PlayerRig");
                rig.transform.position = Act01Layout.PlayerStart;
            }

            var yaw = rig.transform.Find("Yaw");
            if (yaw == null)
            {
                yaw = Create("Yaw", rig.transform).transform;
                yaw.rotation = Act01Layout.OpeningRotation;
            }
            var pitch = yaw.Find("Pitch") ?? Create("Pitch", yaw).transform;
            if (camera.transform.parent != pitch)
            {
                if (camera.transform.parent != null && !camera.transform.IsChildOf(rig.transform))
                    throw new InvalidOperationException("主相机已归属其他层级，请先确认其用途。");
                Undo.SetTransformParent(camera.transform, pitch, "挂接主相机");
            }
            // 以眼睛为俯仰中心，相机本身不再带高度偏移。
            Undo.RecordObject(pitch, "设置眼高");
            pitch.localPosition = Vector3.up * 1.62f;
            Undo.RecordObject(camera.transform, "设置相机原点");
            camera.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            var look = rig.GetComponent<FirstPersonLook>() ?? Undo.AddComponent<FirstPersonLook>(rig);
            var serialized = new SerializedObject(look);
            serialized.FindProperty("yawPivot").objectReferenceValue = yaw;
            serialized.FindProperty("pitchPivot").objectReferenceValue = pitch;
            serialized.ApplyModifiedProperties();
        }

        // 已有的灯保留手调参数和物体引用。
        static void AddLight(Transform parent, string name, Vector3 position, Color color,
            float intensity, float range, bool shadows = false, bool spot = false)
        {
            var child = parent.Find(name);
            if (child != null && child.TryGetComponent<Light>(out _)) return;
            if (child == null)
            {
                child = Create(name, parent).transform;
                child.position = position;
                if (spot) child.rotation = Quaternion.Euler(90, 0, 0);
            }

            var light = Undo.AddComponent<Light>(child.gameObject);
            light.type = spot ? LightType.Spot : LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = spot ? .9f : .85f;
            light.shadowBias = spot ? .04f : .05f;
            light.shadowNormalBias = spot ? .3f : .4f;
            light.useViewFrustumForShadowCasterCull = false;
            if (!spot) return;
            light.spotAngle = 42;
            light.innerSpotAngle = 14.7f;
        }
    }
}
