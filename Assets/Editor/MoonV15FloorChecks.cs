using System;
using UnityEditor;
using UnityEngine;
using University.MoonV15;

namespace University.EditorTools
{
    public static class MoonV15FloorChecks
    {
        [MenuItem("Tools/把月亮留在纸上v15/自检连续屋面与接缝")]
        public static string Run()
        {
            var layout=new MoonRoofLayout(MoonModel.Floors);int checks=0;
            void Check(bool ok,string label){checks++;if(!ok)throw new Exception("Roof union: "+label);}
            float area=0;
            for(int i=0;i<layout.Surfaces.Count;i++)
            {
                var a=layout.Surfaces[i];Check(a.width>0&&a.height>0,"positive surface");area+=a.width*a.height;
                for(int j=0;j<i;j++){var b=layout.Surfaces[j];Check(Mathf.Min(a.xMax,b.xMax)<=Mathf.Max(a.xMin,b.xMin)||Mathf.Min(a.yMax,b.yMax)<=Mathf.Max(a.yMin,b.yMin),"nonoverlapping cells");}
            }
            // Dense samples cover every logical-pixel centre, including all bridge mouths.
            for(float x=.5f;x<840;x++)for(float y=120.5f;y<690;y++)
            {
                var point=new Vector2(x,y);int original=0,actual=0;foreach(var r in MoonModel.Floors)if(r.Contains(point))original++;foreach(var r in layout.Surfaces)if(r.Contains(point))actual++;
                Check(actual==(original>0?1:0),"coverage "+point);
            }
            foreach(var edge in layout.Boundary)
            {
                var a=new Vector2(edge.x,edge.y);var b=new Vector2(edge.z,edge.w);var along=(b-a).normalized;var normal=new Vector2(-along.y,along.x);
                for(float t=.5f;t<Vector2.Distance(a,b);t++){var p=a+along*t;Check(MoonModel.FloorAt(p.x+normal.x*.1f,p.y+normal.y*.1f)!=MoonModel.FloorAt(p.x-normal.x*.1f,p.y-normal.y*.1f),"rail on outside only "+p);}
            }
            string result=$"连续屋面：{checks}项通过；{layout.Surfaces.Count}个无重叠单元，面积{area}，{layout.Boundary.Count}条精确外边界，原始行走范围未变。";Debug.Log(result);return result;
        }
    }
}
