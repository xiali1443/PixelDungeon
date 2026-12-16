using System;
using System.Collections.Generic;

namespace EmberMine
{
    public enum RoomKind { Entrance, Battle, Elite, Treasure, Encounter, Boss, Exit }

    // Pure C# so the floor plan can be tested without starting the editor.
    public sealed class FloorPlan
    {
        public const int Side = 5, PitchX = 29, PitchY = 19;
        public const int Width = Side * PitchX, Height = Side * PitchY;
        public sealed class Room
        {
            public int Col, Row, Rx, Ry, Distance;
            public int X => Col * PitchX + PitchX / 2;
            public int Y => Row * PitchY + PitchY / 2;
            public RoomKind Kind = RoomKind.Battle;
            public readonly List<Room> Links = new List<Room>();
            public bool Contains(int x,int y) => Math.Abs(x-X)<=Rx && Math.Abs(y-Y)<=Ry;
        }

        public readonly int Seed, Stage;
        public int Chapter => Stage/3;
        public bool HasBoss => Stage%3==2;
        public bool IsShop { get; }
        public Room Treasure { get; private set; }
        public Room Encounter { get; private set; }
        public static int StageSeed(int run,int stage) => unchecked(run + stage*486187739);
        public readonly List<Room> Rooms = new List<Room>();
        public readonly Room[,] Slots = new Room[Side,Side];
        public readonly bool[,] Ground = new bool[Width,Height];
        public Room Start => Rooms[0];
        public Room EndRoom { get; private set; }
        readonly Random rng;
        static readonly int[] DX = {0,1,0,-1}, DY = {1,0,-1,0};

        public bool Open(int x,int y) => x>=0 && x<Width && y>=0 && y<Height && Ground[x,y];

        Room Add(int x,int y,Room parent)
        {
            var r = new Room {Col=x,Row=y, Rx=rng.Next(8,13), Ry=rng.Next(5,8)};
            Rooms.Add(r);
            Slots[x,y]=r;
            if (parent!=null) Link(parent,r);
            return r;
        }
        static void Link(Room a,Room b) { a.Links.Add(b); b.Links.Add(a); }

        public FloorPlan(int runSeed,int stage=0)
        {
            if(stage<0 || stage>=9) throw new ArgumentOutOfRangeException(nameof(stage));
            Stage=stage;
            Seed=StageSeed(runSeed,stage);
            // Each chapter has both outcomes. The third encounter remains a coin toss.
            int rotation=new Random(StageSeed(runSeed,Chapter)^0x3519).Next(3);
            int eventIndex=(stage%3+rotation)%3;
            IsShop=eventIndex==0 || (eventIndex==2 && new Random(Seed^0xA813).Next(2)==0);
            rng=new Random(Seed);
            int count=rng.Next(12,19);
            // Retry compact layouts that would place the boss by the entrance.
            for(int attempt=0;attempt<64;attempt++)
            {
                Rooms.Clear();
                Array.Clear(Slots,0,Slots.Length);
                EndRoom=null;
                BuildGraph(count);
                if(EndRoom.Distance>=3 && Rooms.Exists(r=>r.Links.Count>=3)) break;
            }
            Populate();
        }

        void BuildGraph(int count)
        {
            Add(2,2,null);
            var frontier=new List<(Room parent,int x,int y)>();
            while(Rooms.Count<count)
            {
                frontier.Clear();
                foreach(var r in Rooms)
                for(int d=0;d<4;d++)
                {
                    int x=r.Col+DX[d], y=r.Row+DY[d];
                    if(x>=0 && y>=0 && x<Side && y<Side && Slots[x,y]==null)
                        frontier.Add((r,x,y));
                }
                var edge=frontier[rng.Next(frontier.Count)];
                Add(edge.x,edge.y,edge.parent);
            }
            // Leave the last room as a guaranteed dead end. Loops never pass through it.
            var loops=new List<(Room a,Room b)>();
            for(int i=0;i<count-1;i++)
            for(int j=i+1;j<count-1;j++)
            {
                var a=Rooms[i]; var b=Rooms[j];
                if(Math.Abs(a.Col-b.Col)+Math.Abs(a.Row-b.Row)==1 && !a.Links.Contains(b))
                    loops.Add((a,b));
            }
            int extra=rng.Next(1,4);
            while(loops.Count>0 && extra-->0)
            {
                int i=rng.Next(loops.Count);
                Link(loops[i].a,loops[i].b);
                loops.RemoveAt(i);
            }
            // Compute actual shortest paths after loops, then choose a remote single-entry boss.
            var queue=new Queue<Room>();
            foreach(var r in Rooms) r.Distance=-1;
            Start.Distance=0; Start.Kind=RoomKind.Entrance;
            queue.Enqueue(Start);
            while(queue.Count>0)
            {
                var r=queue.Dequeue();
                foreach(var b in r.Links)
                    if(b.Distance<0) { b.Distance=r.Distance+1; queue.Enqueue(b); }
            }
            foreach(var r in Rooms)
                if(r!=Start && r.Links.Count==1 && (EndRoom==null || r.Distance>EndRoom.Distance)) EndRoom=r;
        }

        void Populate()
        {
            EndRoom.Kind=HasBoss?RoomKind.Boss:RoomKind.Exit; EndRoom.Rx=12; EndRoom.Ry=7;
            var free=Rooms.FindAll(r=>r.Kind==RoomKind.Battle);
            var ends=free.FindAll(r=>r.Links.Count==1);
            var choices=ends.Count>0 ? ends : free;
            var treasure=choices[rng.Next(choices.Count)];
            Treasure=treasure; treasure.Kind=RoomKind.Treasure; free.Remove(treasure);
            var shop=free[rng.Next(free.Count)];
            Encounter=shop; shop.Kind=RoomKind.Encounter; free.Remove(shop);
            free[rng.Next(free.Count)].Kind=RoomKind.Elite;
            foreach(var r in Rooms) Carve(r);
            foreach(var r in Rooms)
            foreach(var b in r.Links)
            {
                if(b.X>r.X) for(int x=r.X;x<=b.X;x++) for(int d=-1;d<=1;d++) Ground[x,r.Y+d]=true;
                if(b.Y>r.Y) for(int y=r.Y;y<=b.Y;y++) for(int d=-1;d<=1;d++) Ground[r.X+d,y]=true;
            }
        }
        void Carve(Room r)
        {
            int bevel=rng.Next(0,4);
            for(int x=-r.Rx;x<=r.Rx;x++)
            for(int y=-r.Ry;y<=r.Ry;y++)
                if(r.Rx-Math.Abs(x)+r.Ry-Math.Abs(y)>=bevel)
                    Ground[r.X+x,r.Y+y]=true;
            if(r.Kind!=RoomKind.Battle && r.Kind!=RoomKind.Elite) return;
            // Cover stays off the central routes. A clear outer lane surrounds each block.
            int mask=rng.Next(1,16);
            for(int i=0;i<4;i++)
            {
                if((mask & (1<<i))==0) continue;
                int sx=(i%2==0)?1:-1, sy=i<2?1:-1;
                int dx=rng.Next(3,r.Rx-3), dy=rng.Next(2,r.Ry-2);
                for(int x=0;x<2;x++)
                for(int y=0;y<2;y++)
                    Ground[r.X+sx*(dx+x),r.Y+sy*(dy+y)]=false;
            }
        }
    }
}


