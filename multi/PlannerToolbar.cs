using KSP.UI.Screens;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public sealed class PlannerToolbar : MonoBehaviour
    {
        private ApplicationLauncherButton button;
        private Texture2D icon;
        private HubEditor planner;
        private bool hover;

        private void Start()
        {
            GameEvents.onGUIApplicationLauncherReady.Add(Register);
            if(ApplicationLauncher.Ready) Register();
        }

        private void Register()
        {
            if(button!=null || ApplicationLauncher.Instance==null) return;
            if(icon==null)
            {
                const int n=38;
                icon=new Texture2D(n,n,TextureFormat.RGBA32,false);
                for(int y=0;y<n;y++) for(int x=0;x<n;x++)
                {
                    float a=x-18.5f,b=y-18.5f,r=Mathf.Sqrt(a*a+b*b);
                    float line=Mathf.Abs(a*.5f)-Mathf.Abs(b*.8660254f);
                    bool spoke=Mathf.Abs(a)<1.3f || Mathf.Abs(line)<1.3f;
                    icon.SetPixel(x,y,r<4.6f ? Color.cyan :
                        r<17 && (r>13.5f || spoke) ? Color.white : Color.clear);
                }
                icon.Apply(false,true);
            }
            button=ApplicationLauncher.Instance.AddModApplication(Open,Hide,
                ()=>hover=true,()=>hover=false,null,null,
                ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.SPH,icon);
        }

        private void Open()
        {
            if(EditorLogic.fetch==null) { Closed(); return; }
            planner=HubEditor.Open(null);
            planner.OnPlannerClosed=Closed;
        }

        private void Hide()
        {
            if(planner!=null && planner.enabled) planner.Close();
        }

        private void Closed()
        {
            planner=null;
            if(button!=null) button.SetFalse(false);
        }

        private void OnGUI()
        {
            if(!hover) return;
            var p=Event.current.mousePosition;
            GUI.Box(new Rect(Mathf.Clamp(p.x-125,0,Screen.width-250),Mathf.Max(0,p.y-43),250,30),
                "Procedural Hubs and Stations");
        }

        private void OnDestroy()
        {
            GameEvents.onGUIApplicationLauncherReady.Remove(Register);
            Hide();
            if(button!=null && ApplicationLauncher.Instance!=null)
                ApplicationLauncher.Instance.RemoveModApplication(button);
            if(icon!=null) Destroy(icon);
        }
    }
}
