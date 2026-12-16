using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberMine
{
    // Resources are project assets. Only runtime sprites and generated textures belong to this cache.
    internal sealed class MineArt : IDisposable
    {
        readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,Sprite> icons=new Dictionary<string,Sprite>();
        readonly Dictionary<string,Sprite[]> clips=new Dictionary<string,Sprite[]>();
        readonly Dictionary<string,Color32[]> tiles=new Dictionary<string,Color32[]>();
        readonly List<Sprite> sprites=new List<Sprite>();
        readonly List<Texture2D> generated=new List<Texture2D>();

        public Texture2D Load(string path)
        {
            if(!textures.TryGetValue(path,out var t))
            {
                t=Resources.Load<Texture2D>("Mine/"+path);
                if(!t) throw new InvalidOperationException("Missing pixel art: "+path);
                t.filterMode=FilterMode.Point;
                textures[path]=t;
            }
            return t;
        }
        Sprite Slice(Texture2D t,Rect rect,float ppu,float pivotX=.5f,float pivotY=.5f)
        {
            var s=Sprite.Create(t,rect,new Vector2(pivotX,pivotY),ppu,0,SpriteMeshType.FullRect);
            sprites.Add(s); return s;
        }
        public Sprite Icon(string name)
        {
            if(icons.TryGetValue(name,out var s)) return s;
            var t=Load("Dungeon/"+name);
            bool actor=name.Contains("_run_")||name.Contains("_idle_");
            s=Slice(t,new Rect(0,0,t.width,t.height),actor?12:16,.5f,actor?8f/t.height:.5f);
            icons[name]=s; return s;
        }
        // Atlas coordinates are measured from the upper left. The three sources have different margins.
        public Sprite Item(string sheet,int x,int y,float ppu)
        {
            var t=Load("Gear/"+sheet);
            return Slice(t,new Rect(x,t.height-y-16,16,16),ppu);
        }
        public Sprite[] Strip(string path)
        {
            if(clips.TryGetValue(path,out var clip)) return clip;
            // Keep downloaded sheets at native resolution. Some FX use grids or separate frames.
            if(path.StartsWith("Cethiel/"))
            {
                clip=new Sprite[6];
                for(int i=0;i<6;i++){
                    var frame=Load(path+i);
                    clip[i]=Slice(frame,new Rect(0,0,frame.width,frame.height),150);
                }
                clips[path]=clip;return clip;
            }
            var t=Load(path);
            if(path.StartsWith("Manu/") || path=="Magic/Lightning" || path=="Magic/Dark-Bolt")
            {
                int w=path.StartsWith("Manu/")?100:64,h=w==100?100:t.height;
                int cols=t.width/w;
                clip=new Sprite[cols*(t.height/h)];
                for(int i=0;i<clip.Length;i++)
                    clip[i]=Slice(t,new Rect(i%cols*w,t.height-(i/cols+1)*h,w,h),h,.5f,w==100?.25f:.12f);
                clips[path]=clip;return clip;
            }
            if(path.StartsWith("Mira/") && path.EndsWith("_mid")){
                int width=t.height*2;
                clip=new Sprite[t.width/width];
                for(int i=0;i<clip.Length;i++)clip[i]=Slice(t,new Rect(i*width,0,width,t.height),t.height);
                clips[path]=clip;return clip;
            }
            bool vertical=t.height>t.width;
            int size=Math.Min(t.width,t.height);
            clip=new Sprite[Math.Max(t.width,t.height)/size];
            float px=path=="Kitchen/crescent_slash"?24/64f:path=="Kitchen/dash_dust"?44/64f:.5f;
            float py=path=="Kitchen/dash_dust"?17/64f:path=="Kitchen/landing_dust"?.25f:.5f;
            for(int i=0;i<clip.Length;i++)
                clip[i]=Slice(t,new Rect(vertical?0:i*size,vertical?t.height-(i+1)*size:0,size,size),size,px,py);
            clips[path]=clip; return clip;
        }
        static Texture2D Make(int w,int h,Color32[] p,bool readable=false)
        {
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false);
            t.wrapMode=TextureWrapMode.Clamp; t.filterMode=FilterMode.Point;
            t.SetPixels32(p); t.Apply(false,!readable);
            return t;
        }
        public Sprite BeamPixel()
        {
            var t=Make(1,1,new[]{new Color32(255,255,255,255)});
            generated.Add(t);
            return Slice(t,new Rect(0,0,1,1),1);
        }
        public Sprite Scarf(int frame)
        {
            var p=new Color32[22*10];
            for(int x=0;x<22;x++)
            {
                int y=5+(int)(2.6f*Mathf.Sin((22-x)*.36f+frame*Mathf.PI*.5f)*(22-x)/22f);
                for(int k=-2;k<=1;k++)
                {
                    if(x<=2 && k<0 && (frame&1)==0) continue;
                    p[(y+k)*22+x]=k==1?new Color32(255,96,79,255):k==-2?new Color32(108,24,49,255):new Color32(226,38,66,255);
                }
            }
            var t=Make(22,10,p);generated.Add(t);return Slice(t,new Rect(0,0,22,10),14);
        }
        public Sprite Glow(bool shadow=false)
        {
            int n=shadow?24:64; int h=shadow?10:n;
            var p=new Color32[n*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<n;x++)
            {
                float a=(x+.5f)*2/n-1,b=(y+.5f)*2/h-1;
                float t=Mathf.Clamp01(1-a*a-b*b);
                p[y*n+x]=shadow?new Color32(6,5,20,(byte)(t>0?150:0)):new Color32(255,255,255,(byte)(255*t*t*t));
            }
            var tex=Make(n,h,p); generated.Add(tex);
            return Slice(tex,new Rect(0,0,n,h),n);
        }
        Color32[] Tile(string name)
        {
            if(!tiles.TryGetValue(name,out var tile))
            {
                var t=Load("Dungeon/"+name);
                if(!t.isReadable || t.width!=16 || t.height!=16)
                    throw new InvalidOperationException("Tile must be readable and 16x16: "+name);
                tiles[name]=tile=t.GetPixels32();
            }
            return tile;
        }

        public Sprite Paint(FloorPlan f)
        {
            const int P=16, w=FloorPlan.Width*P,h=FloorPlan.Height*P;
            var pixels=new Color32[w*h];
            var rng=new System.Random(f.Seed^817);
            var lights=new List<(int x,int y,bool cold)>();
            var floorTiles=new Color32[8][];
            for(int i=0;i<8;i++) floorTiles[i]=Tile("floor_"+(i+1));
            var top=Tile("wall_top_mid");
            for(int y=0;y<FloorPlan.Height;y++)
            for(int x=0;x<FloorPlan.Width;x++)
            {
                bool floor=f.Open(x,y),up=f.Open(x,y+1),down=f.Open(x,y-1);
                bool west=f.Open(x-1,y), east=f.Open(x+1,y);
                if(!floor && !(up||down||west||east||f.Open(x-1,y-1)||f.Open(x+1,y-1)||
                    f.Open(x-1,y+1)||f.Open(x+1,y+1))) continue;
                bool lamp=false,cold=false;
                Color32[] tile;
                if(floor) tile=floorTiles[rng.Next(10)<7?0:rng.Next(1,8)];
                else
                {
                    string key=west&&!east?"wall_right":east&&!west?"wall_left":"wall_mid";
                    if(down && !west && !east)
                    {
                        int pick=rng.Next(15);
                        if(pick<2) key=pick==0?"wall_banner_blue":"wall_banner_red";
                        else if(pick<4) key="wall_hole_1";
                        else if(pick<7) { lamp=true; cold=f.Chapter==1 || (f.Chapter==0 && pick==6); lights.Add((x*P+8,y*P+8,cold)); }
                    }
                    tile=Tile(key);
                }
                int tint=rng.Next(-3,4);
                for(int v=0;v<P;v++)
                for(int u=0;u<P;u++)
                {
                    int k=v*P+u;
                    Color32 c=tile[k];
                    if(!floor && !up && v>=12 && top[(v-12)*P+u].a>0) c=top[(v-12)*P+u];
                    int shade=floor && !up ? (v>10?19:8):0;
                    if(floor && !west && u<4) shade+=8;
                    int value=(c.r+c.g+c.b)/3+tint-shade;
                    if(floor) c=new Color32(Limit(value*66/100),Limit(value*74/100),Limit(value+7),255);
                    else c=new Color32(Limit(c.r*83/100),Limit(c.g*91/100),Limit(c.b+19),255);
                    if(f.Chapter==1) c=new Color32(Limit(c.r*3/4),Limit(c.g+15),Limit(c.b+14),255);
                    if(f.Chapter==2) c=new Color32(Limit(c.r+27),Limit(c.g*4/5),Limit(c.b*4/5),255);
                    if(lamp && Math.Abs(u-8)<=2 && v>=3 && v<=11)
                    {
                        if(v<=5) c=new Color32(31,17,29,255);
                        else if(Math.Abs(u-8)*2+Math.Abs(v-8)<=4)
                            c=u==8?new Color32(255,255,225,255):cold?new Color32(55,215,255,255):new Color32(255,145,50,255);
                    }
                    pixels[(y*P+v)*w+x*P+u]=c;
                }
            }
            foreach(var l in lights)
            for(int v=-62;v<=62;v++)
            for(int u=-62;u<=62;u++)
            {
                int x=l.x+u,y=l.y+v;
                if(x<0||y<0||x>=w||y>=h) continue;
                int idx=y*w+x,a=3844-u*u-v*v;
                Color32 c=pixels[idx];
                if(c.a==0||a<=0) continue;
                int k=a*a/145000;
                pixels[idx]=new Color32(Limit(c.r+(l.cold?0:k)),Limit(c.g+k/2),Limit(c.b+(l.cold?k:0)),255);
            }
            return Sprite.Create(Make(w,h,pixels,true),new Rect(0,0,w,h),new Vector2(.5f,.5f),P,0,SpriteMeshType.FullRect);
        }
        // Only repaint the new three-tile corridor and trim. Existing rooms retain their lights and floor pattern.
        public void PaintPassage(Texture2D tex,FloorPlan f,FloorPlan.Room a,FloorPlan.Room b)
        {
            int dx=Math.Sign(b.X-a.X),dy=Math.Sign(b.Y-a.Y);
            int first=1+(dx==0?a.Ry:a.Rx);
            int last=(dx==0?FloorPlan.PitchY-b.Ry:FloorPlan.PitchX-b.Rx)-1;
            var pixels=new Color32[256];
            for(int i=first;i<=last;i++)
            for(int d=-2;d<=2;d++){
                int x=a.X+i*dx+d*dy,y=a.Y+i*dy+d*dx;
                bool floor=f.Open(x,y);
                var tile=Tile(floor?"floor_1":dx!=0?"wall_mid":d*dy<0?"wall_left":"wall_right");
                for(int k=0;k<256;k++){
                    var c=tile[k]; int v=(c.r+c.g+c.b)/3;
                    if(floor)c=new Color32(Limit(v*66/100),Limit(v*74/100),Limit(v+7),255);
                    else c=new Color32(Limit(c.r*83/100),Limit(c.g*91/100),Limit(c.b+19),255);
                    if(f.Chapter==1)c=new Color32(Limit(c.r*3/4),Limit(c.g+15),Limit(c.b+14),255);
                    if(f.Chapter==2)c=new Color32(Limit(c.r+27),Limit(c.g*4/5),Limit(c.b*4/5),255);
                    pixels[k]=c;
                }
                tex.SetPixels32(x*16,y*16,16,16,pixels);
            }
            tex.Apply(false,false);
        }
        static byte Limit(int x)=>(byte)(x<0?0:x>255?255:x);
        public void Dispose()
        {
            foreach(var s in sprites) UnityEngine.Object.Destroy(s);
            foreach(var t in generated) UnityEngine.Object.Destroy(t);
        }
    }
}
