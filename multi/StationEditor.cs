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
        private readonly Vector2[] chart=new Vector2[64];
        private readonly float[] bearings=new float[64];
        private static readonly string[] roles={"Ring + inner","Spoke","Station hub","Plain ring"};
        private static readonly string[] titles={"Ring dia.","Segments","Width","Height","Inner stub","Spokes",
            "Hub overall","Hub core","Port dia.","Rim dia.","Pieces","Other parts"};
        private static readonly string[] planIds={"D","N","W","H","E","S","B","C","P","R","K","A"};
        private static readonly int[] low={10000,3,1000,1000,100,2,2000,1250,625,625,1,0};
        private static readonly int[] high={150000,64,8000,8000,1200,16,32000,31800,5000,5000,12,10000};
        private static readonly string[] pages={"Geometry","Docking","Station part"};
        private static readonly string[] sizes={"625 Jr.","1250","2500 Sr."};
        private static readonly int[] stock={625,1250,2500};
        private readonly int[] values=new int[12];

        private void BeginWorkspace()
        {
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
            values[0]=plan.Diameter; values[1]=plan.Segments; values[2]=plan.Width;
            values[3]=plan.Height; values[4]=plan.Stub; values[5]=plan.Spokes;
            values[6]=plan.Overall; values[7]=plan.Core; values[8]=plan.Port;
            values[9]=plan.Rim; values[10]=plan.Pieces; values[11]=plan.Extra;
            for(int i=0;i<values.Length;i++) planText[i]=values[i].ToString();
            radialGap=string.Format("Inner {0:0.#} - hub {1:0.#} mm",plan.Inner,plan.Overall*.5);
            radialParts=string.Format("Gap {0:0.#} mm / {1} piece(s)",plan.Gap,plan.Pieces);
            measure=string.Format("Piece   {0:0.######} m   ({1} x {2})",
                plan.Length/1000,plan.Spokes,plan.Pieces);
            hardware=string.Format("Ports {0:0.####} + other {1} mm",plan.Hardware,plan.Extra);
            sector=string.Format("{0} x {1:0.##} deg   /   {2} inner",plan.Segments,360.0/plan.Segments,plan.Spokes);
            spokeText="Shared port  "+plan.Port+" mm";
            sharedText="Radial: "+StationPlan.Model(plan.Port)+"  /  "+plan.Port+" mm";
            rimText="Rim: "+StationPlan.Model(plan.Rim)+"  /  "+plan.Rim+" mm";
            summaryText=string.Format("{0} PH parts + {1} stock ports",1+plan.Spokes*plan.Pieces+plan.Segments,plan.ExternalCount);
            for(int i=0;i<plan.Segments;i++)
            {
                double a=(i*2-1)*plan.HalfAngle;
                chart[i]=new Vector2(454+99*(float)Math.Sin(a),288-99*(float)Math.Cos(a));
                bearings[i]=(float)(a*180/Math.PI);
            }
            invalidPlan=true;
            try
            {
                plan.Check();
                var hub=new Layout(plan.Part(StationPlan.Hub));
                selected=2;
                Stage(role==StationPlan.Hub ? hub.Spec : plan.Part(role));
                if(target==null) { planMessage="Adjust the plan before applying"; return; }
                invalidPlan=false;
                lastPlan=plan;
                planMessage=roles[role]+"  /  Apply changes this PH-02 only";
            }
            catch(ArgumentException e)
            {
                planMessage="Adjust the plan before applying";
                Invalid(e.Message);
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
                case 6: plan.Overall=Math.Max(value,plan.Core+200); break;
                case 7: plan.Core=value; plan.Overall=Math.Max(plan.Overall,value+200); break;
                case 8: plan.Port=value; break;
                case 9: plan.Rim=value; break;
                case 10: plan.Pieces=value; break;
                case 11: plan.Extra=value; break;
            }
            if(k==1 || k==5)
            {
                int best=0;
                for(int i=2;i<=16;i++)
                    if(plan.Segments%i==0 && (best==0 || Math.Abs(i-plan.Spokes)<Math.Abs(best-plan.Spokes))) best=i;
                if(best!=0) plan.Spokes=best;
            }
            Replan();
        }

        private void PlanRow(int k,ref int y)
        {
            GUI.Label(new Rect(10,y,114,26),titles[k]);
            var value=Field(y,planIds[k],planText[k]);
            int parsed;
            if(value!=planText[k] && Whole(value,out parsed)) Change(k,parsed);
            int next=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(224,y+7,93,20),values[k],low[k],high[k]));
            if(next!=values[k]) Change(k,next);
            y+=32;
        }

        private void PortRow(int k,bool restricted,ref int y)
        {
            if(!restricted) { PlanRow(k,ref y); return; }
            GUI.Label(new Rect(10,y,312,26),k==8 ? sharedText : rimText);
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
            var old=GUI.matrix;
            var color=GUI.color;
            var center=new Vector2(454,288);
            float chord=198*(float)Math.Sin(plan.HalfAngle);
            float width=Mathf.Clamp(198f*plan.Width/plan.Diameter,4,50);
            for(int i=0;i<plan.Segments;i++)
            {
                var point=chart[i];
                GUIUtility.RotateAroundPivot(bearings[i]+180f/plan.Segments,point);
                bool inner=(i*plan.Spokes)%plan.Segments==0;
                GUI.color=(role==0 && inner) || (role==3 && !inner) ? Color.yellow : Color.cyan;
                GUI.DrawTexture(new Rect(point.x,point.y-width/2,Math.Max(1,chord-1),width),Texture2D.whiteTexture);
                GUI.matrix=old;
            }
            for(int i=0;i<plan.Spokes;i++)
            {
                GUIUtility.RotateAroundPivot(i*360f/plan.Spokes,center);
                GUI.color=role==1 ? Color.yellow : Color.white;
                GUI.DrawTexture(new Rect(452,189,4,99),Texture2D.whiteTexture);
                GUI.matrix=old;
            }
            GUI.color=role==2 ? Color.yellow : Color.cyan;
            float hub=Mathf.Clamp(198f*plan.Overall/plan.Diameter,8,90);
            GUI.DrawTexture(new Rect(454-hub/2,288-hub/2,hub,hub),Texture2D.whiteTexture);
            GUI.color=color;
        }

        private void DrawStation(ref int y)
        {
            GUI.Label(new Rect(10,y,306,26),"Station plan   /   dimensions in mm");
            for(int i=0;i<3;i++) if(Pick(314+i*96,y,92,pages[i],page==i))
            { page=i; activeField=null; }
            y+=33;
            for(int i=0;i<4;i++) if(Pick(10+i*148,y,144,roles[i],role==i))
            { role=i; Replan(); }
            y+=35;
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
            Chart();
            GUI.Label(new Rect(333,410,262,26),sector);
            GUI.Label(new Rect(333,438,262,26),spokeText);
            if(Button(336,469,255,"Auto fit hub","Enlarge the core and node circle only as needed."))
            {
                try
                {
                    plan.Core=Math.Max(plan.Core,plan.MinimumCore());
                    plan.Overall=Math.Max(plan.Overall,plan.Core+200);
                    Replan();
                }
                catch(ArgumentException e) { Invalid(e.Message); }
            }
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
            "Straight round tube with two ends. Place the selected number of equal pieces in each spoke. Other parts is their combined extra length per spoke, excluding Stock ports.",
            "A regular hub with one radial port per spoke and two axial ports. Use Auto fit hub for large radial fittings.",
            "A matching curved segment without the inner branch. Use between spoke positions. Keep the same station preset for all parts."
        };
    }
}
