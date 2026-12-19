using System;
using System.IO;
using System.Reflection;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    public sealed partial class HubEditor
    {
        private sealed class Entry { internal string Path,Name; }
        private readonly List<Entry> library=new List<Entry>(), matches=new List<Entry>();
        private Entry chosen;
        private string presetName="",presetStatus="",search="",confirm="";
        private bool stationList;
        private Vector2 shelfScroll;

        private static string ShelfRoot => Path.Combine(KSPUtil.ApplicationRootPath,"GameData","ProceduralHubs","PluginData");

        private void ToggleShelf()
        {
            shelf=!shelf;
            GUI.FocusControl(null);
            activeField=null;
            if(!shelf) return;
            stationList=station;
            presetName="";
            RefreshSlots();
        }

        private void FilterShelf()
        {
            chosen=null;confirm="";matches.Clear();shelfScroll=Vector2.zero;
            foreach(var item in library)
                if(item.Name.IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0) matches.Add(item);
        }

        private void RefreshSlots()
        {
            library.Clear();search="";presetStatus="";
            try
            {
                if(Directory.Exists(ShelfRoot))
                foreach(var path in Directory.GetFiles(ShelfRoot,(stationList?"Station":"Part")+"*.txt"))
                {
                    string key=Path.GetFileNameWithoutExtension(path).Substring(stationList?7:4);
                    Guid unused;
                    if(!(key.Length==1 && key[0]>='0' && key[0]<='7') &&
                       !(key.StartsWith("-",StringComparison.Ordinal) && Guid.TryParseExact(key.Substring(1),"N",out unused)))continue;
                    try
                    {
                        using(var reader=File.OpenText(path))
                            library.Add(new Entry{Path=path,Name=reader.ReadLine()??"(invalid)"});
                    }
                    catch(IOException){presetStatus="Some presets could not be read.";}
                }
                library.Sort((a,b)=>StringComparer.OrdinalIgnoreCase.Compare(a.Name,b.Name));
            }
            catch(Exception e){presetStatus="List failed: "+e.GetType().Name;}
            FilterShelf();
        }

        private static void Publish(string path,string text,bool replace)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.WriteAllText(temp,text);
                if(replace)File.Replace(temp,path,null);
                else File.Move(temp,path);
            }
            finally { if(File.Exists(temp))File.Delete(temp); }
        }

        private void ChangePreset(string action)
        {
            try
            {
                string name=presetName.Trim();
                if(action!="Delete" && (name.Length==0 || name.IndexOfAny(new[]{'\r','\n'})>=0))
                {presetStatus="Enter a single-line name.";return;}
                bool fresh=action=="Save new";
                if(action!="Delete" && library.Exists(e=>(fresh||e!=chosen)&&String.Equals(e.Name,name,StringComparison.OrdinalIgnoreCase)))
                {presetStatus="Name already used. Select that entry to replace it.";return;}
                if(!fresh && confirm!=action)
                {confirm=action;presetStatus="Click "+action+" again for "+chosen.Name;return;}
                confirm="";
                string path=fresh?Path.Combine(ShelfRoot,(stationList?"Station-":"Part-")+Guid.NewGuid().ToString("N")+".txt"):chosen.Path;
                if(action=="Delete")File.Delete(path);
                else
                {
                    var lines=new List<string>{name};
                    if(action=="Rename")
                    {
                        var old=File.ReadAllLines(path);
                        for(int i=1;i<old.Length;i++)lines.Add(old[i]);
                    }
                    else if(stationList)lines.Add(plan.Encode(StationPlan.Hub));
                    else foreach(var f in typeof(Spec).GetFields(BindingFlags.Instance|BindingFlags.Public))
                        if(f.Name!="Station")lines.Add(f.Name+"="+Convert.ToString(f.GetValue(draft),CultureInfo.InvariantCulture));
                    Publish(path,String.Join(Environment.NewLine,lines)+Environment.NewLine,!fresh);
                }
                GUI.FocusControl(null);
                RefreshSlots();
                if(action=="Delete")
                {
                    presetName="";
                    presetStatus="Delete complete.";
                    return;
                }
                int index=matches.FindIndex(item=>string.Equals(item.Path,path,StringComparison.OrdinalIgnoreCase));
                if(index<0 || matches[index].Name!=name)
                {
                    presetStatus="File written. Could not verify the saved title. Refresh before retrying.";
                    return;
                }
                chosen=matches[index];
                presetName=chosen.Name;
                shelfScroll.y=Math.Max(0,index*32-128);
                presetStatus=action+" complete. Saved as "+chosen.Name;
            }
            catch(Exception e){presetStatus="Preset error: "+e.GetType().Name;}
        }

        private void LoadSlot(string path)
        {
            try
            {
                actionName=stationList ? "Load station" : "Load part";
                string[] data=File.ReadAllLines(path);
                if(stationList)
                {
                    int ignored;
                    var loaded=StationPlan.Decode(data[1],out ignored);
                    new Layout(loaded.Part(StationPlan.Hub));
                    if(!station) { solo=draft; soloSlot=selected; }
                    plan=loaded;
                    role=StationPlan.Hub;
                    page=0;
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
            if((stations || individual) && stations!=stationList)
            {
                GUI.FocusControl(null);
                stationList=stations;
                presetName="";
                RefreshSlots();
            }
            GUI.Label(new Rect(10,101,80,26),"Search");
            string query=GUI.TextField(new Rect(90,101,390,26),search,64);
            if(query!=search){search=query;FilterShelf();presetStatus="";}
            if(Button(485,101,110,"Refresh"))RefreshSlots();
            shelfScroll=GUI.BeginScrollView(new Rect(10,136,585,187),shelfScroll,new Rect(0,0,555,Math.Max(186,32*matches.Count)));
            int start=Math.Max(0,(int)shelfScroll.y/32);
            for(int i=start;i<Math.Min(start+8,matches.Count);i++)
            {
                var row=matches[i];
                if(Pick(0,32*i,550,row.Name,chosen==row))
                {chosen=row;presetName=row.Name;confirm=presetStatus="";}
            }
            GUI.EndScrollView();
            GUI.enabled=chosen!=null;
            if(stationList)
            {
                if(Button(10,330,582,"Load station")) LoadSlot(chosen.Path);
            }
            else if(Button(10,330,582,"Load part"))LoadSlot(chosen.Path);
            GUI.enabled=true;
            GUI.Label(new Rect(10,366,80,26),"Name");
            GUI.SetNextControlName("PH-PresetTitle");
            string name=GUI.TextField(new Rect(90,366,500,26),presetName,56);
            if(name!=presetName){presetName=name;confirm=presetStatus="";}
            bool named=!string.IsNullOrWhiteSpace(presetName);
            GUI.enabled=named && stationList==station && target!=null && (!station || !invalidPlan);
            if(Button(10,401,142,"Save new"))ChangePreset("Save new");
            GUI.enabled=GUI.enabled && chosen!=null;
            if(Button(157,401,142,"Replace"))ChangePreset("Replace");
            GUI.enabled=named && chosen!=null;
            if(Button(304,401,142,"Rename"))ChangePreset("Rename");
            GUI.enabled=chosen!=null;
            if(Button(451,401,142,"Delete"))ChangePreset("Delete");
            GUI.enabled=true;
            GUI.Label(new Rect(10,440,586,65),!named && presetStatus=="" ? "Enter a name to save a new preset." : presetStatus);
        }
    }
}
