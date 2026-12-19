using System;

namespace ProceduralHubs.Multi
{
    // Window-local coordinates, shared by the texture and pointer hit test.
    internal static class ChartBounds
    {
        internal const int X=342, Y=176, Side=224;

        internal static bool Contains(float x,float y,float left,float top,float scale)
        {
            return x>=(left+X)*scale && x<(left+X+Side)*scale &&
                   y>=(top+Y)*scale && y<(top+Y+Side)*scale;
        }
    }

    // One local image, with +Y up and segment zero centred on the first spoke.
    internal static class StationChart
    {
        public const int Size=256;
        public const byte Ring=1, Spoke=2, Hub=3, Selected=4;

        public static void Render(StationPlan p,int role,byte[] pixels)
        {
            double scale=232.0/(p.Diameter+p.Width);
            double radius=p.Diameter*scale*.5;
            double half=Math.Max(2,p.Width*scale*.5);
            double hub=Math.Min(radius-half-3,Math.Max(5,p.Overall*scale*.5));
            double arm=Math.Max(1.7,p.Port*scale*.5);
            double sector=2*Math.PI/p.Segments, pitch=2*Math.PI/p.Spokes;
            for(int y=0;y<Size;y++)
            for(int x=0;x<Size;x++)
            {
                double dx=x+.5-Size/2,dy=y+.5-Size/2;
                double r=Math.Sqrt(dx*dx+dy*dy);
                byte ink=0;
                if(r<=hub)
                    ink=role==StationPlan.Hub ? Selected : Hub;
                else if(r<=radius+half)
                {
                    double a=Math.Atan2(dx,dy);
                    if(a<0) a+=2*Math.PI;
                    if(r>=radius-half)
                    {
                        int index=(int)Math.Round(a/sector);
                        if((sector*.5-Math.Abs(a-index*sector))*radius>.85)
                        {
                            bool inner=(index*p.Spokes)%p.Segments==0;
                            ink=role==(inner ? StationPlan.Ring : StationPlan.Plain) ? Selected : Ring;
                        }
                    }
                    else if(Math.Abs(a-Math.Round(a/pitch)*pitch)*r<=arm)
                        ink=role==StationPlan.Spoke ? Selected : Spoke;
                }
                pixels[y*Size+x]=ink;
            }
        }
    }
}
