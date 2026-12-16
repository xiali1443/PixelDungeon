using System.Collections.Generic;
using UnityEngine;
using Room = EmberMine.FloorPlan.Room;

namespace EmberMine
{
    public sealed partial class MineRun : MonoBehaviour
    {
        [Tooltip("0 = random at Play. R starts a new campaign, T replays this campaign.")]
        public int seed;
        [Range(.5f,2)] public float slashScale=1;
        class Mob
        {
            public SpriteRenderer body;
            public Sprite[] frames;
            public int hp,max,phase;
            public float speed,flash,cast,slow;
            public bool ranged,boss,elite;
            public int type,sequence;
            public float cooldown,rush,digging;
            public Vector2 facing;
        }
        class Shot
        {
            public SpriteRenderer body;
            public Vector2 velocity;
            public bool enemy;
            public int damage,style;
            public Item technique;
            public float distance;
            public bool returning;
            public HashSet<Mob> hits;
            public int passes;
            public bool bounce,seeking;
            public Sprite[] anim;
            public float life;
        }
        class Effect
        {
            public SpriteRenderer body;
            public Sprite[] frames;
            public float age,fps;
        }
        readonly List<Mob> mobs=new List<Mob>();
        readonly List<Shot> shots=new List<Shot>();
        readonly List<Effect> effects=new List<Effect>();
        readonly HashSet<Room> visited=new HashSet<Room>();
        readonly MineArt art=new MineArt();
        FloorPlan floor;
        Room here;
        Camera cam;
        SpriteRenderer hero,world,blade,cache,scarf;
        readonly Sprite[] tails=new Sprite[4];
        float skill;
        Vector2 cameraFocus;
        readonly List<SpriteRenderer> gates=new List<SpriteRenderer>();
        Sprite[] idle,run;
        Sprite glow,shadow;
        Transform content;
        Vector2 player,aim=Vector2.right,dashDir,attackDir;
        float swing,dash,ready,grace,shake,clock,elapsed;
        int health,coins,slot;
        int level=>Act;
        bool complete;

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void PreviewInEmptyScene()
        {
            // The Hub can open this project on an unsaved empty scene on first import.
            var s=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(s.path=="" && s.rootCount<=2 && !Object.FindFirstObjectByType<MineRun>())
                new GameObject("MineRun (Preview)").AddComponent<MineRun>();
        }
#endif
        SpriteRenderer Draw(string label,Sprite sprite,Vector2 pos,int layer,float scale=1)
        {
            var body=new GameObject(label).AddComponent<SpriteRenderer>();
            body.transform.SetParent(content,false);
            body.transform.position=pos;
            body.transform.localScale=Vector3.one*scale;
            body.sprite=sprite;
            body.sortingOrder=layer;
            return body;
        }
        void Child(SpriteRenderer parent,Sprite sprite,Vector2 offset,float scale,Color color,int layer)
        {
            var child=Draw("Detail",sprite,Vector2.zero,layer,scale);
            child.transform.SetParent(parent.transform,false);
            child.transform.localPosition=offset;
            child.color=color;
        }
        Sprite[] Cycle(string name)
        {
            var frames=new Sprite[4];
            for(int i=0;i<4;i++) frames[i]=art.Icon(name+"_anim_f"+i);
            return frames;
        }
        void Start()
        {
            hudFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Noto Sans CJK SC","Arial"},15);
            cam=Training?owner.cam:Camera.main;
            if(!cam) cam=new GameObject("Mine Camera").AddComponent<Camera>();
            cam.orthographic=true;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color32(10,10,23,255);
            glow=art.Glow(); shadow=art.Glow(true);
            idle=Cycle("wizzard_m_idle"); run=Cycle("wizzard_m_run");
            for(int i=0;i<4;i++) tails[i]=art.Scarf(i);
            InitArsenal();
            if(Training){InitTraining();return;}
            InitHall();
            InitAudio();
            NewRun(seed==0?Random.Range(1,99999999):seed);
        }

        void LoadStage()
        {
            ReleaseMap();
            if(content) {content.gameObject.SetActive(false);Destroy(content.gameObject);}
            content=new GameObject("Floor "+Code(stage)).transform;
            content.SetParent(transform,false);
            floor=new FloorPlan(runSeed,stage);
            world=Draw("Mine",art.Paint(floor),new Vector2((FloorPlan.Width-1)*.5f,(FloorPlan.Height-1)*.5f),0);
            player=new Vector2(floor.Start.X,floor.Start.Y); here=floor.Start;
            PlaceRewards();
            skill=0;gates.Clear();cameraFocus=player;visited.Clear(); visited.Add(here); mobs.Clear(); effects.Clear(); shots.Clear();
            flowTarget=-1; elapsed=1000; swing=dash=ready=grace=shake=clock=0;
            aim=attackDir=Vector2.right;
            wave=0;waveWait=portalAge=lungeTime=0;
            SetupProps();
            SetupSites();ResetLights();
            hero=Draw("Scout",idle[0],player,6,1.12f);
            scarf=Draw("Scarf",tails[0],player,5);
            Child(hero,shadow,Vector2.down*.51f,1.3f,Color.white,2);
            Child(hero,glow,Vector2.zero,6,new Color(.15f,.72f,1,.13f),1);
            StartWeapons();
            ResetThreats();
            Follow();
            Debug.Log($"[EmberMine] Ready / run {runSeed} / stage {Code(stage)} / {floor.Rooms.Count} rooms / 19 art packs");
        }

