using UnityEngine;
using TMPro;

namespace University.MoonV15
{
    public sealed partial class MoonUI
    {
        float _pixelScale=1,_viewWidth=1120,_viewHeight=680;
        int _screenWidth=-1,_screenHeight=-1;
        static void SetRect(RectTransform rt,float x,float y,float w,float h){rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);}
        void Move(Transform parent,string name,float x,float y,float w,float h)
        {var child=parent.Find(name) as RectTransform;if(child)SetRect(child,x,y,w,h);}
        void FontSize(Transform parent,string name,float size){var t=parent.Find(name)?.GetComponent<TextMeshProUGUI>();if(t)t.fontSize=size;}
        void RefreshLayout()
        {
            if(_screenWidth==Screen.width&&_screenHeight==Screen.height&&Mathf.Abs(_pixelScale-Root.lossyScale.x)<.0001f)return;
            _screenWidth=Screen.width;_screenHeight=Screen.height;_pixelScale=Mathf.Max(.01f,Root.lossyScale.x);_viewWidth=1120*_pixelScale;_viewHeight=680*_pixelScale;
            foreach(var rt in new[]{_hud,_overlay,_transition}){rt.localScale=Vector3.one/_pixelScale;rt.sizeDelta=new Vector2(_viewWidth,_viewHeight);}
            float w=_viewWidth,h=_viewHeight;bool compact=w<=900,small=w<=650;float left=small?12:compact?20:28,right=left,top=small?12:compact?19:27;
            Move(_hud,"Eyebrow",left,top,350,18);Move(_hud,"Date",left,top+26,600,36);Move(_hud,"Location",left,top+64,400,21);Move(_hud,"Weather",left,top+91,100,21);Move(_hud,"TimeSpeed",left+91,top+92,260,20);
            FontSize(_hud,"Date",small?14:compact?20:23);FontSize(_hud,"Eyebrow",small?8:10);FontSize(_hud,"Location",small?9:12);FontSize(_hud,"Weather",small?9:12);FontSize(_hud,"TimeSpeed",small?8:11);
            if(small){Move(_hud,"Date",left,top+17,350,25);Move(_hud,"Location",left,top+44,350,18);Move(_hud,"Weather",left,top+65,180,18);Move(_hud,"TimeSpeed",left,top+84,260,18);}
            float regionW=small?153:compact?207:232,regionX=w-right-regionW,regionY=small?49:compact?83:99;
            Move(_hud,"menu",w-(small?12:compact?20:26)-65,small?10:compact?18:24,65,36);
            Move(_hud,"Objective",regionX,regionY,regionW-55,20);Move(_hud,"TargetState",w-right-82,regionY,82,20);
            float moonSize=small?34:compact?46:53;Move(_hud,"Moon-0-0",regionX+moonSize*.0667f,regionY+27+moonSize*.0667f,moonSize*.8667f,moonSize*.8667f);
            Move(_hud,"TargetName",regionX+moonSize+10,regionY+30,regionW-moonSize-10,25);Move(_hud,"TargetDescription",regionX+moonSize+10,regionY+62,regionW-moonSize-10,44);FontSize(_hud,"TargetName",small?11:compact?14:16);FontSize(_hud,"TargetDescription",small?9:11);
            float recordY=regionY+(small?80:compact?96:107);Move(_hud,"RecordName",regionX,recordY,regionW-40,20);Move(_hud,"Progress",w-right-57,recordY,57,20);Move(_hud,"records",regionX,recordY-5,regionW,64);
            float dotSize=small?16:compact?21:23,gap=small?8:compact?10:13;for(int i=0;i<6;i++){var r=_dotBorders[i].rectTransform;SetRect(r,regionX+i*(dotSize+gap),recordY+26,dotSize+4,dotSize+4);SetRect(_dots[i].rectTransform,3,3,dotSize-2,dotSize-2);}
            _roof.sizeDelta=_scope.sizeDelta=new Vector2(w,h);Move(_roof,"Movement",w/2-350,h-50,700,22);Move(_roof,"end",w-right-220,h-85,220,42);Move(_roof,"NightHint",w-right-270,h-38,270,20);
            Move(_scope,"ZoomLabel",w/2-140,h-126,280,23);Move(_scope,"Zoom",w/2-140,h-91,280,4);Move(_scope,"zoom",w/2-148,h-102,296,27);Move(_scope,"interact",w/2-168.5f,h-66,75.3f,43);Move(_scope,"shutter",w/2-79.2f,h-66,132,43);Move(_scope,"wait",w/2+66.8f,h-66,101.7f,43);
            SetRect(_receipt,w-right-222,compact?280:320,222,247);SetRect(_noticeBox,w/2-258,h*.1f,516,46);
            // The intro is a CSS-pixel layout, vertically centred inside the fitted stage.
            _intro.sizeDelta=new Vector2(w,h);Move(_intro,"IntroShade",0,0,w,h);float ix=w*.07f,iy=(h-332.5f)/2;
            Move(_intro,"Eyebrow",ix,iy,520,20);Move(_intro,"Title",ix,iy+26.3f,600,54);Move(_intro,"Lead",ix,iy+101.3f,520,36);Move(_intro,"Description",ix,iy+146.3f,520,59);Move(_intro,"Keys",ix,iy+216.6f,520,22);Move(_intro,"begin",ix,iy+260.6f,159,40);Move(_intro,"Meta",ix,iy+315.5f,560,20);
            _pause.sizeDelta=new Vector2(w,h);Move(_pause,"Title",w/2-200,h/2-90,400,55);Move(_pause,"Copy",w/2-200,h/2-28,400,30);Move(_pause,"resume",w/2-70,h/2+17,140,41);
            Move(_transition,"Eyebrow",w/2-400,h/2-80,800,30);Move(_transition,"Date",w/2-460,h/2-40,920,60);Move(_transition,"Target",w/2-400,h/2+35,800,45);
            _revision=-1;
        }
        Vector2 PixelPoint(Vector2 screen){RectTransformUtility.ScreenPointToLocalPointInRectangle(_hud,screen,null,out var p);return new Vector2(p.x,-p.y);}
    }
}
