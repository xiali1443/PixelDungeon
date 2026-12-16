using UnityEngine;
using System.Collections.Generic;
using Room=EmberMine.FloorPlan.Room;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        int MaxArmor=>3+offerings+perks[21]+(role==1?1:0);
        int MaxLife=>6+perks[23]+hearts-offerings;
        int armor,wave;
        float restoreIn,waveWait,portalAge;
        bool Fighting=>mobs.Count!=0||waveWait>0;
        int WaveSize=>here.Kind==RoomKind.Boss?1:here.Kind==RoomKind.Battle?6+2*((here.Col+here.Row)%2):10;
        readonly List<Vector2> spawns=new List<Vector2>();
        void Seal(Room link)
        {
            var normal=(Center(link)-Center(here)).normalized;
            var tangent=new Vector2(normal.y,normal.x);
            var origin=Center(here)+normal*((normal.x==0?here.Ry:here.Rx)+1);
            for(int i=-1;i<=1;i++){
                var gate=Draw("Sealed",art.Icon("wall_banner_red"),origin+tangent*i,4);
                gate.color=new Color(1,.64f,.72f);gates.Add(gate);
            }
        }
        void Enter(Room r)
        {
            if(here!=r)ClearDeployments();
            here=r;SetNearby();wave=0;
            if(!visited.Add(r))return;
            if(r.Kind==RoomKind.Secret)Note(3);
            if((int)r.Kind>=7&&r.Kind!=RoomKind.Trial)return;
            if(r.Kind==RoomKind.Trial)trialTime=38;
            if(r.Kind==RoomKind.Entrance || r==floor.Treasure)return;
            if(r==floor.Encounter){RevealEvent();if(floor.IsShop)return;}
            roomHits=runHits;
            foreach(var link in r.Links)Seal(link);
            wave=1;PlanWave();SpawnWave();
        }
        void PlanWave()
        {
            spawns.Clear();
            var rng=new System.Random(floor.Seed^here.X*97^here.Y*733^wave*6323);
            if(here.Kind==RoomKind.Boss){spawns.Add(Center(here));return;}
            // Sample open cells at least four tiles away. Reserve space around each spawn.
            var cells=new List<Vector2>();
            for(int y=-here.Ry+1;y<here.Ry;y++)
            for(int x=-here.Rx+1;x<here.Rx;x++){
                var p=Center(here)+new Vector2(x,y);
                if(Clear(p,.41f,true)&&(player-p).sqrMagnitude>=16 &&
                    !nearby.Exists(prop=>prop.hp>0&&(prop.point-p).sqrMagnitude<1.1f))cells.Add(p);
            }
            for(int i=cells.Count-1;i>0;i--){int j=rng.Next(i+1);var q=cells[i];cells[i]=cells[j];cells[j]=q;}
            for(int spacing=6;spacing>=1 && spawns.Count<WaveSize;spacing--)
                foreach(var p in cells){
                    if(spawns.Exists(other=>(p-other).sqrMagnitude<spacing))continue;
                    spawns.Add(p);if(spawns.Count==WaveSize)break;
                }
        }
        void SpawnWave()
        {
            bool boss=here.Kind==RoomKind.Boss,elite=here.Kind==RoomKind.Elite||here.Kind==RoomKind.Exit;
            int shooters=1+Act+(elite||wave==2?1:0);
            for(int i=0;i<spawns.Count;i++){
                Vector2 p=spawns[i];
                bool ranged=boss||i>=spawns.Count-shooters;
                string name=boss?bossActors[Act]:ranged?"orc_shaman":elite?"masked_orc":(i%3==1||Act==1)?"skelet":Act==2?"imp":"goblin";
                int type=boss||i<2?0:1+(i+wave*3+here.Row+stage)%6;
                if(!boss&&i>=spawns.Count-Mathf.Min(2,shooters)){type=0;ranged=true;}
                if(type>0){name=variants[type];ranged=false;}
                var cycle=Cycle(name+"_run");
                var body=Draw(name,cycle[0],p,4,boss?2.15f+.18f*Act:elite?1.15f:1);
                Child(body,shadow,Vector2.down*.52f,boss?2.6f:1.1f,Color.white,2);
                int hp=boss?96+Act*66:(elite?9:6)+stage+(wave-1);
                if(type==2)hp=Mathf.Max(3,hp/2);
                if(elite&&!boss)Child(body,glow,Vector2.zero,2,new Color(1,.38f,.04f,.34f),2);
                if(type==1)Child(body,mirrorIcon,new Vector2(0,.28f),.8f,Color.white,5);
                mobs.Add(new Mob{type=type,elite=elite,cooldown=1.5f+i*.21f,facing=(player-p).normalized,body=body,frames=cycle,hp=hp,max=hp,speed=boss?2.4f+Act*.3f:
                    (type==2?3.9f:elite?2.55f:2.15f)+Act*.23f+(wave-1)*.18f,
                    boss=boss,ranged=ranged,cast=boss?1.25f:1.05f+(i%4)*.28f});
                Fx("Mira/danger_spawn_pop",p,1.85f);
            }
            flowTarget=-1;
            if(wave==2)grace=Mathf.Max(grace,.42f);
        }
        void FinishWave()
        {
            ResetThreats();
            foreach(var s in shots) if(s.enemy)s.life=0;
            if(wave==1 && here.Kind!=RoomKind.Boss){
                wave=2;waveWait=1.15f;PlanWave();
                foreach(var p in spawns)Fx("Mira/danger_spawn_warning",p,1.9f);
                return;
            }
            foreach(var g in gates)Destroy(g.gameObject);
            gates.Clear();
            if(health>0)ClearRoom();
        }
        void TickRoom(float dt)
        {
            if(Fighting&&here.Kind==RoomKind.Trial)trialTime=Mathf.Max(0,trialTime-dt);
            if(waveWait>0 && (waveWait-=dt)<=0){waveWait=0;SpawnWave();}
            if(armor<MaxArmor && (restoreIn-=dt)<=0){
                armor++;restoreIn=1.25f;
                if(armor==MaxArmor)Fx("Mira/radiant_aegis",player,1.8f);
            }
            if(exit){
                portalAge+=dt;
                bool open=portalAge<10/12f;
                var frames=art.Strip(open?"Mira/arcane_portal_open":"Mira/arcane_portal_idle");
                exit.sprite=frames[((int)(portalAge*12)-(open?0:10))%frames.Length];
            }
        }
    }
}