        void Decorate()
        {
            var rng=new System.Random(floor.Seed^7865);
            foreach(var room in floor.Rooms)
            for(int i=0;i<4;i++)
            {
                int sx=i%2==0?1:-1, sy=i<2?1:-1;
                int x=room.X+sx*(room.Rx-1),y=room.Y+sy*(room.Ry-1);
                if(!floor.Open(x,y)) continue;
                if(sy>0)
                {
                    var column=Draw("Pillar",art.Icon("column"),new Vector2(x,y+1),2);
                    Child(column,glow,new Vector2(0,-.6f),4,room.Kind==RoomKind.Boss?
                        new Color(1,.1f,.06f,.3f):new Color(.1f,.73f,1,.26f),1);
                }
                else if(rng.Next(2)==0)Draw("Skull",art.Icon("skull"),new Vector2(x,y),1);
                else MakeCrate(room,new Vector2(x,y));
            }
        }
        void Follow()
        {
            bool fighting=Fighting;
            float zoom=fighting?Mathf.Max(here.Ry*1.4f+.5f,(here.Rx+2.5f)/cam.aspect):Mathf.Max(7.6f,11f/cam.aspect);
            Vector2 target=fighting?new Vector2(here.X,here.Y-.32f):player;
            float weight=clock==0?1f:1-Mathf.Exp(-Time.deltaTime*(fighting?6:10));
            cameraFocus=Vector2.Lerp(cameraFocus,target,weight);
            cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,zoom,weight);
            Vector2 p=cameraFocus+new Vector2(Mathf.Sin(clock*207),Mathf.Cos(clock*169))*shake;
            cam.transform.position=new Vector3(Mathf.Round(p.x*16)/16,Mathf.Round(p.y*16)/16,-10);
        }
        bool Inside(Vector2 p,float radius)
            => Mathf.Abs(p.x-here.X)<here.Rx+.5f-radius && Mathf.Abs(p.y-here.Y)<here.Ry+.5f-radius;

        bool Clear(Vector2 p,float radius,bool locked)
        {
            if(Blocked(p,radius))return false;
            if(locked && !Inside(p,radius)) return false;
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
                if(!floor.Open(Mathf.RoundToInt(p.x+i*radius),Mathf.RoundToInt(p.y+j*radius))) return false;
            return true;
        }

        Vector2 Move(Vector2 pos,Vector2 by,float radius,bool locked)
        {
            int steps=1+(int)(by.magnitude/.18f);
            by/=steps;
            for(int i=0;i<steps;i++)
            {
                var target=pos+new Vector2(by.x,0);
                if(Clear(target,radius,locked)) pos=target;
                target=pos+new Vector2(0,by.y);
                if(Clear(target,radius,locked)) pos=target;
            }
            return pos;
        }

