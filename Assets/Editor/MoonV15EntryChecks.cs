using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using University.MoonV15;

namespace University.EditorTools
{
    public static class MoonV15EntryChecks
    {
        [MenuItem("Tools/把月亮留在纸上v15/自检每次进入开场")]
        static async void MenuRun(){try{Debug.Log(await Run());}catch(Exception e){Debug.LogException(e);}}
        public static async Task<string> Run()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("请先Play v15场景。");
            var original=UnityEngine.Object.FindFirstObjectByType<MoonDirector>();if(!original||original.Model==null)throw new Exception("No v15 scene");
            var path=MoonDirector.SavePath;bool enabled=original.enabled;var canvas=original.UI.Root.parent.gameObject;bool visible=canvas.activeSelf;
            byte[] disk=File.Exists(path)?File.ReadAllBytes(path):null;
            string live=JsonUtility.ToJson(new MoonSave{state=original.Model.S,photos=original.Model.Photos,logs=original.Model.Logs});var panel=original.Model.Panel;
            GameObject test=null;int checks=0;
            void Check(bool ok,string message){checks++;if(!ok)throw new Exception("Entry: "+message);}
            try
            {
                original.enabled=false;canvas.SetActive(false);
                // Two distinct Directors reading the same late-game save demonstrate per-entry replay.
                for(int variant=0;variant<4;variant++)
                {
                    var fixture=new MoonSave{state=new MoonState{index=2,defer=1,minimumDay=12,t=17,openingSeen=true,mode="scope",playerX=700,playerY=355,title="保留我的作品"},photos=new System.Collections.Generic.List<MoonPhoto>{new MoonPhoto{id=71,index=0,good=true,day=3}},logs=new System.Collections.Generic.List<MoonLog>{new MoonLog{date="测试日期",text="保留随记"}}};
                    fixture.state.slots[0]=71;fixture.state.accepted[0]=true;
                    if(variant>=2){for(int i=0;i<6;i++)fixture.state.accepted[i]=true;fixture.state.phase=variant==2?"assembly":"done";fixture.state.finished=variant==3;}
                    File.WriteAllText(path,JsonUtility.ToJson(fixture));
                    test=new GameObject("MoonEntryRegression");test.SetActive(false);var director=test.AddComponent<MoonDirector>();EditorUtility.CopySerialized(original,director);director.enabled=true;test.SetActive(true);
                    await Task.Delay(100);Check(director.Model!=null,"new entry initialised");director.enabled=false;
                    var model=director.Model;Check(!model.S.started&&model.S.openingSeen,"restore seen flag retained");
                    director.Command("begin");Check(director.World.Opening,"new entry replays despite saved seen/photos/night "+variant);Check(model.S.mode=="roof"&&model.Panel=="","roof visible during entry");
                    float time=model.S.t;int day=model.Day;
                    if(variant==1)director.Command("skipOpening");else for(int frame=0;frame<85;frame++)director.World.Update(.05f);
                    Check(!director.World.Opening&&model.S.openingSeen,"opening completes or skips");Check(model.S.playerX==420&&model.S.playerY==235,"arrival spawn");
                    Check(model.S.t==time&&model.Day==day&&model.S.index==2&&model.S.defer==1,"opening preserves night/day/time");
                    Check(model.Photos.Count==1&&model.Photos[0].id==71&&model.S.slots[0]==71&&model.S.title=="保留我的作品"&&model.Logs[0].text=="保留随记","records arrangement title preserved");
                    Check(model.Panel==(variant==2?"assembly":""),"assembly restored only after opening");
                    director.Command("begin");Check(!director.World.Opening,"duplicate begin does not replay");
                    model.Panel="";model.S.phase="observe";model.S.finished=false;model.Defer();Check(!director.World.Opening,"defer does not replay");
                    model.S.accepted[model.S.index]=true;model.Advance();Check(!director.World.Opening,"next night does not replay");
                    director.Command("menu");director.Command("resume");Check(!director.World.Opening,"menu resume does not replay");
                    director.Command("resetConfirm");director.Command("begin");Check(director.World.Opening,"explicit restart can replay");director.Command("skipOpening");
                    var persisted=JsonUtility.FromJson<MoonSave>(File.ReadAllText(path));Check(JsonUtility.ToJson(persisted)==JsonUtility.ToJson(new MoonSave{state=model.S,photos=model.Photos,logs=model.Logs}),"final fixture state persisted to disk");
                    UnityEngine.Object.Destroy(test);await Task.Delay(60);test=null;
                }
                string result=$"关卡进入开场：{checks}项通过；两个独立进入、旧存档/后续夜晚/整理/完成状态、完整播放/跳过、跨夜/改期不重播，保留照片与作品进度。";Debug.Log(result);return result;
            }
            finally
            {
                if(test){UnityEngine.Object.Destroy(test);await Task.Delay(60);}
                var restored=JsonUtility.FromJson<MoonSave>(live);original.Model.S=restored.state;original.Model.Photos=restored.photos;original.Model.Logs=restored.logs;original.Model.Panel=panel;original.Model.Touch();canvas.SetActive(visible);original.enabled=enabled;original.UI.Refresh(0,false);
                if(disk==null){if(File.Exists(path))File.Delete(path);}else File.WriteAllBytes(path,disk);
            }
        }
    }
}
