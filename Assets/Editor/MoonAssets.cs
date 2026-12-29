using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using University.Moon;

namespace University.EditorTools
{
    public static class MoonAssets
    {
        const string SkinPath="Assets/Art/Moon/PrototypeV5/MoonSkin.asset";
        const string AtlasPath="Assets/Art/Moon/PrototypeV5/MoonAtlas.png";
        const string ManifestPath="Tools/Moon/atlas.json";
        [Serializable] public sealed class Manifest { public Entry[] Layers; }
        [Serializable] public sealed class Entry { public string Name; public float X,Y,Width,Height; public UV UV; }
        [Serializable] public sealed class UV { public float x,y,width,height; }
        static Rect Bounds(UV uv)=>new Rect(uv.x,uv.y,uv.width,uv.height);
        static Manifest ReadManifest()
        {
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if(manifest?.Layers==null||manifest.Layers.Length!=54)throw new InvalidOperationException("Moon manifest must contain 54 layers.");
            var names=new System.Collections.Generic.HashSet<string>();
            foreach(var e in manifest.Layers)
                if(e==null||string.IsNullOrEmpty(e.Name)||!names.Add(e.Name)||e.UV==null||e.Width<=0||e.Height<=0||e.UV.width<=0||e.UV.height<=0||e.UV.x<0||e.UV.y<0||e.UV.x+e.UV.width>1||e.UV.y+e.UV.height>1)
                    throw new InvalidOperationException("Invalid or duplicated Moon layer.");
            return manifest;
        }
        [MenuItem("Tools/把月亮留在纸上/自检资源与图集")]
        public static void Check()
        {
            var manifest=ReadManifest();var skin=AssetDatabase.LoadAssetAtPath<MoonSkin>(SkinPath);
            if(!skin||!skin.Atlas||AssetDatabase.GetAssetPath(skin.Atlas)!=AtlasPath||skin.Layers==null||skin.Layers.Length!=54)
                throw new InvalidOperationException("MoonSkin references are incomplete.");
            var importer=(TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            if(!importer.isReadable||importer.mipmapEnabled||importer.textureCompression!=TextureImporterCompression.Uncompressed||skin.Atlas.width!=4096||skin.Atlas.height!=4096)
                throw new InvalidOperationException("Moon atlas importer must remain readable, uncompressed, 4096² without mipmaps.");
            foreach(var e in manifest.Layers)
            {
                var layer=skin.Find(e.Name);
                if(layer==null||layer.UV!=Bounds(e.UV)||layer.X!=e.X||layer.Y!=e.Y||layer.Width!=e.Width||layer.Height!=e.Height)
                    throw new InvalidOperationException("Moon layer mismatch: "+e.Name);
                if(!File.Exists("Assets/Art/Moon/PrototypeV5/"+e.Name+".png"))throw new FileNotFoundException(e.Name);
            }
            Debug.Log("Moon v5 resources passed: 54 layers, atlas/import settings and exact manifest UV/offsets.");
        }
        [MenuItem("Tools/把月亮留在纸上/刷新重建后的图集")]
        public static void RefreshAtlas()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Refresh Moon atlas in Edit Mode only.");
            var manifest=ReadManifest();var skin=AssetDatabase.LoadAssetAtPath<MoonSkin>(SkinPath);
            if(!skin)throw new InvalidOperationException("Existing MoonSkin is missing; do not recreate its GUID.");
            AssetDatabase.ImportAsset(AtlasPath,ImportAssetOptions.ForceUpdate);
            var importer=(TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.isReadable=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=4096;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
            var layers=new MoonLayer[manifest.Layers.Length];
            for(int i=0;i<layers.Length;i++){var e=manifest.Layers[i];layers[i]=new MoonLayer{Name=e.Name,X=e.X,Y=e.Y,Width=e.Width,Height=e.Height,UV=Bounds(e.UV)};}
            Undo.RecordObject(skin,"Refresh Moon atlas UVs");skin.Atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);skin.Layers=layers;
            EditorUtility.SetDirty(skin);AssetDatabase.SaveAssets();Check();
        }
    }
}
