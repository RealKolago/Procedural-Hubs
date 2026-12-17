using System;
using System.IO;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    public sealed partial class HubEditor
    {
        private StationTree exporting;
        private string craftName="PH Station", exportStatus="",exportSummary="";

        private void PrepareStation()
        {
            if(invalidPlan || target==null)return;
            try
            {
                var candidate=new StationTree(plan);
                activeField=null;
                GUI.FocusControl(null);
                ReleaseGhost();
                ghost=new Ghost(owner.part.transform);
                if(ghost.Available)ghost.Station(candidate);
                exporting=candidate;
                exportSummary=candidate.Parts.Count+" parts / "+(candidate.Parts.Count-1)+" links / "+candidate.Seams+" open ring seams";
                exportStatus=ghost.Available?"Preview only. The current ship is unchanged.":"Overlay unavailable. The current ship is unchanged.";
            }
            catch(Exception e)
            {
                ReleaseGhost();
                planMessage=e is ArgumentException?e.Message:"Preview failed: "+e.GetType().Name;
            }
        }

        private void WriteStation(bool subassembly)
        {
            try
            {
                string name=craftName.Trim();
                if(name.Length==0 || name.EndsWith(".",StringComparison.Ordinal) ||
                    name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || name.IndexOfAny(new[]{'{','}','='})>=0)
                    throw new ArgumentException("Choose a simple file name.");
                string save=HighLogic.SaveFolder;
                if(String.IsNullOrEmpty(save) || save=="." || save==".." || Path.GetFileName(save)!=save)
                    throw new ArgumentException("No active save folder.");
                string root=Path.Combine(KSPUtil.ApplicationRootPath,"saves",save);
                if(!Directory.Exists(root))throw new ArgumentException("Active save is unavailable.");
                string folder=subassembly?"Subassemblies":Path.Combine("Ships","VAB");
                string path=Path.Combine(root,folder,name+".craft");
                if(File.Exists(path)){exportStatus="Name already exists. Choose another name.";return;}
                Publish(path,exporting.Craft(name),false);
                exportStatus="Saved "+folder+" / "+name+".craft";
            }
            catch(Exception e){exportStatus=e is ArgumentException?e.Message:"Save failed: "+e.GetType().Name;}
        }

        private void DrawExport()
        {
            GUI.Label(new Rect(12,40,580,27),"Generate station   /   Direct attachments");
            GUI.Label(new Rect(12,74,580,27),exportSummary);
            GUI.Label(new Rect(12,108,580,56),"Each sector is attached to one spoke. The open seams meet without a second parent. No flight reinforcement is included.");
            GUI.Label(new Rect(12,175,100,26),"File name");
            craftName=GUI.TextField(new Rect(115,175,473,26),craftName,48);
            if(Button(12,216,185,"Save as VAB craft")) WriteStation(false);
            if(Button(205,216,202,"Save as subassembly")) WriteStation(true);
            if(Button(416,216,172,"Back"))
            {
                exporting=null;
                ReleaseGhost();
                GUI.FocusControl(null);
                if(show)Evaluate();
                return;
            }
            GUI.Label(new Rect(12,258,580,53),exportStatus);
            GUI.Label(new Rect(12,317,580,70),"Use the stock Load dialog to open the saved station. Save any edits to your current craft first. The hub is the root part.");
        }
    }
}
