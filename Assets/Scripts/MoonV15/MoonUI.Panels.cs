using System;
using University.Moon;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace University.MoonV15
{
    public sealed partial class MoonUI
    {
        bool _paperMode;float _bodyHeight;TextMeshProUGUI _titleInput;
        TextMeshProUGUI Text(string text,float x,float y,float w,float h,float size=14,bool bold=false,Color? color=null)=>Label(_content,"Copy",text,new Rect(x,y,w,h),size,color??PaperInk,TextAlignmentOptions.TopLeft,bold);
        void PaperButton(string id,string text,float x,float y,float w,bool primary=false,bool enabled=true)=>Button(_content,id,text,new Rect(x,y,w,40),primary,true,enabled,"modal");
        void RebuildModal()
        {
            _controls.RemoveAll(c=>c.Group=="modal");if(_modal){_modal.gameObject.SetActive(false);MoonGraphic.Release(_modal.gameObject);}_modal=_content=_viewport=null;_titleInput=null;
            if(_model.Panel=="")return;
            string title="";float height=400;switch(_model.Panel){case "schedule":title="收好今晚的观测";height=450;break;case "menu":title="观测暂歇";height=250;break;case "help":title="这一组月亮，怎么留下来";height=550;break;case "records":title="先把这些夜晚收好";height=Mathf.Min(620,340+Mathf.Ceil(_model.Photos.Count/4f)*250);break;case "photo":title="第 "+(_model.Photo(_model.PhotoId)?.day??0)+" 天的照片";height=620;break;case "assembly":title="把这些夜晚放在一起";height=620;break;case "work":title="这些夜晚，终于放在了一起";height=620;break;case "reset":title="重新开始这段观测？";height=250;break;case "exit":title="离开屋顶";height=330;break;}
            height=Mathf.Min(height,_viewHeight-60);_modal=Rect(_overlay,"Modal",new Rect(0,0,_viewWidth,_viewHeight));Paint(_modal,ColorOf("07141bbc"));float top=(_viewHeight-height)/2;var sheet=Rect(_modal,"Sheet",new Rect((_viewWidth-900)/2,top,900,height));Paint(sheet,Paper,true);
            _viewport=Rect(sheet,"ScrollViewport",new Rect(1,1,898,height-2));_viewport.gameObject.AddComponent<RectMask2D>();_content=Rect(_viewport,"ScrollContent",new Rect(30,26,838,height-54));
            Text(title,0,0,620,40,24);var close=Button(_content,"close",_model.Panel=="assembly"?"暂时收起 · Esc":_model.Panel=="work"?"回到屋顶 · Esc":"返回 · Esc",new Rect(760,0,78,37),false,true,true,"modal");close.Rect.GetComponentInChildren<TextMeshProUGUI>().fontSize=11;
            Paint(Rect(_content,"HeaderRule",new Rect(0,52,838,1)),ColorOf("758f7938"));_bodyHeight=130;
            switch(_model.Panel){case "schedule":Schedule();break;case "menu":Menu();break;case "help":Help();break;case "records":Records();break;case "photo":ViewPhoto();break;case "assembly":Assembly();break;case "work":WorkView();break;case "reset":Text("清空本版保存在本机的照片和进度。其他关卡的记录保留。",0,74,838,40);PaperButton("resetConfirm","重新开始本版",0,129,160,true);_bodyHeight=190;break;case "exit":Exit();break;}
            _bodyHeight=Mathf.Max(_bodyHeight,height-54);_content.sizeDelta=new Vector2(838,_bodyHeight);_maxScroll=Mathf.Max(0,_bodyHeight+52-(height-2));_scroll=Mathf.Clamp(_scroll,0,_maxScroll);_content.anchoredPosition=new Vector2(30,-26+_scroll);
            if(_maxScroll>0){var bar=Rect(sheet,"Scrollbar",new Rect(890,10,3,height-20));Paint(bar,ColorOf("a6ac9380"));}
            _transition.SetAsLastSibling();
        }
        void Schedule()
        {
            Layer(_content,"Moon-"+_model.S.index+"-0",new Rect(8,80,95,95));Text("第 "+_model.Day+" 天 · "+_model.Clock,136,75,690,22,11,color:ColorOf("647d6c"));Text(_model.Visit.name,136,102,690,38,24);bool got=_model.S.accepted[_model.S.index];Text(got?"已经留下可用的目标照片。":"本次目标还没有可用照片，已有试拍与随记会保留。",136,147,690,42);
            Paint(Rect(_content,"Weather",new Rect(0,204,838,91)),ColorOf("d9d7c4"));Paint(Rect(_content,"WeatherAccent",new Rect(0,204,3,91)),ColorOf("88946d"));Text(_model.WeatherLabel,18,220,802,24,14,true);Text(_model.Forecast,18,249,802,40);
            PaperButton("close","回去继续观察",0,317,135);PaperButton(got?"advance":"defer",got?(_model.S.index==5?"带回照片，开始整理":"收好照片，进入下一次观测"):"改日再来 · 保留当前目标",149,317,260,true);Text(got?"六种月相全部拍到后，再亲手整理照片。":"改期后日期向前推进，当前目标与已有照片保留。",0,366,838,22,11,color:ColorOf("62746a"));_bodyHeight=395;
        }
        void Menu(){Text("观测时间已暂停，照片与进度会在本机保存。",0,74,838,28);PaperButton("resume","继续观察",0,118,110,true);PaperButton("help","操作说明",124,118,110);Text("正后方行走镜头 15 · WASD 行走 / F 设备或出口 / 空格拍摄 / T 等待 / J 记录 / N 结束当晚 / P 暂停",0,174,838,25,11,color:ColorOf("62746a"));_bodyHeight=202;}
        void Help()
        {
            Paint(Rect(_content,"PaperText",new Rect(0,74,838,375)),ColorOf("d8d6bf"),true);
            Text("计划拍下六种代表性的月相，再亲手整理成一组变化作品。\n\n屋顶：W / S 向画面深处或后退，A / D 左右移动；也可以点击可见屋面前往。M 查看屋顶地图。走近固定设备按 F。\n目镜：拖动或 WASD 移动视野；滚轮或底部滑条调整倍率。\n中央框内是照片范围，尽量留下完整、大小合适的月亮。\n\n空格拍摄，T 长按加快等待。J 查看记录袋。\n三个观测区面向同一片天空，楼体遮挡、照明灯和设备转向范围各不相同；云和时间始终共享。可以试拍，照片会留下结果。\n「收起设备」可以继续观察、改期，拍到目标后也能前往下一次观察。\n\n前五次只收照片，最后才整理。每张照片保留拍摄日期和实际构图。",22,92,794,350,14);
            Text("日期、月相、天空运动和天气均为压缩示意；完整变化以六个代表阶段表达，不包含不可见的新月照片。本版不需要调焦或填写数值。",0,467,838,46,12,color:ColorOf("62746a"));_bodyHeight=520;
        }
        float Polaroid(MoonPhoto photo,float x,float y,float w,bool tray)
        {
            float imageHeight=(w-16)*410/500;float h=imageHeight+(tray?53:94);var card=Rect(_content,"Photo"+photo.id,new Rect(x,y,w,h));Paint(card,ColorOf("ded4bb"));Image(card,"Image",new Rect(8,8,w-16,imageHeight),PhotoTexture(photo));Label(card,"Date","第 "+photo.day+" 天 · "+photo.time,new Rect(11,imageHeight+16,w-22,22),12,ColorOf("34382f"));if(!tray)Label(card,"Reason",photo.good?MoonModel.Visits[photo.index].name:photo.reason,new Rect(11,imageHeight+42,w-22,45),11,ColorOf("5c6258"));
            if(_model.Selected==photo.id){var outline=card.gameObject.AddComponent<Outline>();outline.effectColor=Gold;outline.effectDistance=new Vector2(3,3);}
            _controls.Add(new Control{Id=(tray?"pick:":"photo:")+photo.id,Rect=card,Group="modal"});return h;
        }
        void Records()
        {
            Text("这里只翻看照片。六种月相都拍到后，再把它们铺到桌上整理。",0,74,838,30,12,color:ColorOf("62746a"));float y=122;
            if(_model.Photos.Count==0){Text("还没有照片。屋顶的设备已经准备好了。",0,y,838,30,12,color:ColorOf("62746a"));y+=52;}else{float h=0;for(int i=0;i<_model.Photos.Count;i++){int col=i%4,row=i/4;h=Polaroid(_model.Photos[i],col*213.25f,y+row*265,198.25f,false);}y+=Mathf.Ceil(_model.Photos.Count/4f)*(h+15);}
            if(_model.All){PaperButton("assembly","去整理桌",0,y,120,true);y+=58;}Text("现场随记",0,y,838,25,14);y+=42;foreach(var log in _model.Logs){Text(log.date,0,y,838,22,11,color:ColorOf("506c5a"));var label=Text(log.text,0,y+25,838,64,14,color:ColorOf("4b6258"));label.ForceMeshUpdate();float h=Mathf.Max(28,label.preferredHeight);label.rectTransform.sizeDelta=new Vector2(838,h);y+=h+42;Paint(Rect(_content,"Rule",new Rect(0,y,838,1)),ColorOf("a6ac93"));y+=14;}_bodyHeight=y+10;
        }
        void ViewPhoto(){var p=_model.Photo(_model.PhotoId);if(p==null)return;Image(_content,"LargePhoto",new Rect(0,74,838,687.16f),PhotoTexture(p));Text(p.good?MoonModel.Visits[p.index].name:p.reason,0,779,838,47);PaperButton("records","回到记录袋",0,838,150);_bodyHeight=900;}
        void Assembly()
        {
            Text("选择照片，再点击位置，或直接拖动。桌上的照片也可以互换；点击「收回」可放回记录袋。",0,74,838,40,12,color:ColorOf("62746a"));
            var desk=Rect(_content,"Desk",new Rect(0,125,838,600));Paint(desk,ColorOf("36433f"),true);_titleInput=Label(desk,"WorkTitle",_model.S.title,new Rect(20,20,798,43),23,ColorOf("eee9d8"),TextAlignmentOptions.Midline);_controls.Add(new Control{Id="title",Rect=_titleInput.rectTransform,Group="modal"});Paint(Rect(desk,"TitleLine",new Rect(20,64,798,1)),ColorOf("91a09a"));
            float slotW=(798-40)/3;float photoHeight=(slotW-28)*410/500;float slotH=photoHeight+98;float deskHeight=85+slotH*2+20+20;desk.sizeDelta=new Vector2(838,deskHeight);
            for(int i=0;i<6;i++){
                int col=i%3,row=i/3;float x=20+col*(slotW+20),y=85+row*(slotH+20);var slot=Rect(desk,"Slot"+i,new Rect(x,y,slotW,slotH));Paint(slot,ColorOf("91a09a"));Paint(Rect(slot,"Inner",new Rect(1,1,slotW-2,slotH-2)),ColorOf("2a3734"));Label(slot,"Index",(i+1).ToString("00"),new Rect(8,8,slotW-16,20),11,ColorOf("cbd0bb"),TextAlignmentOptions.Top);var p=_model.Photo(_model.S.slots[i]);
                if(p!=null){Paint(Rect(slot,"PhotoBorder",new Rect(8,34,slotW-16,photoHeight+12)),ColorOf("ded4bb"));Image(slot,"Photo",new Rect(14,40,slotW-28,photoHeight),PhotoTexture(p));Label(slot,"Date","第 "+p.day+" 天 · "+p.time,new Rect(8,photoHeight+59,slotW-16,20),12,ColorOf("d5d9c8"),TextAlignmentOptions.Top);}
                else Label(slot,"Empty","把一张照片放在这里",new Rect(8,101,slotW-16,30),12,ColorOf("bbc6bd"),TextAlignmentOptions.Top);
                _controls.Add(new Control{Id="slot:"+i,Rect=slot,Group="modal"});if(p!=null){var b=Button(slot,"return:"+i,"收回",new Rect((slotW-58)/2,photoHeight+80,58,22),false,true,true,"modal");b.Rect.GetComponentInChildren<TextMeshProUGUI>().fontSize=11;if(_model.Selected==p.id){var o=slot.gameObject.AddComponent<Outline>();o.effectDistance=new Vector2(3,3);o.effectColor=Gold;}}
            }
            bool ok=_model.AssemblyCheck(out var info);float bottom=125+deskHeight;Text(info,0,bottom+16,838,46,14,color:ColorOf("526a46"));Text("记录袋里，还有这些照片",0,bottom+84,838,25,14);float ty=bottom+125;var tray=_model.Tray();float ph=0;for(int i=0;i<tray.Count;i++)ph=Polaroid(tray[i],i%5*170.6f,ty+i/5*180,155.6f,true);ty+=tray.Count==0?40:Mathf.Ceil(tray.Count/5f)*(ph+15);if(tray.Count==0)Text("照片都已经摆在桌上，可以继续交换位置。",0,bottom+125,838,30,12,color:ColorOf("62746a"));Text("将从所选实拍照片中提取月亮，叠印到一张连续的夜空里。原始照片保留。",0,ty+15,610,44,12,color:ColorOf("62746a"));PaperButton("finish","叠印，留下这组月亮",640,ty+15,198,true,ok);_bodyHeight=ty+80;
        }
        void WorkView()
        {
            if(!Work&&_model.AssemblyCheck(out _))BuildWork();if(Work)Image(_content,"FinalWork",new Rect(0,74,838,512.1f),Work);
            Text("从第一次的弯月，到最后一次的细弧。你拍下的六个月亮，终于在同一片夜空里相遇。",0,605,838,50);PaperButton("close","收好作品，回到屋顶",0,670,190,true);PaperButton("download","保存我的月相作品",204,670,180);PaperButton("rearrange","再调整一下排列",398,670,170);PaperButton("records","翻看观测记录",582,670,155);Text("可以继续在场景里活动。走到公共平台的楼梯口，按 F 离开屋顶，结束关卡。",0,728,838,30,12,color:ColorOf("62746a"));_bodyHeight=780;
        }
        void Exit(){Text("把这些夜晚，带回生活里。",0,74,838,35,22);Text("月相作品与观测记录已经保存。本关完成，接下来衔接后续剧情。",0,120,838,40);PaperButton("close","返回屋顶继续试玩",0,180,180);PaperButton("work","再看看月相作品",194,180,170);Text("此处为原型的后续流程接口，尚未接入其他关卡。",0,239,838,28,11,color:ColorOf("62746a"));_bodyHeight=280;}
        public void UpdateTitle(){if(_titleInput)_titleInput.text=_model.S.title;}
        public void BuildWork()
        {
            InvalidateWork();var baseLayer=_skin.Find("WorkBase");int bx=Mathf.RoundToInt(baseLayer.UV.x*_skin.Atlas.width),by=Mathf.RoundToInt(baseLayer.UV.y*_skin.Atlas.height);var result=new Texture2D(1800,1100,TextureFormat.RGB24,false);var pixels=_skin.Atlas.GetPixels(bx,by,1800,1100);
            for(int i=0;i<6;i++){
                var photo=_model.Photo(_model.S.slots[i]);var image=PhotoTexture(photo);if(!image)throw new InvalidOperationException("照片图像缺失，原始记录未修改。");var pp=image.GetPixels();int cx=175+i*290,cy=Mathf.RoundToInt(645-Mathf.Sin(i/5f*Mathf.PI)*225);
                for(int yy=-101;yy<=101;yy++)for(int xx=-101;xx<=101;xx++){if(xx*xx+yy*yy>101*101)continue;float u=(photo.cropX+xx/101f*photo.cropRX)/image.width,v=1-(photo.cropY+yy/101f*photo.cropRY)/image.height;int sx=Mathf.Clamp(Mathf.FloorToInt(u*image.width),0,image.width-1),sy=Mathf.Clamp(Mathf.FloorToInt(v*image.height),0,image.height-1);var color=pp[sy*image.width+sx];int x=cx+xx,y=1099-cy-yy;if(x<0||x>=1800||y<0||y>=1100)continue;int n=y*1800+x;Color old=pixels[n];pixels[n]=new Color(1-(1-old.r)*(1-color.r),1-(1-old.g)*(1-color.g),1-(1-old.b)*(1-color.b),1);}
            }
            result.SetPixels(pixels);result.Apply();Work=RenderWorkText(result);MoonGraphic.Release(result);
        }
        Texture2D RenderWorkText(Texture2D background)
        {
            var root=new GameObject("MoonWorkExport",typeof(RectTransform),typeof(Canvas));root.hideFlags=HideFlags.HideAndDontSave;root.layer=31;var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var rect=(RectTransform)root.transform;rect.sizeDelta=new Vector2(1800,1100);var back=Image(rect,"Work",new Rect(0,0,1800,1100),background);back.gameObject.layer=31;
            Action<string,float,float,float,Color> label=(text,y,h,size,color)=>{var t=Label(rect,"Caption",text,new Rect(0,y,1800,h),size,color,TextAlignmentOptions.Top);t.gameObject.layer=31;};
            label(string.IsNullOrWhiteSpace(_model.S.title)?"这些夜晚的月亮":_model.S.title.Trim(),70,53,38,ColorOf("e1d7bd"));label("不同的夜晚，同一片天空",135,30,17,ColorOf("a2b8c6"));
            for(int i=0;i<6;i++){var p=_model.Photo(_model.S.slots[i]);float y=645-Mathf.Sin(i/5f*Mathf.PI)*225;var t=Label(rect,"Date","第 "+p.day+" 天",new Rect(175+i*290-140,y+124,280,29),16,ColorOf("c6d0d1"),TextAlignmentOptions.Top);t.gameObject.layer=31;t=Label(rect,"Time",p.time,new Rect(175+i*290-140,y+151,280,24),13,ColorOf("839aa9"),TextAlignmentOptions.Top);t.gameObject.layer=31;}
            var dates=new HashSet<int>();foreach(var p in _model.Photos)dates.Add(p.day);label(dates.Count+" 个到场日期 / "+_model.Photos.Count+" 次快门 / 6 个月相",1015,30,17,ColorOf("9bafba"));label("月亮取自你的原始照片 · 位置与大小经过对齐，时间以叠印形式呈现",1054,23,12,ColorOf("718895"));
            var go=new GameObject("WorkCamera",typeof(Camera));go.hideFlags=HideFlags.HideAndDontSave;var camera=go.GetComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=550;camera.aspect=1800f/1100;camera.transform.position=new Vector3(0,0,-10);camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.allowHDR=false;camera.allowMSAA=false;canvas.worldCamera=camera;
            var rt=RenderTexture.GetTemporary(1800,1100,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var prev=RenderTexture.active;
            try{camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var tex=new Texture2D(1800,1100,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1800,1100),0,0);tex.Apply();return tex;}
            finally{RenderTexture.active=prev;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);root.SetActive(false);go.SetActive(false);MoonGraphic.Release(root);MoonGraphic.Release(go);}
        }
    }
}
