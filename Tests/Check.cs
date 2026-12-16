using System;
using System.Linq;
using System.Collections.Generic;
using EmberMine;
class Check {
    static void Require(bool ok,int s){if(!ok) throw new Exception("Failed seed "+s);}
    static void Main(){
        int loops=0,shops=0,bosses=0,shortBoss=0,min=int.MaxValue, max=0;
        for(int s=0;s<1000;s++){
          int markets=0;
          for(int stage=0;stage<9;stage++){
            var f=new FloorPlan(s,stage);
            Require(f.Stage==stage && f.Chapter==stage/3 && f.HasBoss==(stage%3==2),s);
            if(f.IsShop){shops++;markets++;}
            if(f.HasBoss){bosses++;Require(markets>=1 && markets<=2,s);markets=0;}
            Require(f.Treasure.Kind==RoomKind.Treasure && f.Encounter.Kind==RoomKind.Encounter,s);
            Require(f.EndRoom.Kind==(f.HasBoss?RoomKind.Boss:RoomKind.Exit),s);
            int n=f.Rooms.Count;
            Require(n>=12 && n<=18 && f.EndRoom.Links.Count==1,s);
            if(f.EndRoom.Distance<3) shortBoss++;
            if(f.Rooms.Sum(r=>r.Links.Count)>=2*n) loops++;
            foreach(RoomKind k in Enum.GetValues(typeof(RoomKind)))
                if(k!=RoomKind.Battle) Require(f.Rooms.Count(r=>r.Kind==k)==((k==RoomKind.Boss&&!f.HasBoss)||(k==RoomKind.Exit&&f.HasBoss)?0:1),s);
            foreach(var r in f.Rooms){
                Require(r.Distance>=0 && f.Open(r.X,r.Y),s);
                if(r.Links.Count==1) Require(r.Distance<=f.EndRoom.Distance,s);
                foreach(var b in r.Links) Require(b.Links.Contains(r),s);
            }
            int w=FloorPlan.Width, h=FloorPlan.Height, tiles=0, reached=0;
            var seen=new bool[w*h]; var q=new Queue<int>();
            Action<int,int> push=(x,y)=>{int i=y*w+x;if(f.Open(x,y)&&!seen[i]){seen[i]=true;q.Enqueue(i);}};
            push(f.Start.X,f.Start.Y);
            while(q.Count>0){
                int t=q.Dequeue(),x=t%w,y=t/w; reached++;
                push(x-1,y);push(x+1,y);push(x,y-1);push(x,y+1);
            }
            var replay=new FloorPlan(s,stage);
            Require(f.IsShop==replay.IsShop && f.Rooms.Select(r=>r.Kind).SequenceEqual(replay.Rooms.Select(r=>r.Kind)),s);
            for(int x=0;x<w;x++) for(int y=0;y<h;y++){
                if(f.Open(x,y)) tiles++;
                Require(f.Open(x,y)==replay.Open(x,y),s);
            }
            Require(reached==tiles,s);
            min=Math.Min(min,tiles); max=Math.Max(max,tiles);
        }
        }
        Require(bosses==3000 && shortBoss==0,-1);
        Console.WriteLine($"PASS 1000 runs / 9000 floors / {bosses} boss arenas / {shops} shops, reachable ground {min}..{max}, with loops {loops}, boss distance <3: {shortBoss}");
    }
}


