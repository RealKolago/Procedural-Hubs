using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ProceduralHubs.Multi
{
    // One directed tree. Coincident sector boundaries deliberately remain free.
    internal sealed class StationTree
    {
        internal sealed class Piece
        {
            internal Layout Shape;
            internal double X,Z,Yaw;
            internal Piece Parent;
            internal string Id;
            internal readonly Dictionary<int,Piece> Neighbors=new Dictionary<int,Piece>();
            internal double XAt(int i) {
                var p=Shape.Ports[i];
                return X+Math.Cos(Yaw)*p.X*p.Reach+Math.Sin(Yaw)*(p.Z*p.Reach+p.OffsetZ);
            }
            internal double ZAt(int i) {
                var p=Shape.Ports[i];
                return Z-Math.Sin(Yaw)*p.X*p.Reach+Math.Cos(Yaw)*(p.Z*p.Reach+p.OffsetZ);
            }
        }

        internal readonly List<Piece> Parts=new List<Piece>();
        internal readonly int Seams;
        private readonly double size,height;
        private readonly uint seed=BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(),0)%3000000000u+1000u;

        private static void Check(Piece a,int i,Piece b,int j)
        {
            var p=a.Shape.Ports[i]; var q=b.Shape.Ports[j];
            if(!p.Enabled || !q.Enabled || a.Neighbors.ContainsKey(i) || b.Neighbors.ContainsKey(j) ||
                Math.Abs(p.Diameter-q.Diameter)>.00001 ||
                Math.Abs(a.XAt(i)-b.XAt(j))>.0001 || Math.Abs(a.ZAt(i)-b.ZAt(j))>.0001 ||
                Math.Cos(a.Yaw+Math.Atan2(p.X,p.Z)-b.Yaw-Math.Atan2(q.X,q.Z))>-.999999)
                throw new ArgumentException("Station node mismatch");
        }

        private Piece Add(Layout shape,double radius,double angle,bool inward,Piece parent,int source,int dest)
        {
            var item=new Piece { Shape=shape, X=radius*Math.Sin(angle),Z=radius*Math.Cos(angle),
                Yaw=angle+(inward?Math.PI:0),Parent=parent,Id="PHMultiHub_"+(seed+(uint)Parts.Count+1) };
            if(parent!=null)
            {
                Check(parent,source,item,dest);
                parent.Neighbors.Add(source,item);
                item.Neighbors.Add(dest,parent);
            }
            Parts.Add(item);
            return item;
        }

        internal StationTree(StationPlan p)
        {
            p.Check();
            if(p.Dock!=0 || p.Extra!=0) throw new ArgumentException("Direct only. Disable docking and set other parts to zero.");
            Seams=p.Spokes;
            var hub=Add(new Layout(p.Part(StationPlan.Hub)),0,0,false,null,0,0);
            var spoke=new Layout(p.Part(StationPlan.Spoke));
            var ring=new Layout(p.Part(StationPlan.Ring));
            int span=p.Segments/p.Spokes;
            var plain=span>1?new Layout(p.Part(StationPlan.Plain)):null;
            size=(p.Diameter+p.Width)*.001;
            height=Math.Max(p.Height*.001,hub.Shape.TotalHeight);
            Piece first=null,last=null;
            for(int i=0;i<p.Spokes;i++)
            {
                double angle=2*Math.PI*i/p.Spokes;
                Piece previous=hub;
                for(int j=0;j<p.Pieces;j++)
                    previous=Add(spoke,(p.Overall*.5+(j+.5)*p.Length)*.001,angle,false,
                        previous,j==0?2+i:2,3);
                var branch=Add(ring,p.Diameter*.0005,angle,true,previous,2,4);
                if(last!=null) Check(last,3,branch,2);
                else first=branch;
                last=branch;
                for(int j=1;j<span;j++)
                    last=Add(plain,p.Diameter*.0005,angle+2*j*p.HalfAngle,true,last,3,2);
            }
            Check(last,3,first,2);
        }

        private static string N(double x) => x.ToString("R",CultureInfo.InvariantCulture);
        private static string Vec(double x,double y,double z) => N(x)+","+N(y)+","+N(z);
        private static string Rot(double yaw) => Vec(0,Math.Sin(yaw/2),0)+","+N(Math.Cos(yaw/2));
        private static void Fields(Layout layout,Action<string,object> field)
        {
            field("schema",Spec.CurrentSchema);
            field("stationPlan",layout.Spec.Station ?? "none");
            field("tubeBody",layout.Spec.Tubes);
            field("jointRate",layout.Spec.JointRate);
            field("blended",layout.Spec.Blended);
            field("coreHeightMm",layout.Spec.CoreHeightMm);
            field("upperArmMm",layout.Spec.UpperArm);
            field("lowerArmMm",layout.Spec.LowerArm);
            field("sideArmMm",layout.Spec.SideArm);
            field("tubeSection",layout.Spec.Section);
            field("tubeCornerRate",layout.Spec.TubeRate);
            field("splitEdges",layout.Spec.Split);
            field("bodyIn",layout.Spec.BodyIn);
            field("portIn",layout.Spec.PortIn);
            field("portEdgeMm",layout.Spec.PortMm);
            field("portEdgeRate",layout.Spec.PortRate);
            field("fit",(int)layout.Spec.Fit);
            field("manualMm",layout.Spec.ManualMm);
            field("sideTwice",layout.Spec.SideTwice);
            field("topStub",layout.Spec.TopStub);
            field("bottomStub",layout.Spec.BottomStub);
            field("linkStubs",layout.Spec.LinkStubs);
            field("body",layout.Spec.Body);
            field("topRise",layout.Spec.TopMm);
            field("bottomRise",layout.Spec.BottomMm);
            field("linkEnds",layout.Spec.Linked);
            field("relativeRadii",layout.Spec.Relative);
            field("edgeRate",layout.Spec.EdgeRate);
            field("cornerRate",layout.Spec.CornerRate);
            field("edgeMm",layout.Spec.EdgeMm);
            field("cornerMm",layout.Spec.CornerMm);
            field("pattern",(int)layout.Spec.Mode);
            field("patternValue",layout.Spec.Value);
            field("ringBranches",layout.Spec.Branches);
            field("sides",layout.Spec.Count);
            field("offset",layout.Spec.Offset);
            field("axes",layout.Spec.Axes);
            field("angles",layout.Spec.Angles);
            field("sizes",layout.Spec.Sizes);
        }

        internal string Craft(string title)
        {
            var output=new StringBuilder();
            Action<string,object> field=(k,v)=>output.Append(k).Append(" = ").Append(Convert.ToString(v,CultureInfo.InvariantCulture)).AppendLine();
            field("ship",title); field("version","1.12.5"); field("type","VAB");
            field("description","PH-02 direct station. Free ring seams: "+Seams);
            field("size",Vec(size,height,size));field("persistentId",seed);
            field("rot","0,0,0,0");field("missionFlag","Squad/Flags/default");
            field("vesselType","Station");
            uint id=seed;
            foreach(var part in Parts)
            {
                var parent=part.Parent;
                double yaw=parent==null?0:parent.Yaw;
                double dx=part.X-(parent==null?0:parent.X),dz=part.Z-(parent==null?0:parent.Z);
                double y=Math.Max(5,height/2+1);
                output.AppendLine("PART").AppendLine("{");
                field("part",part.Id);field("partName","Part");field("persistentId",++id);
                field("pos",Vec(part.X,y,part.Z));field("rot",Rot(part.Yaw));
                field("attPos","0,0,0");field("attRot",Rot(0));
                field("attPos0",Vec(dx*Math.Cos(yaw)-dz*Math.Sin(yaw),parent==null?y:0,dx*Math.Sin(yaw)+dz*Math.Cos(yaw)));
                field("attRot0",Rot(part.Yaw-yaw));field("attm",0);field("mir","1,1,1");
                field("symMethod","Radial");field("istg",-1);field("dstg",0);field("sidx",-1);field("sqor",-1);field("sepI",-1);
                foreach(var other in part.Neighbors.Values) if(other!=parent)field("link",other.Id);
                for(int i=0;i<Layout.Slots;i++)
                {
                    var p=part.Shape.Ports[i];
                    if(!p.Enabled)continue;
                    Piece other;
                    var name=part.Neighbors.TryGetValue(i,out other)?other.Id:"Null_0";
                    string node=(Vec(p.X*p.Reach,p.Y*p.Reach,p.Z*p.Reach+p.OffsetZ)+"_"+Vec(p.X,p.Y,p.Z)).Replace(',','|');
                    field("attN",Layout.Id(i)+","+name+"_"+node+"_"+node);
                }
                output.AppendLine("MODULE").AppendLine("{");
                field("name","PHMulti");field("isEnabled",true);
                Fields(part.Shape,field);
                output.AppendLine("}").AppendLine("}");
            }
            return output.ToString();
        }
    }
}
