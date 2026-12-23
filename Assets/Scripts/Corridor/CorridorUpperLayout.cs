using UnityEngine;

namespace University.Corridor
{
    // Static scene placement only. Teammates own all narrative triggers and presentation.
    public static class CorridorUpperLayout
    {
        public const float FloorY=940, PosterX=700, WindowX=530;
        public const float MoonX=280, MoonLeft=218, MoonWidth=125;
        public const float UpperMirrorX=910, ApproachMirrorAngle=135;
        public const float ReferenceMirrorAngle=87.71304f;
        public const float ReflectedLightRadius=110;
        // Sample the acting band, not the entire upper room. Actual light follows reflected rays.
        public static readonly Rect PerformanceBounds=new Rect(80,800,740,144);
        public static readonly Rect WindowRect=new Rect(488,824,84,88);
        public static readonly Rect PosterRect=new Rect(687,900,26,30);
    }
}
