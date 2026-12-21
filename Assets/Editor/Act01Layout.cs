using UnityEditor;
using UnityEngine;

namespace University.EditorTools
{
    // 按礼堂现有的独立讲台、话筒和主持人网格恢复站位，不重新拆分或写入模型资产。
    internal static class Act01Layout
    {
        const string RestoreMenu = Act01Setup.Menu + "恢复舞台站位";
        internal const float PodiumZ = 1.26f;
        internal static readonly Vector3 PlayerStart = new Vector3(4.3f, .6f, -.3f);
        internal static Quaternion OpeningRotation =>
            Quaternion.LookRotation(new Vector3(0, PlayerStart.y, PodiumZ) - PlayerStart);

        // Host_Shirt 属于观众席，不能随主持人移动。
        static readonly string[] HostParts =
        {
            "Host_Hair", "Host_Hair_Facet", "Host_Skin", "Host_Suit", "Host_Suit_Lapel"
        };

        [MenuItem(RestoreMenu, true)]
        static bool ValidateRestore() => Act01Setup.CanEdit();

        [MenuItem(RestoreMenu, false, 20)]
        static void Restore() => Act01Setup.Edit("恢复舞台站位", () =>
        {
            var podium = Act01Setup.Require<Renderer>("Podium_Extracted");
            var mic = Act01Setup.Require<Renderer>("Podium_Mic");
            var shoes = Act01Setup.Require<Renderer>("Host_Detail");
            var spot = Act01Setup.Require<Light>("Spot_Podium").transform;
            var rig = Act01Setup.Require<Transform>("PlayerRig");
            var yaw = rig.Find("Yaw");
            var pitch = rig.Find("Yaw/Pitch");
            if (yaw == null || pitch == null)
                throw new System.InvalidOperationException("请先补齐玩家视角。");

            var parts = new Renderer[HostParts.Length];
            Vector3 hostCenter = Vector3.zero;
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = Act01Setup.Require<Renderer>(HostParts[i]);
                hostCenter += parts[i].bounds.center;
            }
            hostCenter /= parts.Length;

            Vector3 center = new Vector3(0, podium.bounds.center.y, PodiumZ);
            Move(podium.transform, center - podium.bounds.center);
            Move(mic.transform, new Vector3(-.25f - mic.bounds.center.x,
                podium.bounds.max.y - mic.bounds.min.y, PodiumZ + .1f - mic.bounds.center.z));
            Move(spot, new Vector3(0, spot.position.y, PodiumZ) - spot.position);

            // 主持人的几块网格属于 FBX 实例，共用位移，保持部件相对位置。
            var offset = new Vector3(-1.1f - hostCenter.x, PlayerStart.y - shoes.bounds.min.y,
                PodiumZ - .55f - hostCenter.z);
            foreach (var part in parts) Move(part.transform, offset);
            Move(shoes.transform, offset);

            Move(rig, PlayerStart - rig.position);
            Undo.RecordObjects(new Object[] { yaw, pitch }, "恢复开场朝向");
            yaw.rotation = OpeningRotation;
            pitch.localRotation = Quaternion.identity;
        });

        static void Move(Transform target, Vector3 offset)
        {
            if (offset.sqrMagnitude < .00000025f) return;
            Undo.RecordObject(target, "恢复舞台站位");
            target.position += offset;
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