        bool Visible(Vector2 p)
        {
            int n=Mathf.CeilToInt(Vector2.Distance(player,p)*6);
            for(int i=1;i<n;i++)
            {
                Vector2 q=Vector2.Lerp(player,p,(float)i/n);
                if(!floor.Open(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.y))) return false;
            }
            return true;
        }


        // Rebuild one shared shortest-path field when the player crosses a tile boundary.
        readonly int[] distance=new int[FloorPlan.Width*FloorPlan.Height];
        readonly Queue<int> frontier=new Queue<int>();
        static readonly int[] steps={1,-1,FloorPlan.Width,-FloorPlan.Width};
        int flowTarget=-1;
        void Flow(int x,int y)
        {
            int w=FloorPlan.Width, target=y*w+x;
            if(flowTarget==target) return;
            flowTarget=target;
            System.Array.Clear(distance,0,distance.Length);
            distance[target]=1; frontier.Enqueue(target);
            while(frontier.Count>0)
            {
                int a=frontier.Dequeue();
                foreach(int step in steps)
                {
                    int b=a+step;
                    if(distance[b]==0 && here.Contains(b%w,b/w) && floor.Open(b%w,b/w))
                    { distance[b]=distance[a]+1; frontier.Enqueue(b); }
                }
            }
        }
        Vector2 Seek(Vector2 p)
        {
            const int w=FloorPlan.Width;
            int x=Mathf.RoundToInt(p.x),y=Mathf.RoundToInt(p.y),a=y*w+x,b=a;
            foreach(int step in steps)
                if(distance[a+step]>0 && distance[a+step]<distance[b]) b=a+step;
            if(b==a) return (player-p).normalized;
            var v=new Vector2(b%w,b/w)-p;
            if(Mathf.Abs(b-a)==1 && Mathf.Abs(y-p.y)>.12f) v=new Vector2(0,y-p.y);
            if(Mathf.Abs(b-a)==w && Mathf.Abs(x-p.x)>.12f) v=new Vector2(x-p.x,0);
            return v.normalized;
        }
        void Update()
        {
            if(trainer)return;
            if(Input.GetKeyDown(KeyCode.M)){if(Training)owner.ToggleAudio();else ToggleAudio();}
            if(Training&&PracticeKeys())return;
            if(hall||siteOpen||panel!=Panel.None||choosing||ShowingMap||!Training&&Input.GetKey(KeyCode.H)||complete||health<=0)CancelBow();
            if(hall){ReadHall();return;}
            if(siteOpen){ReadSite();return;}
            if(!Training && HandleRestart())return;
            if(Input.GetKeyDown(KeyCode.Escape)&&panel==Panel.None){CancelBow();OpenHall();return;}
            hintTime-=Time.deltaTime;
            if(!Input.GetMouseButton(0)) waitingClick=false;
            if(!Training&&Input.GetKey(KeyCode.H)&&health>0&&!complete)return;
            if(choosing) {ReadChoice();return;}
            if(panel!=Panel.None){ReadPanel();return;}
            if(ShowingMap && health>0 && !complete)return;
            float dt=Mathf.Min(.05f,Time.deltaTime);
            if(!testing && freeze>0){freeze-=dt;return;}
            TickFeedback(dt);
            skill-=dt;
            TickFx(dt);
            if(complete||health<=0){HideBeams();return;}
            if(!Training&&Input.GetKeyDown(KeyCode.E)){Interact();if(siteOpen||choosing||panel!=Panel.None){CancelBow();return;}}
            if(!Training){TickRoom(dt);runTime+=dt;}
            clock+=dt;elapsed+=dt;swing-=dt;grace-=dt;ready-=dt;dash-=dt;shake=Mathf.Max(0,shake-dt*1.65f);
            var move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")).normalized;
            if(Input.GetKeyDown(KeyCode.Space) && ready<=0)
            {
                Sound(0);shadowHits.Clear();
                dashDir=move==Vector2.zero?aim:move; dash=.14f; ready=DashDelay; grace=Mathf.Max(grace,.2f);
                Fx("Kitchen/dash_dust",player+Vector2.down*.48f,3.4f,Angle(dashDir));
            }
            if(dash>0)lungeTime=0;
            TickBoots();
            if(lungeTime>0)StepLunge(dt);
            else player=Move(player,(dash>0?dashDir*21f:move*6.6f*(Has(28)?1.15f:1)*(role==2?1.1f:1)*(chill>0?.65f:1))*dt,.32f,Fighting);
            if(dash>0 && Has(19))for(int j=mobs.Count-1;j>=0;j--){
                var m=mobs[j];
                if(((Vector2)m.body.transform.position-player).sqrMagnitude<4&&shadowHits.Add(m))Hurt(j,7+Act,"Magic/spark",.35f);
            }
            Follow();
            int x=Mathf.RoundToInt(player.x),y=Mathf.RoundToInt(player.y);
            var room=floor.Slots[x/FloorPlan.PitchX,y/FloorPlan.PitchY];
            if(room!=null && room!=here && Mathf.Abs(room.X-player.x)<room.Rx-.35f &&
                Mathf.Abs(room.Y-player.y)<room.Ry-.35f) Enter(room);
            Vector2 look=(Vector2)cam.ScreenToWorldPoint(Input.mousePosition)-player;
            if(look.sqrMagnitude>.001f) aim=look.normalized;
            scarf.sprite=tails[(int)(clock*(move==Vector2.zero?6:13))%4];
            scarf.flipX=aim.x<0;
            scarf.transform.position=player+new Vector2(aim.x<0?.85f:-.85f,.14f);
            hero.flipX=aim.x<0; hero.transform.position=player;
            hero.sprite=move==Vector2.zero&&lungeTime<=0?idle[(int)(clock*6)%4]:run[(int)(clock*12)%4];
            hero.color=grace>0 && (int)(grace*15)%2==1?new Color(1,.65f,.65f,.5f):Color.white;
            int choice=NumberKey();
            if(choice>=0 && choice!=slot) Equip(choice);
            if(!Training&&Input.GetKeyDown(KeyCode.Q) && skill<=0) Storm();
            UseWeapon(!waitingClick && Input.GetMouseButton(0),!waitingClick&&Input.GetMouseButtonDown(0),dt);
            if(Training)TickTargets(dt);
            else if(mobs.Count>0){Flow(x,y);TickEnemies(dt);}
            TickShots(dt);
        }
        void ReleaseMap()
        {
            if(world && world.sprite) { Destroy(world.sprite.texture); Destroy(world.sprite); }
        }
        void OnDestroy() { ReleaseMap();FreeAudio(); art.Dispose(); if(hudFont)Destroy(hudFont); }
    }
}
