using TMPro;
using UnityEngine;

namespace University.Factory
{
    // Original v9 drawing layers and decoded embedded fonts; no browser at runtime.
    public sealed class FactorySkin : ScriptableObject
    {
        public TMP_FontAsset Body,BodyBold,Display,Mono,Terminal;
        public Texture2D Atlas;
        public Material CrtOverlay,TerminalGlow;
        public Rect[] Floors,Devices,Terminals,Breakers;
        public Rect Glass,Metal,Kit,White;
    }
}
