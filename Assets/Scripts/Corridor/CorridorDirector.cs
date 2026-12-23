using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace University.Corridor
{
    public sealed class CorridorDirector : MonoBehaviour
    {
        [SerializeField] TMP_FontAsset interfaceFont;
        public CorridorModel Model { get; private set; }
        public CorridorUI UI { get; private set; }
        CorridorPanel _returnPanel=CorridorPanel.None;
        string _pressed,_slider;
        bool _keyboardGesture;

        void Start()
        {
            if(!interfaceFont){Debug.LogError("循光关未配置中文SDF字体。",this);enabled=false;return;}
            Model=new CorridorModel();UI=new CorridorUI(transform,interfaceFont);UI.Refresh(Model,0);
        }
        void OnDestroy(){UI?.Dispose();}
        void OnDisable(){if(Model!=null&&Model.Running)Model.SetPaused(true);_pressed=_slider=null;}
        void OnEnable(){if(UI!=null&&Model!=null&&Model.Running&&Model.Route==null)Open(CorridorPanel.Pause);}
        void OnApplicationFocus(bool focus)
        {
            if(!focus&&Model!=null&&Model.Running&&Model.Route==null&&UI.Panel==CorridorPanel.None)Open(CorridorPanel.Pause);
        }
        public void Open(CorridorPanel panel)
        {
            Model.SetPaused(panel!=CorridorPanel.None);
            _pressed=_slider=null;_keyboardGesture=false;UI.Show(panel,Model);
        }
        public void Command(string id)
        {
            var panel=UI.Panel;
            if(id=="menu"){Open(CorridorPanel.Pause);return;}
            if(id=="records") { _returnPanel=panel;Open(CorridorPanel.Records);return; }
            if(id=="primary")
            {
                switch(panel)
                {
                    case CorridorPanel.Welcome:Model.Start();Open(CorridorPanel.None);break;
                    case CorridorPanel.Pause:Open(CorridorPanel.None);break;
                    case CorridorPanel.Help:Open(_returnPanel);break;
                    case CorridorPanel.Records:Open(_returnPanel);break;
                    case CorridorPanel.Restart:Open(_returnPanel);break;
                    case CorridorPanel.Exit:_returnPanel=CorridorPanel.Exit;Open(CorridorPanel.Records);break;
                }
                return;
            }
            if(id=="secondary")
            {
                if(panel==CorridorPanel.Restart){Model.Reset();Model.Start();Open(CorridorPanel.None);return;}
                _returnPanel=panel;Open(CorridorPanel.Help);return;
            }
            if(id=="tertiary"){_returnPanel=panel;Open(CorridorPanel.Restart);return;}
            if(!Model.CanPlay)return;
            if(id=="release")Model.Interact();
            if(id=="undo")Model.Undo();
            if((id=="minus"||id=="plus")&&Model.Editing>=0)
            {
                var m=Model.Mirrors[Model.Editing];Model.Adjust(m.X,m.Angle+(id=="minus"?-1:1));Model.Commit();
            }
        }
        public void DragSlider(string id,Vector2 screen)
        {
            if(!Model.CanPlay||Model.Editing<0)return;
            var m=Model.Mirrors[Model.Editing];
            if(id=="angle")Model.Adjust(m.X,UI.SliderValue(UI.AngleTrack,screen)*359.999f);
            if(id=="position"&&m.Cart)Model.Adjust(Mathf.Lerp(m.Min,m.Max,UI.SliderValue(UI.PositionTrack,screen)),m.Angle);
        }
        void Update()
        {
            if(UI==null)return;
            var input=ReadInput();
            float remaining=Mathf.Min(Time.unscaledDeltaTime,.05f);
            while(remaining>0){float dt=Mathf.Min(remaining,1f/120);Model.Tick(dt,input);remaining-=dt;}
            if(Model.Route!=null&&UI.Panel==CorridorPanel.None)Open(CorridorPanel.Exit);
            UI.Refresh(Model,Time.unscaledDeltaTime);
        }
        CorridorModel.Input ReadInput()
        {
            var input=new CorridorModel.Input();var k=Keyboard.current;var mouse=Mouse.current;
            if(k!=null)
            {
                if(k.escapeKey.wasPressedThisFrame||k.pKey.wasPressedThisFrame)
                {
                    if(UI.Panel==CorridorPanel.None)Open(CorridorPanel.Pause);
                    else if(UI.Panel==CorridorPanel.Pause)Open(CorridorPanel.None);
                    else if(UI.Panel!=CorridorPanel.Welcome&&UI.Panel!=CorridorPanel.Exit)Command("primary");
                    return input;
                }
                if(k.jKey.wasPressedThisFrame)
                {
                    if(UI.Panel==CorridorPanel.None)Command("records");
                    else if(UI.Panel==CorridorPanel.Records)Command("primary");
                    return input;
                }
                if(UI.Panel==CorridorPanel.None)
                {
                    if(k.fKey.wasPressedThisFrame)Model.Interact();
                    if(k.spaceKey.wasPressedThisFrame)Model.Jump();
                    if(k.zKey.wasPressedThisFrame)Model.Undo();
                    input.Horizontal=((k.dKey.isPressed||k.rightArrowKey.isPressed)?1:0)-((k.aKey.isPressed||k.leftArrowKey.isPressed)?1:0);
                    input.Vertical=((k.sKey.isPressed||k.downArrowKey.isPressed)?1:0)-((k.wKey.isPressed||k.upArrowKey.isPressed)?1:0);
                    input.Rotation=(k.eKey.isPressed?1:0)-(k.qKey.isPressed?1:0);input.Slow=k.leftShiftKey.isPressed||k.rightShiftKey.isPressed;
                }
            }
            bool gesture=Model.CanPlay&&Model.Editing>=0&&(input.Rotation!=0||(Model.Mirrors[Model.Editing].Cart&&input.Horizontal!=0));
            if(_keyboardGesture&&!gesture)Model.Commit();_keyboardGesture=gesture;
            if(mouse!=null)
            {
                var p=mouse.position.ReadValue();string hover=UI.ButtonAt(p);
                if(mouse.leftButton.wasPressedThisFrame)
                {
                    _pressed=hover;
                    if(UI.Toolbar.gameObject.activeInHierarchy)
                    {
                        if(UI.Hit(UI.AngleTrack,p))_slider="angle";
                        else if(UI.Hit(UI.PositionTrack,p))_slider="position";
                    }
                }
                if(_slider!=null&&mouse.leftButton.isPressed){DragSlider(_slider,p);input=default;}
                if(mouse.leftButton.wasReleasedThisFrame)
                {
                    string clicked=_pressed;bool wasSlider=_slider!=null;_pressed=_slider=null;
                    if(wasSlider)Model.Commit();else if(clicked!=null&&hover==clicked)Command(clicked);
                }
                UI.Hover(hover,_pressed);
            }
            if(UI.Panel!=CorridorPanel.None||Model.Route!=null)return default;
            return input;
        }
    }
}
