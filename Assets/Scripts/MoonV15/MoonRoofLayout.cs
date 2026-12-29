using System.Collections.Generic;
using UnityEngine;

namespace University.MoonV15
{
    // Partition the union on shared coordinates: no coplanar overlaps or T-junctions.
    // Gameplay keeps the original Floors; this is display geometry only.
    public sealed class MoonRoofLayout
    {
        public readonly List<Rect> Surfaces=new List<Rect>();
        public readonly List<bool> Bridges=new List<bool>();
        public readonly List<Vector4> Boundary=new List<Vector4>();
        public MoonRoofLayout(Rect[] floors)
        {
            var xs=new SortedSet<float>();var ys=new SortedSet<float>();
            foreach(var r in floors){xs.Add(r.xMin);xs.Add(r.xMax);ys.Add(r.yMin);ys.Add(r.yMax);}
            var x=new List<float>(xs);var y=new List<float>(ys);var filled=new bool[x.Count-1,y.Count-1];
            for(int i=0;i<x.Count-1;i++)for(int j=0;j<y.Count-1;j++)
            {
                var cell=Rect.MinMaxRect(x[i],y[j],x[i+1],y[j+1]);bool inside=false,bridge=false;
                foreach(var floor in floors)if(floor.Contains(cell.center)){inside=true;bridge|=floor.width<=100;}
                filled[i,j]=inside;if(inside){Surfaces.Add(cell);Bridges.Add(bridge);}
            }
            bool Has(int i,int j)=>i>=0&&j>=0&&i<x.Count-1&&j<y.Count-1&&filled[i,j];
            // Merge only true external edges. No approximate midpoint tests at bridge mouths.
            for(int j=0;j<y.Count;j++)for(int side=0;side<2;side++)
            {
                int start=-1;for(int i=0;i<x.Count;i++)
                {
                    bool edge=i<x.Count-1&&(side==0?Has(i,j)&&!Has(i,j-1):Has(i,j-1)&&!Has(i,j));
                    if(edge&&start<0)start=i;
                    if(!edge&&start>=0){Boundary.Add(new Vector4(x[start],y[j],x[i],y[j]));start=-1;}
                }
            }
            for(int i=0;i<x.Count;i++)for(int side=0;side<2;side++)
            {
                int start=-1;for(int j=0;j<y.Count;j++)
                {
                    bool edge=j<y.Count-1&&(side==0?Has(i,j)&&!Has(i-1,j):Has(i-1,j)&&!Has(i,j));
                    if(edge&&start<0)start=j;
                    if(!edge&&start>=0){Boundary.Add(new Vector4(x[i],y[start],x[i],y[j]));start=-1;}
                }
            }
        }
    }
}
