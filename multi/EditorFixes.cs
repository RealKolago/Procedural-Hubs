using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    public sealed partial class HubEditor
    {
        private List<StationPlan> fixes;
        private string fixReason,fixText;
        private int option,issues;

        private void OfferFix()
        {
            fixes=PlannerRules.Propose(plan,locks,out fixReason);
            ChooseFix(0);
        }

        private void ChooseFix(int index)
        {
            option=index;
            fixText="";
            if(fixes.Count==0) return;
            var proposal=fixes[index];
            for(int i=0;i<titles.Length;i++)
            {
                int a=PlannerRules.Value(plan,i),b=PlannerRules.Value(proposal,i);
                if(a!=b) fixText+=titles[i]+"     "+a+"  ->  "+b+(i==1 || i==10 ? "" : " mm")+"\n";
            }
        }

        private void DrawFixes()
        {
            GUI.Label(new Rect(12,40,575,30),"Auto-Fix   /   Review changes");
            if(fixes.Count==2)
            {
                if(Pick(12,80,265,"Fewer segments",option==0)) ChooseFix(0);
                if(Pick(290,80,265,"More segments",option==1)) ChooseFix(1);
            }
            GUI.Label(new Rect(12,123,575,250),fixText);
            GUI.Label(new Rect(12,375,575,70),fixReason ?? "Locked values and port diameters stay unchanged.");
            if(Button(12,465,250,"Cancel")) { fixes=null; return; }
            if(fixes.Count>0 && Button(280,465,280,"Confirm changes"))
            {
                var proposal=fixes[option];
                try
                {
                    PlannerRules.Validate(proposal);
                    if((PlannerRules.Changes(plan,proposal)&locks)!=0)
                        throw new ArgumentException("Correction conflicts with a locked value.");
                    plan=proposal;
                    fixes=null;
                    actionName="Auto-Fix";
                    Replan();
                }
                catch(ArgumentException e) { fixReason=e.Message; }
            }
            GUI.DragWindow(new Rect(0,0,550,30));
        }

        private void FieldLabel(int k,int y,string label,int width)
        {
            bool fixedValue=(locks&(1<<k))!=0;
            if(Pick(10,y,28,fixedValue?"L":"-",fixedValue,"Lock or unlock this value for automatic corrections."))
            {
                locks^=1<<k;
                actionName=((locks&(1<<k))!=0?"Lock ":"Unlock ")+titles[k];
            }
            var old=GUI.contentColor;
            if((issues&(1<<k))!=0) GUI.contentColor=new Color(1,.35f,.3f);
            GUI.Label(new Rect(41,y,width,27),label);
            GUI.contentColor=old;
        }
    }
}
