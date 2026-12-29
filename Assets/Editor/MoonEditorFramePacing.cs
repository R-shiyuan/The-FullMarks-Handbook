using UnityEditor;
using UnityEngine;
using University.Moon;

namespace University.EditorTools
{
    // Unity restores runtime globals after MonoBehaviour.OnDisable when leaving Play Mode.
    // Restore the editor's original pacing after that restore, including no-domain-reload sessions.
    [InitializeOnLoad]
    public static class MoonEditorFramePacing
    {
        const string Active="University.Moon.EditorPacing.Active";
        const string Previous="University.Moon.EditorPacing.Previous";
        static MoonEditorFramePacing()
        {
            EditorApplication.playModeStateChanged-=OnState;
            EditorApplication.playModeStateChanged+=OnState;
        }
        static void OnState(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.ExitingEditMode&&(Object.FindFirstObjectByType<MoonDirector>()||Object.FindFirstObjectByType<University.MoonV15.MoonDirector>()))
            {
                SessionState.SetInt(Previous,Application.targetFrameRate);
                SessionState.SetBool(Active,true);
            }
            if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Active,false))
            {
                int previous=SessionState.GetInt(Previous,-1);
                SessionState.SetBool(Active,false);
                EditorApplication.delayCall+=()=>{if(!EditorApplication.isPlayingOrWillChangePlaymode)Application.targetFrameRate=previous;};
            }
        }
    }
}
