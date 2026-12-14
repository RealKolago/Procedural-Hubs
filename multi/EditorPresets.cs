using System;
using System.IO;
using System.Reflection;
using System.Globalization;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    public sealed partial class HubEditor
    {
        private readonly string[] slotNames=new string[8];
        private string presetName="", presetStatus="";
        private bool stationList;
        private int replaceSlot=-1;

        private static string PresetPath(bool linked,int slot) =>
            Path.Combine(KSPUtil.ApplicationRootPath,"GameData","ProceduralHubs","PluginData",
                (linked ? "Station" : "Part")+slot+".txt");

        private void ToggleShelf()
        {
            shelf=!shelf;
            GUI.FocusControl(null);
            activeField=null;
            if(!shelf) return;
            stationList=station;
            presetName=station ? "Station" : "Hub";
            RefreshSlots();
        }

        private void RefreshSlots()
        {
            replaceSlot=-1;
            presetStatus="";
            for(int i=0;i<slotNames.Length;i++)
            {
                slotNames[i]=null;
                try
                {
                    var path=PresetPath(stationList,i);
                    if(File.Exists(path))
                        using(var reader=File.OpenText(path))
                            slotNames[i]=reader.ReadLine() ?? "(invalid)";
                }
                catch(Exception) { slotNames[i]="(read error)"; }
            }
        }

        private void SaveSlot(int slot)
        {
            if(slotNames[slot]!=null && replaceSlot!=slot)
            {
                replaceSlot=slot;
                presetStatus="Click Replace again to overwrite this slot.";
                return;
            }
            string title=presetName.Trim();
            if(title.Length==0) { presetStatus="Enter a name"; return; }
            try
            {
                var path=PresetPath(stationList,slot);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var writer=new StreamWriter(path+".tmp",false))
                {
                    writer.WriteLine(title);
                    if(stationList) writer.WriteLine(plan.Encode(StationPlan.Hub));
                    else
                    {
                        // Only the plain value fields of Spec, never Unity objects or arbitrary types.
                        foreach(var f in typeof(Spec).GetFields(BindingFlags.Instance|BindingFlags.Public))
                            if(f.Name!="Station")
                                writer.WriteLine(f.Name+"="+Convert.ToString(f.GetValue(draft),CultureInfo.InvariantCulture));
                    }
                }
                if(File.Exists(path)) File.Replace(path+".tmp",path,null);
                else File.Move(path+".tmp",path);
                RefreshSlots();
                presetStatus=stationList ? "Station saved with hub, spoke and both ring variants." : "Independent part saved.";
            }
            catch(Exception e) { presetStatus="Save failed: "+e.GetType().Name; }
        }

        private void LoadSlot(int slot,int partRole)
        {
            try
            {
                string[] data=File.ReadAllLines(PresetPath(stationList,slot));
                if(stationList)
                {
                    int ignored;
                    var loaded=StationPlan.Decode(data[1],out ignored);
                    new Layout(loaded.Part(StationPlan.Hub));
                    if(!station) { solo=draft; soloSlot=selected; }
                    plan=loaded;
                    role=partRole;
                    page=2;
                    station=true;
                    Replan();
                }
                else
                {
                    object boxed=Spec.Fresh;
                    foreach(var f in typeof(Spec).GetFields(BindingFlags.Instance|BindingFlags.Public))
                    {
                        if(f.Name=="Station") continue;
                        string prefix=f.Name+"=";
                        string line=Array.Find(data,x=>x.StartsWith(prefix,StringComparison.Ordinal));
                        if(line==null) throw new FormatException();
                        string value=line.Substring(prefix.Length);
                        f.SetValue(boxed,f.FieldType.IsEnum ? Enum.Parse(f.FieldType,value) :
                            Convert.ChangeType(value,f.FieldType,CultureInfo.InvariantCulture));
                    }
                    var loaded=((Spec)boxed).Restore(Spec.CurrentSchema);
                    station=false;
                    selected=2;
                    Stage(loaded.Spec);
                }
                shelf=false;
                GUI.FocusControl(null);
            }
            catch(Exception e) { presetStatus="Load failed: "+e.GetType().Name; }
        }

        private void DrawShelf()
        {
            bool stations=Pick(10,66,280,"Stations",stationList);
            bool individual=Pick(295,66,303,"Independent parts",!stationList);
            if(stations || individual) { stationList=stations; RefreshSlots(); }
            GUI.Label(new Rect(10,102,125,26),"Preset name");
            presetName=GUI.TextField(new Rect(136,102,270,27),presetName,28);
            GUI.Label(new Rect(10,136,580,28),stationList ?
                "Load a station part by role. Save stores the entire plan." :
                "These parts have no link to a station.");
            for(int i=0;i<slotNames.Length;i++)
            {
                int y=167+36*i;
                GUI.Label(new Rect(10,y,168,26),slotNames[i] ?? "Empty");
                GUI.enabled=slotNames[i]!=null;
                if(stationList)
                {
                    for(int j=0;j<4;j++)
                        if(Button(179+82*j,y,80,j==0 ? "Inner" : j==2 ? "Hub" : j==3 ? "Plain" : "Spoke"))
                            LoadSlot(i,j);
                }
                else if(Button(179,y,325,"Load part")) LoadSlot(i,-1);
                GUI.enabled=stationList==station && target!=null && (!station || !invalidPlan);
                if(Button(510,y,88,slotNames[i]==null ? "Save" : "Replace")) SaveSlot(i);
                GUI.enabled=true;
            }
            GUI.Label(new Rect(10,462,586,48),presetStatus);
        }
    }
}
