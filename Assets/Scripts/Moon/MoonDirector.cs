using System;
using System.IO;
using System.Threading.Tasks;
using Unity.Profiling;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace University.Moon
{
    public sealed class MoonDirector : MonoBehaviour
    {
        [SerializeField] TMP_FontAsset interfaceFont;
        [SerializeField] MoonSkin prototypeSkin;
        [SerializeField] UnityEvent onCompleted=new UnityEvent();
        public MoonModel Model {get;private set;}
        public MoonUI UI {get;private set;}
        Keyboard _keyboard;bool _focusLost;float _saveTimer;bool _errorReported;
        Task _autoSaveTask;static int _previousFrameRate;static bool _ownsFrameRate;
        static readonly ProfilerMarker SaveMarker=new ProfilerMarker("Moon.Save");
        static readonly ProfilerMarker AutoSaveMarker=new ProfilerMarker("Moon.AutoSaveQueue");
        void OnEnable()
        {
            // OnEnable can also be sent during an Editor script reload; never own editor-only pacing.
            if(!Application.isPlaying)return;
            // Scope pacing to this standalone scene; do not mutate team Quality/Player settings.
            if(!_ownsFrameRate&&(Application.targetFrameRate<0||Application.targetFrameRate>60)){_previousFrameRate=Application.targetFrameRate;Application.targetFrameRate=60;_ownsFrameRate=true;}
        }
        void RestoreFrameRate(){if(_ownsFrameRate&&Application.targetFrameRate==60)Application.targetFrameRate=_previousFrameRate;_ownsFrameRate=false;}
        public static string SavePath=>Path.Combine(Application.isEditor?Path.GetFullPath("Library"):Application.persistentDataPath,"University-Moon-v5.json");
        void Start()
        {
            if(!interfaceFont||!prototypeSkin){Debug.LogError("大三B未配置字体或v5图集。",this);enabled=false;return;}
            Model=new MoonModel();Restore();UI=new MoonUI(transform,interfaceFont,prototypeSkin,Model);UI.Command=Command;Model.Capture=Capture;Model.Changed=Save;Model.Completed=()=>onCompleted.Invoke();
        }
        void Unsubscribe(){if(_keyboard!=null)_keyboard.onTextInput-=TextInput;_keyboard=null;}
        void OnDisable(){Unsubscribe();UI?.ClearInput();if(Model!=null)Save();RestoreFrameRate();}
        void OnDestroy(){Unsubscribe();UI?.Dispose();}
        void OnApplicationQuit(){Save();}
        void OnApplicationFocus(bool focus){_focusLost=!focus;if(!focus){UI?.ClearInput();if(Model!=null&&Model.S.started){Model.S.paused=true;Model.Touch();Save();}}}
        void Capture(MoonPhoto photo)
        {
            var texture=MoonGraphic.CapturePhoto(prototypeSkin,Model);photo.data=Convert.ToBase64String(texture.EncodeToJPG(84));UI.SetPhotoTexture(photo,texture);
        }
        public void Save()
        {
            if(Model==null)return;
            using(SaveMarker.Auto())
            {
                CompleteAutoSave(true);
                try{WriteSave(SavePath,Snapshot());_errorReported=false;}
                catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){ReportSaveError(e);}
            }
        }
        string Snapshot()=>JsonUtility.ToJson(new MoonSave{state=Model.S,photos=Model.Photos,logs=Model.Logs});
        static void WriteSave(string path,string data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path+".tmp",data,System.Text.Encoding.UTF8);
            if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
        }
        void ReportSaveError(Exception e){if(!_errorReported){_errorReported=true;Debug.LogWarning("大三B进度未能写入磁盘，当前现场仍保留："+e.Message,this);}}
        void CompleteAutoSave(bool wait)
        {
            if(_autoSaveTask==null||(!wait&&!_autoSaveTask.IsCompleted))return;
            try{_autoSaveTask.GetAwaiter().GetResult();_errorReported=false;}
            catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){ReportSaveError(e);}
            finally{_autoSaveTask=null;}
        }
        void QueueAutoSave()
        {
            using(AutoSaveMarker.Auto())
            {
                CompleteAutoSave(false);if(_autoSaveTask!=null)return;
                // Snapshot Unity-owned state here; background work touches immutable strings/files only.
                string path=SavePath,data=Snapshot();_autoSaveTask=Task.Run(()=>WriteSave(path,data));
            }
        }
        void Restore()
        {
            try{
                if(!File.Exists(SavePath))return;var save=JsonUtility.FromJson<MoonSave>(File.ReadAllText(SavePath,System.Text.Encoding.UTF8));var s=save?.state;
                if(s==null||save.photos==null||s.accepted==null||s.accepted.Length!=6||s.slots==null||s.slots.Length!=6||s.views==null||s.views.Length!=3||s.index<0||s.index>=6)return;
                foreach(var v in s.views)if(v==null)return;
                s.started=false;s.paused=false;s.velocity=0;Model.S=s;Model.Photos=save.photos;Model.Logs=save.logs??new System.Collections.Generic.List<MoonLog>();Model.Tell("找到了上次保留的照片与进度。");
            }catch(Exception e) when(e is IOException||e is ArgumentException||e is UnauthorizedAccessException){Debug.LogWarning("大三B进度读取失败，保留原文件并从新现场开始："+e.Message,this);}
        }
        void TextInput(char c)
        {
            if(UI==null||!UI.TitleEditing||Model.Panel!="assembly")return;string text=Model.S.title;
            if(c=='\b'){if(text.Length>0)text=text.Substring(0,text.Length-1);}else if(!char.IsControl(c)&&text.Length<30)text+=c;else return;
            Model.S.title=text;UI.InvalidateWork();UI.UpdateTitle();Save();
        }
        public void Command(string id)
        {
            if(Model==null||Model.Transitioning)return;var m=Model;
            switch(id){
                case "begin":m.Begin();break;
                case "interact":m.Interact();break;
                case "shutter":try{m.TakePhoto();}catch(Exception e){m.Tell("拍摄遇到问题，已有照片仍保留。可以重新尝试。");Debug.LogException(e,this);}break;
                case "records":m.Open("records");break;
                case "menu":if(m.S.started)m.Open("menu");break;
                case "end":m.EndNight();break;
                case "close":m.Close();break;
                case "resume":m.S.paused=false;m.Close();break;
                case "help":m.Open("help");break;
                case "reset":m.Open("reset");break;
                case "resetConfirm":UI.ResetPhotoCache();m.Reset();break;
                case "advance":if(m.S.accepted[m.S.index])m.StartTransition(true);break;
                case "defer":m.StartTransition(false);break;
                case "assembly":m.OpenAssembly();break;
                case "rearrange":UI.InvalidateWork();m.OpenAssembly();break;
                case "finish":if(m.AssemblyCheck(out _)){try{UI.BuildWork();m.S.finished=true;m.S.phase="done";m.S.mode="roof";m.Open("work");Save();}catch(Exception e){m.Tell("作品生成遇到问题，照片仍已保留。可以重新尝试。");Debug.LogException(e,this);}}break;
                case "work":m.S.mode="roof";m.S.phase="done";m.Open("work");break;
                case "download":if(UI.Work){try{string directory=Path.Combine(Application.isEditor?Path.GetFullPath("Library/MoonExports"):Path.Combine(Application.persistentDataPath,"MoonExports"));Directory.CreateDirectory(directory);string path=Path.Combine(directory,"我的月相作品-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png");File.WriteAllBytes(path,UI.Work.EncodeToPNG());m.Tell("作品已保存："+path);Debug.Log("月相作品已导出："+path,this);}catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){Debug.LogWarning("作品导出失败，照片与进度仍保留："+e.Message,this);}}break;
            }
            UI.ClearInput();
        }
        // MoonUI consumes wheel notches. New Input System defaults to ±1, not legacy Windows ±120.
        public static float ScrollSteps(float delta)
        {
            if(InputSystem.settings.scrollDeltaBehavior==InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange&&
                (Application.platform==RuntimePlatform.WindowsEditor||Application.platform==RuntimePlatform.WindowsPlayer))return delta/120f;
            return delta;
        }
        void Update()
        {
            CompleteAutoSave(false);if(UI==null)return;var k=Keyboard.current;if(k!=_keyboard){Unsubscribe();_keyboard=k;if(k!=null)k.onTextInput+=TextInput;}
            Vector2 movement=Vector2.zero;bool waiting=false;
            if(k!=null&&!_focusLost){
                if(k.escapeKey.wasPressedThisFrame){if(Model.Panel!="")Command("close");else if(Model.S.started&&Model.S.mode=="scope")Command("interact");else if(Model.S.started)Command("menu");}
                else if(k.tabKey.wasPressedThisFrame)UI.Tab(k.shiftKey.isPressed);
                else if(UI.TitleEditing){if(k.enterKey.wasPressedThisFrame)UI.TitleEditing=false;}
                else if(Model.Panel!=""){
                    if(k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame)UI.Enter();if(k.deleteKey.wasPressedThisFrame||k.backspaceKey.wasPressedThisFrame)UI.DeleteSelected();
                }else if(Model.S.started&&!Model.Transitioning){
                    if(k.pKey.wasPressedThisFrame){Model.S.paused=!Model.S.paused;UI.ClearInput();Model.Touch();}
                    if(k.jKey.wasPressedThisFrame)Command("records");else if(k.fKey.wasPressedThisFrame)Command("interact");else if(k.nKey.wasPressedThisFrame)Command("end");else if(k.spaceKey.wasPressedThisFrame)Command("shutter");else if(k.enterKey.wasPressedThisFrame)UI.Enter();
                    if(Model.Active){movement=new Vector2((k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0),(k.sKey.isPressed||k.downArrowKey.isPressed?1:0)-(k.wKey.isPressed||k.upArrowKey.isPressed?1:0));waiting=k.tKey.isPressed;}
                }else if(k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame)UI.Enter();
            }
            var mouse=Mouse.current;if(mouse!=null&&!_focusLost)UI.Pointer(mouse.position.ReadValue(),mouse.leftButton.wasPressedThisFrame,mouse.leftButton.isPressed,mouse.leftButton.wasReleasedThisFrame,ScrollSteps(mouse.scroll.ReadValue().y));
            waiting|=UI.Waiting;float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);Model.Tick(dt,movement,waiting);UI.Refresh(Time.unscaledDeltaTime,waiting);if(Model.Active){_saveTimer+=dt;if(_saveTimer>7){_saveTimer=0;QueueAutoSave();}}
        }
    }
}
