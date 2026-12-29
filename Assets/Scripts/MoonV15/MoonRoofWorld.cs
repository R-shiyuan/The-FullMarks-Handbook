using System;
using System.Collections.Generic;
using UnityEngine;

namespace University.MoonV15
{
    // Native depth-tested 3D stage. Gameplay coordinates stay in the approved prototype's map space.
    public sealed class MoonRoofWorld:IDisposable
    {
        public const float Scale=35;
        public readonly Camera Camera;public readonly RenderTexture Target;
        public bool MapOpen,Opening,Cutting;public float OpeningTime,CutTime;bool _enter,_switched;
        readonly MoonModel _model;readonly GameObject _root;readonly Transform _avatar;readonly MeshRenderer _avatarRenderer;
        readonly Material _surface,_personMaterial;readonly Mesh _worldMesh,_personMesh;readonly Texture2D[] _frames;
        readonly List<Vector3> _vertices=new List<Vector3>();readonly List<Color> _colors=new List<Color>();readonly List<int> _triangles=new List<int>();
        readonly List<Mesh> _chunks=new List<Mesh>();readonly List<(Renderer renderer,Bounds bounds,bool rail)> _occluders=new List<(Renderer,Bounds,bool)>();
        float _heading,_anim,_approach,_focal;int _nearDevice=-1;Vector3 _camPos,_camTarget;bool _instant=true;Transform _door;Mesh _doorLight;
        readonly Vector3[] _spriteVertices=new Vector3[4];readonly Color[] _doorLightColors=new Color[4];float _lastDoorLight=-1;
        public float DoorOpen {get;private set;}
        public Action OpeningCompleted;
        public static Vector3 World(Vector2 p,float h=0)=>new Vector3(p.x/Scale,h,p.y/Scale);
        static Color C(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
        public MoonRoofWorld(Transform parent,MoonModel model,Texture2D[] frames,Shader shader)
        {
            _model=model;_frames=frames;_root=new GameObject("MoonV15World");_root.transform.SetParent(parent,false);_root.layer=30;
            _surface=new Material(shader){name="MoonV15 Stage Runtime"};_surface.mainTexture=Texture2D.whiteTexture;
            var scene=new GameObject("RoofGeometry",typeof(MeshFilter),typeof(MeshRenderer));scene.transform.SetParent(_root.transform,false);scene.layer=30;
            _worldMesh=new Mesh{name="MoonV15 roofs and fixtures"};_worldMesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;Build();scene.GetComponent<MeshFilter>().sharedMesh=_worldMesh;scene.GetComponent<MeshRenderer>().sharedMaterial=_surface;
            var actor=new GameObject("PrototypeAvatar",typeof(MeshFilter),typeof(MeshRenderer));actor.transform.SetParent(_root.transform,false);actor.layer=30;_avatar=actor.transform;_personMesh=new Mesh{name="MoonV15 sprite plane"};
            _personMesh.vertices=new[]{new Vector3(-.525f,0,0),new Vector3(.525f,0,0),new Vector3(.525f,2.1f,0),new Vector3(-.525f,2.1f,0)};_personMesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};_personMesh.colors=new[]{Color.white,Color.white,Color.white,Color.white};_personMesh.triangles=new[]{0,2,1,0,3,2};_personMesh.RecalculateBounds();actor.GetComponent<MeshFilter>().sharedMesh=_personMesh;_avatarRenderer=actor.GetComponent<MeshRenderer>();_personMaterial=new Material(shader){name="MoonV15 Avatar Runtime"};_avatarRenderer.sharedMaterial=_personMaterial;
            var camera=new GameObject("MoonV15RoofCamera",typeof(Camera));camera.transform.SetParent(_root.transform,false);Camera=camera.GetComponent<Camera>();Camera.cullingMask=1<<30;Camera.nearClipPlane=.15f;Camera.farClipPlane=180;Camera.clearFlags=CameraClearFlags.SolidColor;Camera.backgroundColor=Color.clear;Camera.allowHDR=false;Camera.allowMSAA=true;Camera.aspect=1120f/680;
            var descriptor=new RenderTextureDescriptor(1120,680,RenderTextureFormat.ARGB32,24){msaaSamples=4};descriptor.msaaSamples=SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
            Target=new RenderTexture(descriptor){name="MoonV15 Roof View",filterMode=FilterMode.Bilinear};Target.Create();Camera.targetTexture=Target;Update(0);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
        {int n=_vertices.Count;_vertices.AddRange(new[]{a,b,c,d});for(int i=0;i<4;i++)_colors.Add(color);_triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
        void Box(Vector3 p,Vector3 size,string front="455c67",string side="344c59",string top="617780")
        {
            Vector3 a=p+new Vector3(-size.x/2,0,-size.z/2),b=p+new Vector3(size.x/2,0,-size.z/2),c=p+new Vector3(size.x/2,0,size.z/2),d=p+new Vector3(-size.x/2,0,size.z/2),up=Vector3.up*size.y;
            Quad(a,b,b+up,a+up,C(front));Quad(b,c,c+up,b+up,C(side));Quad(c,d,d+up,c+up,C(front));Quad(d,a,a+up,d+up,C(side));Quad(a+up,b+up,c+up,d+up,C(top));
        }
        void Rod(Vector3 a,Vector3 b,float radius,string color,int sides=7)
        {var dir=(b-a).normalized;var u=Vector3.Cross(dir,Mathf.Abs(dir.y)>.9f?Vector3.right:Vector3.up).normalized;var v=Vector3.Cross(dir,u);for(int i=0;i<sides;i++){float x=i*Mathf.PI*2/sides,y=(i+1)*Mathf.PI*2/sides;var p=(u*Mathf.Cos(x)+v*Mathf.Sin(x))*radius;var q=(u*Mathf.Cos(y)+v*Mathf.Sin(y))*radius;Quad(a+p,a+q,b+q,b+p,C(color));}}
        void Build()
        {
            var layout=new MoonRoofLayout(MoonModel.Floors);
            for(int i=0;i<layout.Surfaces.Count;i++)
            {
                var r=layout.Surfaces[i];Quad(World(new Vector2(r.xMin,r.yMin)),World(new Vector2(r.xMax,r.yMin)),World(new Vector2(r.xMax,r.yMax)),World(new Vector2(r.xMin,r.yMax)),C(layout.Bridges[i]?"899b90":"3b535e"));
            }
            Chunk("RoofSurface",false,false);
            var posts=new HashSet<Vector2>();
            foreach(var edge in layout.Boundary)
            {
                var a=new Vector2(edge.x,edge.y);var b=new Vector2(edge.z,edge.w);int n=Mathf.CeilToInt(Vector2.Distance(a,b)/42);
                for(int j=0;j<n;j++)
                {
                    var from=Vector2.Lerp(a,b,j/(float)n);var to=Vector2.Lerp(a,b,(j+1f)/n);var p=World(from);var q=World(to);
                    if(posts.Add(from))Rod(p,p+Vector3.up*.66f,.014f,"759392");
                    if(j==n-1&&posts.Add(to))Rod(q,q+Vector3.up*.66f,.014f,"759392");
                    Rod(p+Vector3.up*.66f,q+Vector3.up*.66f,.014f,"a5b6ab");Rod(p+Vector3.up*.3f,q+Vector3.up*.3f,.008f,"728f93");Chunk("Rail",true,true);
                }
            }
            for(int i=0;i<MoonModel.Props.Length;i++){if(i==0)continue;var r=MoonModel.Props[i];Box(World(r.center),new Vector3(r.width/Scale,MoonV15Data.PropHeights[i],r.height/Scale),"425e6c","304c5d","7f9594");Chunk("Building"+i,true,false);}
            BuildStairwell();
            for(int i=0;i<3;i++)Telescope(i);
            var lamp=World(new Vector2(800,425));Rod(lamp,lamp+Vector3.up*3,.035f,"7f9699");Rod(lamp+Vector3.up*3,lamp+new Vector3(-.5f,3,0),.03f,"8ba3a0");Box(lamp+new Vector3(-.5f,2.97f,0),new Vector3(.26f,.07f,.26f),"f4d395","f4d395","f4d395");
            // Layered low-detail city, not walkable gameplay geometry.
            for(int i=-6;i<10;i++)Box(new Vector3(i*7,-7,52+(i%3)*7),new Vector3(5,5+((i+12)*7%11),5),"172f43","142b3d","294858");
            _worldMesh.SetVertices(_vertices);_worldMesh.SetColors(_colors);_worldMesh.SetTriangles(_triangles,0);_worldMesh.RecalculateBounds();
        }
        // Turn the prototype stairwell so its doorway faces left into the public platform.
        static Vector3 DoorPoint(Vector3 p)=>World(MoonV15Data.Exit)+new Vector3(p.z,p.y,-p.x);
        void BuildStairwell()
        {
            void B(float x,float y,float z,float w,float h,float d,bool frame=false)=>Box(DoorPoint(new Vector3(x,y,z)),new Vector3(d,h,w),frame?"8fa29f":"536d79",frame?"607f86":"3a5667",frame?"b8c1af":"91a49f");
            B(0,.015f,.76f,1.68f,.04f,1.52f);B(-.775f,0,.76f,.13f,2.55f,1.52f);B(.775f,0,.76f,.13f,2.55f,1.52f);B(0,0,1.455f,1.68f,2.55f,.13f);
            B(-.695f,0,.055f,.29f,2.55f,.11f);B(.695f,0,.055f,.29f,2.55f,.11f);B(0,2.25f,.055f,1.1f,.30f,.11f);B(0,2.55f,.76f,1.78f,.09f,1.62f,true);
            B(0,2.35f,-.12f,1.28f,.07f,.36f,true);B(-.59f,0,-.035f,.07f,2.29f,.12f,true);B(.59f,0,-.035f,.07f,2.29f,.12f,true);B(0,2.24f,-.035f,1.24f,.07f,.12f,true);
            for(int i=0;i<2;i++)B(0,0,-.12f-i*.13f,1.18f+i*.06f,.08f-i*.03f,.16f,true);
            B(0,2.16f,-.10f,.48f,.10f,.025f,true);Chunk("Stairwell",true,false);
            Quad(Vector3.zero,Vector3.forward,Vector3.forward+Vector3.up*2.08f,Vector3.up*2.08f,C("274957"));
            Rod(new Vector3(-.018f,.98f,.84f),new Vector3(-.018f,1.10f,.84f),.022f,"d4c8a0");Chunk("DoorLeaf",false,false);
            _door=_root.transform.GetChild(_root.transform.childCount-1);_door.position=DoorPoint(new Vector3(-.505f,.10f,-.075f));
            Quad(DoorPoint(new Vector3(-.52f,.016f,-.08f)),DoorPoint(new Vector3(.52f,.016f,-.08f)),DoorPoint(new Vector3(.70f,.016f,-.68f)),DoorPoint(new Vector3(-.70f,.016f,-.68f)),new Color(224/255f,198/255f,142/255f,.06f));Chunk("DoorWarmLight",false,false);_doorLight=_chunks[_chunks.Count-1];
        }
        void Chunk(string name,bool occluder,bool rail)
        {
            if(_vertices.Count==0)return;var mesh=new Mesh{name=name};mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(_vertices);mesh.SetColors(_colors);mesh.SetTriangles(_triangles,0);mesh.RecalculateBounds();_chunks.Add(mesh);
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=30;go.transform.SetParent(_root.transform,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=_surface;if(occluder)_occluders.Add((renderer,mesh.bounds,rail));_vertices.Clear();_colors.Clear();_triangles.Clear();
        }
        public static Vector3 Outward(int index)=>index==0?new Vector3(-1,0,1).normalized:index==1?Vector3.forward:new Vector3(1,0,1).normalized;
        public static Vector2 Approach(int index){var a=World(MoonModel.Stations[index])-Outward(index)*.9f;return new Vector2(a.x*Scale,a.z*Scale);}
        void Telescope(int index)
        {
            var p=World(MoonModel.Stations[index]);var forward=Outward(index);var right=Vector3.Cross(Vector3.up,forward);var axis=(forward*.77f+Vector3.up*.63f).normalized;var center=p+Vector3.up*1.55f;
            for(int i=0;i<3;i++){float angle=i*Mathf.PI*2/3;var foot=p+(right*Mathf.Cos(angle)+forward*Mathf.Sin(angle))*.56f;Rod(foot+Vector3.up*.04f,p+Vector3.up*1.2f,.035f,"8eaaa9");}
            Rod(p+Vector3.up*1.1f,p+Vector3.up*1.52f,.065f,"586f79");Rod(center-axis*.56f,center+axis*.63f,.16f,"c2d0c8",14);Rod(center+axis*.43f,center+axis*.65f,.195f,"627e89",14);Rod(center+axis*.65f,center+axis*.66f,.16f,"102b3c",18);Rod(center-axis*.56f,center-axis*.8f,.06f,"3b5765");
        }
        static float Smooth(float value){value=Mathf.Clamp01(value);return value*value*(3-2*value);}
        public void ResetView()
        {
            Cutting=Opening=MapOpen=false;_nearDevice=-1;_approach=_heading=_anim=0;_instant=true;
        }
        public void BeginOpening()
        {
            ResetView();Opening=true;OpeningTime=0;_model.Path=null;_model.S.playerX=MoonV15Data.Exit.x+32;_model.S.playerY=MoonV15Data.Exit.y;_model.S.velocity=0;
            SetHeading(MoonV15Data.Spawn-new Vector2(_model.S.playerX,_model.S.playerY));Update(0);
        }
        public void FinishOpening()
        {
            if(!Opening)return;Opening=false;_model.S.playerX=MoonV15Data.Spawn.x;_model.S.playerY=MoonV15Data.Spawn.y;_model.S.openingSeen=true;_model.S.velocity=0;_model.Path=null;_model.NoticeTime=0;_nearDevice=-1;_approach=0;_instant=true;OpeningCompleted?.Invoke();_model.Save();
        }
        public void StartCut(bool enter){Cutting=true;CutTime=0;_enter=enter;_switched=false;_model.S.velocity=0;_model.Path=null;}
        public void Update(float dt)
        {
            var s=_model.S;_anim+=dt;
            if(Opening)
            {
                var previous=new Vector2(s.playerX,s.playerY);OpeningTime=Mathf.Min(4.2f,OpeningTime+dt);float t=Mathf.Clamp01((OpeningTime-.95f)/3.25f);
                var from=MoonV15Data.Exit+new Vector2(32,0);var bend=MoonV15Data.Exit-new Vector2(24,0);float first=56,second=Vector2.Distance(bend,MoonV15Data.Spawn),dist=t*(first+second);
                var p=dist<first?Vector2.Lerp(from,bend,dist/first):Vector2.Lerp(bend,MoonV15Data.Spawn,(dist-first)/second);s.playerX=p.x;s.playerY=p.y;
                s.velocity=dt>0?Vector2.Distance(previous,p)/dt:0;if(s.velocity>.01f)SetHeading(p-previous);if(OpeningTime>=4.2f)FinishOpening();
            }
            if(Cutting){CutTime+=dt;if(CutTime>=.52f&&!_switched){s.mode=_enter?"scope":"roof";_switched=true;_model.Touch();}if(CutTime>=.94f){Cutting=false;_model.Touch();}}
            var pos=World(new Vector2(s.playerX,s.playerY));_avatar.position=pos;
            int nearest=_model.Nearby();if(nearest>=0&&s.velocity==0){var to=World(MoonModel.Stations[nearest])-pos;_heading=Mathf.Atan2(to.x,to.z);}
            if(!Opening)
            {
                int candidate=-1;float minDistance=67;for(int i=0;i<3;i++){float d=Vector2.Distance(new Vector2(s.playerX,s.playerY),MoonModel.Stations[i]);if(d<minDistance){candidate=i;minDistance=d;}}
                if(_nearDevice<0&&candidate>=0&&minDistance<58)_nearDevice=candidate;
                if(_nearDevice>=0&&Vector2.Distance(new Vector2(s.playerX,s.playerY),MoonModel.Stations[_nearDevice])>76)_nearDevice=-1;
                float distance=_nearDevice<0?float.PositiveInfinity:Vector2.Distance(new Vector2(s.playerX,s.playerY),MoonModel.Stations[_nearDevice]);
                float amount=_nearDevice<0?0:1-Mathf.Clamp01((distance-40)/36);_approach=_instant?amount:Mathf.Lerp(_approach,amount,1-Mathf.Exp(-dt*6));
            }
            float blend=Smooth(_approach),wideZ=-Mathf.Sqrt(4.5f*4.5f+7.6f*7.6f);
            var offset=Vector3.Lerp(new Vector3(0,4.25f,wideZ),new Vector3(-1.7f,1.6f,-3.4f),blend);
            float pitch=Mathf.Lerp(-8.5f,4,blend),yaw=Mathf.Lerp(0,10,blend),fov=Mathf.Lerp(72,68,blend);var anchor=pos;
            if(Opening)
            {
                float u=OpeningTime/4.2f,push=Smooth((OpeningTime-.35f)/3.85f),tilt=1-Mathf.Pow(1-u,2.4f);anchor=World(MoonV15Data.Spawn);
                offset=new Vector3(Mathf.Lerp(-2.2f,0,push),Mathf.Lerp(5.3f,4.25f,push),Mathf.Lerp(-9.7f,wideZ,push));pitch=Mathf.Lerp(18,-8.5f,tilt);yaw=0;fov=Mathf.Lerp(74,72,push);
            }
            var desiredPos=anchor+offset;var desiredTarget=desiredPos+Quaternion.Euler(-pitch,yaw,0)*Vector3.forward*14;
            float follow=_instant||Opening?1:1-Mathf.Exp(-dt*9);_camPos=Vector3.Lerp(_camPos,desiredPos,follow);_camTarget=Vector3.Lerp(_camTarget,desiredTarget,follow);_focal=Mathf.Lerp(_focal,340/Mathf.Tan(fov*Mathf.Deg2Rad/2),follow);_instant=false;
            Camera.transform.SetPositionAndRotation(_camPos,Quaternion.LookRotation(_camTarget-_camPos));Camera.fieldOfView=2*Mathf.Atan(340/_focal)*Mathf.Rad2Deg;
            var lateral=Camera.transform.right*.48f;foreach(var occluder in _occluders){bool hit=!Opening&&(Blocks(occluder.bounds,pos+Vector3.up*.5f)||Blocks(occluder.bounds,pos+Vector3.up*1.8f)||Blocks(occluder.bounds,pos+Vector3.up*1.1f+lateral)||Blocks(occluder.bounds,pos+Vector3.up*1.1f-lateral));if(nearest>=0&&!Opening)hit|=Blocks(occluder.bounds,World(MoonModel.Stations[nearest],1.55f));bool close=occluder.rail&&Vector3.Distance(occluder.bounds.center,_camPos)<1.6f;occluder.renderer.enabled=!hit&&!close;}
            DoorOpen=Opening?Smooth((OpeningTime-.65f)/.42f)*(1-Smooth((OpeningTime-3.3f)/.8f)):0;
            _door.rotation=Quaternion.Euler(0,180+DoorOpen*1.30f*Mathf.Rad2Deg,0);
            if(!Mathf.Approximately(_lastDoorLight,DoorOpen)){var warm=new Color(224/255f,198/255f,142/255f,.06f+DoorOpen*.13f);for(int i=0;i<4;i++)_doorLightColors[i]=warm;_doorLight.colors=_doorLightColors;_lastDoorLight=DoorOpen;}
            // Canvas prototype uses a screen-upright sprite, sized from projected head and feet.
            var foot=Camera.WorldToViewportPoint(pos);var head=Camera.WorldToViewportPoint(pos+Vector3.up*2.1f);float width=(head.y-foot.y)*680/2/1120;
            float depth=Vector3.Dot(pos+Vector3.up-_camPos,Camera.transform.forward);_avatar.rotation=Quaternion.identity;
            _spriteVertices[0]=Camera.ViewportToWorldPoint(new Vector3(foot.x-width/2,foot.y,depth))-pos;_spriteVertices[1]=Camera.ViewportToWorldPoint(new Vector3(foot.x+width/2,foot.y,depth))-pos;
            _spriteVertices[2]=Camera.ViewportToWorldPoint(new Vector3(foot.x+width/2,head.y,depth))-pos;_spriteVertices[3]=Camera.ViewportToWorldPoint(new Vector3(foot.x-width/2,head.y,depth))-pos;
            _personMesh.vertices=_spriteVertices;_personMesh.RecalculateBounds();
            bool front=Mathf.Cos(_heading)<-.45f,side=Mathf.Abs(Mathf.Sin(_heading))>.7f;int direction=side?(front?3:2):(front?4:0),frame=s.velocity>0?Mathf.FloorToInt(_anim*10/(2*Mathf.PI)*12)%12:0;if(_frames!=null&&_frames.Length==96)_personMaterial.mainTexture=_frames[direction*12+frame];
            _avatarRenderer.enabled=foot.z>.15f&&head.z>.15f&&!(Opening&&s.playerX>MoonV15Data.Exit.x-3);Camera.enabled=s.mode=="roof";
        }
        bool Blocks(Bounds bounds,Vector3 point){var delta=point-_camPos;return bounds.IntersectRay(new Ray(_camPos,delta.normalized),out float distance)&&distance<delta.magnitude-.1f;}
        public void SetHeading(Vector2 delta){if(delta.sqrMagnitude>.0001f)_heading=Mathf.Atan2(delta.x,delta.y);}
        public bool Pick(Vector2 stage,out Vector2 map)
        {var ray=Camera.ViewportPointToRay(new Vector3(stage.x/1120,1-stage.y/680));if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float t)&&t<200){var p=ray.GetPoint(t);map=new Vector2(p.x*Scale,p.z*Scale);return true;}map=default;return false;}
        // Original RoofView.background camera-relative offset, not a remapped compass bearing.
        public bool SkyPoint(Vector2 sky,out Vector2 point)
        {
            var projected=Camera.WorldToViewportPoint(Camera.transform.position+new Vector3((sky.x-800)*.045f,14+(500-sky.y)*.035f,65));point=new Vector2(projected.x*1120,(1-projected.y)*680);return projected.z>.15f;
        }
        public bool StarPoint(Vector2 sky,out Vector2 point)
        {
            var p=Camera.WorldToViewportPoint(Camera.transform.position+new Vector3((sky.x-800)*.07f,8+(630-sky.y)*.055f,65));point=new Vector2(p.x*1120,(1-p.y)*680);return p.z>.15f;
        }
        public bool InFront(Vector2 map,float height=0)=>Camera.WorldToViewportPoint(World(map,height)).z>.15f;
        public string Location{get{var p=new Vector2(_model.S.playerX,_model.S.playerY);if(MoonModel.Floors[0].Contains(p))return "公共平台";for(int i=0;i<3;i++)if(MoonModel.Floors[i+1].Contains(p))return MoonModel.StationNames[i];return "连接走廊";}}
        public Vector2 Project(Vector2 map,float height=0){var p=Camera.WorldToViewportPoint(World(map,height));return new Vector2(p.x*1120,(1-p.y)*680);}
        public void Dispose(){foreach(var mesh in _chunks)MoonGraphic.Release(mesh);Camera.targetTexture=null;Target.Release();MoonGraphic.Release(Target);MoonGraphic.Release(_worldMesh);MoonGraphic.Release(_personMesh);MoonGraphic.Release(_surface);MoonGraphic.Release(_personMaterial);MoonGraphic.Release(_root);}
    }
}
