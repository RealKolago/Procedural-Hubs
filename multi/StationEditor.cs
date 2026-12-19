using System;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    public sealed partial class HubEditor
    {
        // Only value data is shared across windows. Never retain Part, Layout or Unity objects here.
        private static StationPlan lastPlan=StationPlan.Default;
        private StationPlan plan;
        private Spec solo;
        private int soloSlot, role, page;
        private bool station, shelf, invalidPlan;
        private string radialGap, radialParts, planMessage, measure, hardware, sector, spokeText, sharedText, rimText, summaryText;
        private readonly string[] planText=new string[12];
        private Texture2D chartTexture;
        private byte[] chartMask;
        private Color32[] chartPixels;
        private bool chartDirty;
        private static readonly Color32[] chartColors={
            new Color32(0,0,0,0), new Color32(65,226,213,255), new Color32(240,249,255,255),
            new Color32(97,219,209,255), new Color32(255,215,73,255)
        };
        // Preserve the saved role IDs. Only the button order changes.
        private static readonly int[] roleOrder={StationPlan.Ring,StationPlan.Plain,StationPlan.Spoke,StationPlan.Hub};
        private static readonly string[] roles={"Ring junction","Spoke","Station hub","Ring segment"};
        private static readonly string[] roleTips={
            "Ring with spoke port.",
            "Links hub and ring.",
            "One port per spoke.",
            "Ring without spoke port."
        };
        private static readonly string[] titles=PlannerRules.Names;
        private static readonly string[] planIds={"D","N","W","H","E","S","B","C","P","R","K","A"};
        private static readonly int[] low={10000,3,1000,1000,100,2,2000,1250,625,625,1,0};
        private static readonly int[] high={150000,64,8000,8000,1200,16,32000,31800,5000,5000,12,10000};
        private static readonly string[] pages={"Geometry","Docking","Station part"};
        private static readonly string[] sizes={"625 Jr.","1250","2500 Sr."};
        private static readonly int[] stock={625,1250,2500};
        private readonly int[] values=new int[12];

        private void BeginWorkspace()
        {
            if(exporting!=null){exporting=null;ReleaseGhost();}
            shelf=false;
            activeField=null;
            plan=lastPlan;
            station=!string.IsNullOrEmpty(initial.Station);
            role=StationPlan.Hub;
            page=0;
            soloSlot=2;
            if(station)
            {
                plan=StationPlan.Decode(initial.Station,out role);
                solo=Spec.Fresh;
                solo.EnableStubs();
                page=2;
                Replan();
            }
            else { solo=initial; soloSlot=selected; }
        }

        private void SwitchWorkspace(bool linked)
        {
            if(station==linked) return;
            if(!station) { solo=draft; soloSlot=selected; }
            station=linked;
            menu=0;
            expert=false;
            GUI.FocusControl(null);
            if(station) Replan();
            else { selected=soloSlot; Stage(solo); }
        }

        private void Replan()
        {
            activeField=null;
            for(int i=0;i<values.Length;i++)
            {
                values[i]=PlannerRules.Value(plan,i);
                planText[i]=values[i].ToString();
            }
            issues=0;
            radialGap=string.Format("Inner {0:0.#} - hub {1:0.#} mm",plan.Inner,plan.Overall*.5);
            radialParts=string.Format("Gap {0:0.#} mm / {1} piece(s)",plan.Gap,plan.Pieces);
            measure=string.Format("Piece   {0:0.######} m   ({1} x {2})",
                plan.Length/1000,plan.Spokes,plan.Pieces);
            hardware=string.Format("Ports {0:0.####} + reserve {1} mm",plan.Hardware,plan.Extra);
            sector=string.Format("{0} x {1:0.##} deg   /   {2} inner",plan.Segments,360.0/plan.Segments,plan.Spokes);
            spokeText="Shared port  "+plan.Port+" mm";
            sharedText="Radial: "+StationPlan.Model(plan.Port)+"  /  "+plan.Port+" mm";
            rimText="Rim: "+StationPlan.Model(plan.Rim)+"  /  "+plan.Rim+" mm";
            summaryText=string.Format("{0} PH parts + {1} stock ports",1+plan.Spokes*plan.Pieces+plan.Segments,plan.ExternalCount);
            chartDirty=true;
            invalidPlan=true;
            try
            {
                plan.Check();
                var hub=new Layout(plan.Part(StationPlan.Hub));
                selected=2;
                Stage(role==StationPlan.Hub ? hub.Spec : plan.Part(role));
                if(target==null) { planMessage="Adjust the plan or review Auto-Fix"; return; }
                invalidPlan=false;
                lastPlan=plan;
                planMessage=roles[role]+(plannerMode ? "  /  Independent planner" : "  /  Apply changes this PH-02 only");
            }
            catch(ArgumentException e)
            {
                planMessage="Adjust the plan or review Auto-Fix";
                string detail;
                issues=PlannerRules.Diagnose(plan,out detail);
                Invalid(detail ?? e.Message);
            }
        }

        private void Change(int k,int value)
        {
            value=Mathf.Clamp(value,low[k],high[k]);
            if(value==values[k]) return;
            switch(k)
            {
                case 0: plan.Diameter=value; break;
                case 1: plan.Segments=value; break;
                case 2: plan.Width=value; break;
                case 3: plan.Height=value; break;
                case 4: plan.Stub=value; break;
                case 5: plan.Spokes=value; break;
                case 6: plan.Overall=value; break;
                case 7: plan.Core=value; break;
                case 8: plan.Port=value; break;
                case 9: plan.Rim=value; break;
                case 10: plan.Pieces=value; break;
                case 11: plan.Extra=value; break;
            }
            Replan();
        }

        private void PlanRow(int k,ref int y)
        {
            if(firstRow<0) firstRow=k;
            visibleRows|=1<<k;
            if(Event.current.type==EventType.MouseDown && new Rect(41,y,276,27).Contains(Event.current.mousePosition))
                fineField=k;
            FieldLabel(k,y,titles[k],85);
            var old=GUI.backgroundColor;
            if((issues&(1<<k))!=0) GUI.backgroundColor=Color.red;
            var value=Field(y,planIds[k],planText[k]);
            GUI.backgroundColor=old;
            int parsed;
            if(value!=planText[k] && Whole(value,out parsed)) Change(k,parsed);
            int next=Mathf.RoundToInt(Slider(new Rect(224,y+7,93,20),values[k],low[k],high[k],k));
            if(next!=values[k]) Change(k,next);
            y+=32;
        }

        private void PortRow(int k,bool restricted,ref int y)
        {
            if(!restricted) { PlanRow(k,ref y); return; }
            FieldLabel(k,y,k==8 ? sharedText : rimText,280);
            y+=28;
            for(int i=0;i<3;i++)
                if(Pick(10+i*103,y,99,sizes[i],values[k]==stock[i])) Change(k,stock[i]);
            y+=32;
        }

        private bool Pick(int x,int y,int w,string label,bool active,string help=null)
        {
            var old=GUI.backgroundColor;
            if(active) GUI.backgroundColor=Color.cyan;
            bool hit=Button(x,y,w,label,help);
            GUI.backgroundColor=old;
            return hit;
        }

        private void DockRow(int flag,string label,ref int y)
        {
            GUI.Label(new Rect(10,y,160,26),label);
            bool on=(plan.Dock&flag)!=0;
            if(Pick(170,y,146,on ? "Stock pair" : "Direct",on,"Toggle a pair of external Stock docking ports."))
            {
                plan.Dock^=flag;
                Replan();
            }
            y+=32;
        }

        private void Chart()
        {
            if(Event.current.type!=EventType.Repaint) return;
            const int n=StationChart.Size;
            if(chartTexture==null)
            {
                chartTexture=new Texture2D(n,n,TextureFormat.RGBA32,false);
                chartTexture.wrapMode=TextureWrapMode.Clamp;
                chartMask=new byte[n*n];
                chartPixels=new Color32[n*n];
                chartDirty=true;
            }
            if(chartDirty)
            {
                StationChart.Render(plan,role,chartMask);
                for(int i=0;i<chartPixels.Length;i++) chartPixels[i]=chartColors[chartMask[i]];
                chartTexture.SetPixels32(chartPixels);
                chartTexture.Apply(false,false);
                chartDirty=false;
            }
            // Let the window handle its own translation, clipping and UI scale once.
            GUI.DrawTexture(new Rect(ChartBounds.X,ChartBounds.Y,ChartBounds.Side,ChartBounds.Side),chartTexture);
        }

        private void ReleaseChart()
        {
            if(chartTexture!=null) Destroy(chartTexture);
            chartTexture=null;
            chartMask=null;
            chartPixels=null;
        }

        private void DrawStation(ref int y)
        {
            GUI.Label(new Rect(10,y,306,26),"mm   /   L locks a value for Auto-Fix");
            for(int i=0;i<3;i++) if(Pick(314+i*96,y,92,pages[i],page==i))
            { page=i; activeField=null; }
            y+=33;
            for(int i=0;i<roleOrder.Length;i++)
            {
                int id=roleOrder[i];
                if(Pick(10+i*148,y,144,roles[id],role==id,roleTips[id]))
                { role=id; Replan(); }
            }
            y+=35;
            firstRow=-1;
            visibleRows=0;
            if(page==0)
            {
                if(role==0 || role==3) { PlanRow(0,ref y); PlanRow(1,ref y); PlanRow(2,ref y); PlanRow(3,ref y); PlanRow(4,ref y); }
                else if(role==1) { PlanRow(10,ref y); PlanRow(11,ref y); }
                else { PlanRow(6,ref y); PlanRow(7,ref y); }
                PlanRow(5,ref y);
                PortRow(8,plan.Radial,ref y);
            }
            else if(page==1)
            {
                DockRow(1,"Hub - spoke",ref y);
                DockRow(2,"Spoke - ring",ref y);
                DockRow(4,"Ring - ring",ref y);
                PortRow(8,plan.Radial,ref y);
                PortRow(9,(plan.Dock&4)!=0,ref y);
                GUI.Label(new Rect(10,y,317,54),"Mount the Stock ports manually. Lengths use nominal stack spacing.");
            }
            else
            {
                GUI.Label(new Rect(10,y,312,158),partHelp[role]);
                GUI.Label(new Rect(10,y+152,314,26),sharedText);
                GUI.Label(new Rect(10,y+182,314,26),rimText);
                GUI.Label(new Rect(10,y+212,314,45),"Change linked sizes under Geometry.");
            }
            if(page==0 && firstRow>=0) FineSteps();
            if(page==0 && role==StationPlan.Spoke)
                GUI.Label(new Rect(10,305,310,95),"Pieces = PH parts per spoke. Reserve = mm per spoke left for other hardware at the ring end. Use 0 for direct export.");
            Chart();
            if(plannerMode)
            {
                bool ready=show && !invalidPlan && ghost!=null && ghost.Available;
                if(ready) ViewControls();
                else GUI.Label(new Rect(335,408,262,48),show ?
                    "3D controls require a valid preview." : "Enable Show Preview for 3D controls.");
                GUI.enabled=ready;
                if(Button(336,469,141,"Centre preview"))
                {
                    CentrePreview();
                    if(target!=null) Evaluate();
                }
                GUI.enabled=true;
                GUI.Label(new Rect(10,731,290,26),sector);
                GUI.Label(new Rect(300,731,290,26),spokeText);
            }
            else
            {
                GUI.Label(new Rect(333,410,262,26),sector);
                GUI.Label(new Rect(333,438,262,26),spokeText);
            }
            GUI.enabled=invalidPlan;
            if(Button(plannerMode ? 482 : 336,469,plannerMode ? 109 : 255,"Auto-Fix","Review corrections. L protects a value from Auto-Fix.")) OfferFix();
            GUI.enabled=true;
            GUI.Box(new Rect(10,504,588,92),"");
            GUI.Label(new Rect(18,508,277,26),radialGap);
            GUI.Label(new Rect(300,508,298,26),hardware);
            GUI.Label(new Rect(18,534,277,26),radialParts);
            GUI.Label(new Rect(300,534,298,26),measure);
            GUI.Label(new Rect(18,560,570,26),summaryText);
            GUI.Label(new Rect(10,598,588,26),planMessage);
            y=625;
        }

        private static readonly string[] partHelp={
            "Place one branch segment per spoke. The inner node points toward the hub. Rim A and B face the next segments. Use plain segments between branches.",
            "Pieces counts PH parts per spoke. Reserve leaves room in mm per spoke for other hardware, excluding Stock ports. The preview places this gap at the ring end.",
            "A regular hub with one radial port per spoke and two axial ports. Use Auto-Fix for large radial fittings.",
            "A matching curved segment without the inner branch. Use between spoke positions. Keep the same station preset for all parts."
        };
    }
}
