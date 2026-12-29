using System;
using UnityEngine;

namespace University.Moon
{
    [Serializable] public sealed class MoonLayer { public string Name; public Rect UV;public float X,Y,Width,Height; }
    public sealed class MoonSkin : ScriptableObject
    {
        public Texture2D Atlas;
        public MoonLayer[] Layers;
        public MoonLayer Find(string name){foreach(var l in Layers)if(l.Name==name)return l;return null;}
    }
}
