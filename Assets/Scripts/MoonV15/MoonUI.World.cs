using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace University.MoonV15
{
    public sealed partial class MoonUI
    {
        RectTransform _mapMarker;Image _cutCover;RectTransform _cutRoot;
        void BuildWorldMap()
        {
            _mapView=Rect(Root,"RoofMap",new Rect(60,135,650,490));Paint(_mapView,ColorOf("071a29f2"));Label(_mapView,"Title","屋顶地图",new Rect(20,13,500,28),16,ColorOf("dddec9"));Label(_mapView,"Hint","公共平台连接三个观测区 · M 收起",new Rect(20,48,600,22),11,ColorOf("97b4bc"));
            const float k=.65f;foreach(var floor in MoonModel.Floors){float x=48+floor.x*k,y=85+(690-floor.yMax)*k;Paint(Rect(_mapView,"Floor",new Rect(x,y,floor.width*k,floor.height*k)),ColorOf(floor==MoonModel.Floors[0]?"637e7e":floor.width>100?"456470":"879b93"));}
            foreach(var prop in MoonModel.Props)Paint(Rect(_mapView,"Prop",new Rect(48+prop.x*k,85+(690-prop.yMax)*k,prop.width*k,prop.height*k)),ColorOf("213e50"));
            for(int i=0;i<3;i++){var p=MoonModel.Stations[i];Layer(_mapView,"Disc",new Rect(48+p.x*k-5,85+(690-p.y)*k-5,10,10)).color=ColorOf("e3cf9d");var r=MoonModel.Floors[i+1];Label(_mapView,"Name",MoonModel.StationNames[i],new Rect(53+r.x*k,92+(690-r.yMax)*k,160,24),11,ColorOf("d9dfc9"));}
            var exit=MoonV15Data.Exit;Layer(_mapView,"Disc",new Rect(48+exit.x*k-5,85+(690-exit.y)*k-5,10,10)).color=ColorOf("92b8d5");_mapMarker=Layer(_mapView,"Disc",new Rect(0,0,12,12)).rectTransform;_mapMarker.GetComponent<RawImage>().color=ColorOf("a7edce");
            Label(_mapView,"Legend","● 你的位置       ● 望远镜       ● 楼梯出入口",new Rect(20,457,610,25),11,ColorOf("a7edce"));
            _cutRoot=Rect(_overlay,"DeviceCut",new Rect(0,0,_viewWidth,_viewHeight));_cutCover=Paint(_cutRoot,ColorOf("02080f00"));_cutRoot.SetAsLastSibling();
        }
        void RefreshWorld()
        {
            if(_world==null)return;if(!_mapView)BuildWorldMap();_mapView.gameObject.SetActive(_world.MapOpen&&_model.S.mode=="roof"&&_model.S.started&&_model.Panel==""&&!_world.Opening);
            _mapMarker.anchoredPosition=new Vector2(48+_model.S.playerX*.65f-6,-(85+(690-_model.S.playerY)*.65f-6));
            _cutRoot.sizeDelta=new Vector2(_viewWidth,_viewHeight);_cutRoot.gameObject.SetActive(_world.Cutting);float t=_world.CutTime;_cutCover.color=ColorOf("02080f");var color=_cutCover.color;color.a=t<.52f?Mathf.Clamp01((t-.25f)/.27f):1-Mathf.Clamp01((t-.52f)/.38f);_cutCover.color=color;
            foreach(var c in _controls)if(c.Id=="map")c.Rect.gameObject.SetActive(_model.S.mode=="roof"&&!_world.Opening&&!_world.Cutting);
            if(_world.Cutting){_near.gameObject.SetActive(false);_scope.gameObject.SetActive(false);}
            float arrivalAlpha=Mathf.Clamp01(_world.OpeningTime/.35f)*(1-Mathf.Clamp01((_world.OpeningTime-1.35f)/.65f));
            _openingCaption.Find("Eyebrow").GetComponent<TextMeshProUGUI>().alpha=arrivalAlpha;_openingCaption.Find("Title").GetComponent<TextMeshProUGUI>().alpha=arrivalAlpha;
            _openingCaption.anchoredPosition=new Vector2(_viewWidth*.07f,-_viewHeight*.09f);Move(_openingCaption,"skipOpening",_viewWidth*.93f-156,_viewHeight*.91f-61,130,36);
            Move(_hud,"map",_viewWidth<=650?10:25,_viewHeight-(_viewWidth<=650?84:60),120,36);
        }
    }
}
