using UnityEngine;

namespace University.Factory
{
    public sealed partial class FactoryUI
    {
        RectTransform _terminalBootRoot;
        CanvasGroup _terminalBootFade;
        FactoryPanel _bootPanel=(FactoryPanel)(-1);
        float _terminalBootTime=.32f;

        void ConfigureTerminalBoot()
        {
            _terminalBootRoot=Make(Modal,"TerminalBoot",1600,900,0,0);
            Sheet.SetParent(_terminalBootRoot,false);
            _terminalBootFade=_terminalBootRoot.gameObject.AddComponent<CanvasGroup>();
        }
        // Invert cubic-bezier(.2,.8,.2,1)'s x to reproduce the CSS easing, not a linear lerp.
        static float TerminalBootEase(float time)
        {
            float low=0,high=1,t=0;
            for(int i=0;i<16;i++)
            {
                t=(low+high)*.5f;float u=1-t;
                float x=3*u*u*t*.2f+3*u*t*t*.2f+t*t*t;
                if(x<time)low=t;else high=t;
            }
            float v=1-t;return 3*v*v*t*.8f+3*v*t*t+t*t*t;
        }
        void UpdateTerminalBoot(FactorySession s,float dt)
        {
            if(!_skin)return;
            bool entering=s.Panel==FactoryPanel.Terminal&&_bootPanel!=FactoryPanel.Terminal&&_bootPanel!=FactoryPanel.Manual;
            _bootPanel=s.Panel;
            if(entering)_terminalBootTime=0;
            else _terminalBootTime=Mathf.Min(.32f,_terminalBootTime+Mathf.Max(0,dt));
            bool active=s.Panel==FactoryPanel.Terminal&&_terminalBootTime<.32f;
            // A separate parent keeps layout/CRT control transforms independent of the animation.
            var size=Modal.rect.size;
            var center=Sheet.anchoredPosition+new Vector2(Sheet.rect.width*.5f,-Sheet.rect.height*.5f);
            _terminalBootRoot.sizeDelta=size;
            _terminalBootRoot.pivot=new Vector2(center.x/size.x,1+center.y/size.y);
            _terminalBootRoot.anchoredPosition=center;
            float time=active?_terminalBootTime/.32f:1;
            float eased=time<=0?0:time>=1?1:TerminalBootEase(time);
            _terminalBootRoot.localScale=new Vector3(Mathf.Lerp(.96f,1,eased),Mathf.Lerp(.04f,1,eased),1);
            // CSS opacity reaches 1 at the 45% keyframe with the same timing function.
            _terminalBootFade.alpha=time<=0?0:time>=.45f?1:TerminalBootEase(time/.45f);
        }
    }
}
