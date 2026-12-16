using UnityEngine;
using System.Collections.Generic;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        // Pending attacks own their snapshot of damage and direction, even if the player swaps slots.
        sealed class PendingCast
        {
            public Item source;
            public Vector2 at,dir;
            public int damage,passes;
            public float remaining,speed;
            public SpriteRenderer rune;
        }
        readonly List<PendingCast> pendingCasts=new List<PendingCast>();
        void ClearDeployments()
        {
            foreach(var cast in pendingCasts)if(cast.rune)Destroy(cast.rune.gameObject);
            pendingCasts.Clear();
            if(pet==Item.Turret&&familiar)station=player;
            bootFlight=false;
        }
        void ResetExpansion(){
            ClearDeployments();RemoveSatellites();ClearHalo();
            charm=Item.None;charmTime=0;repairTime=5;
        }
        bool OpenLine(Vector2 from,Vector2 to){
            int count=Mathf.CeilToInt((to-from).magnitude*5);
            for(int i=1;i<count;i++)if(!Clear(Vector2.Lerp(from,to,(float)i/count),.04f,Fighting))return false;
            return true;
        }
        Vector2 Ground(Vector2 dir,float range){
            Vector2 at=player;
            for(float d=.1f;d<=range+.001f;d+=.1f){
                var p=player+dir*d;
                if(!Clear(p,.13f,Fighting))break;
                at=p;
            }
            return at;
        }
        void Trace(Vector2 from,Vector2 to,string strip="Mira/ion_laser_mid",float size=.41f)
        {
            Vector2 delta=to-from;
            if(delta.sqrMagnitude<.01f)return;
            var spark=Draw("Link",art.Strip(strip)[3],(from+to)*.5f,7);
            spark.transform.rotation=Quaternion.Euler(0,0,Angle(delta));
            spark.transform.localScale=new Vector3(delta.magnitude*.5f,size,1);
            effects.Add(new Effect{body=spark,frames=new[]{spark.sprite},fps=7});
        }
        void Burst(Vector2 at,float radius,int damage,string effect,Mob except=null,float push=.18f)
        {
            Fx(effect,at,radius*2.15f);
            BlastProps(at,radius,damage);
            for(int i=mobs.Count-1;i>=0;i--){
                var m=mobs[i];Vector2 to=m.body.transform.position;
                if(m==except||Vector2.Distance(at,to)>radius+(m.boss?1:0)||!OpenLine(at,to))continue;
                Hurt(i,damage,"Magic/spark",push);
            }
        }
        void PlaceCharge(Item mode,Vector2 p,int power,float time)
        {
            string effect=mode==Item.Mine?"Mira/ember_forge_wheel":mode==Item.Starfall?"Mira/void_eye":"Mira/frost_glyph";
            var marker=Draw("Fuse",art.Strip(effect)[4],p,3,2.7f);
            pendingCasts.Add(new PendingCast{source=mode,at=p,damage=power,remaining=time,rune=marker});
        }
        void TickExpansion(float dt)
        {
            TickCharm(dt);
            for(int i=pendingCasts.Count-1;i>=0;i--){
                var c=pendingCasts[i];c.remaining-=dt;
                if(c.rune){
                    c.rune.transform.Rotate(0,0,140*dt);
                    c.rune.transform.localScale=Vector3.one*(2.5f+.25f*Mathf.Cos(c.remaining*13));
                }
                if(c.source==Item.Mine&&c.remaining<2.8f)
                    foreach(var m in mobs)if(Vector2.Distance(c.at,m.body.transform.position)<(m.boss?2.7f:1.55f)&&OpenLine(c.at,m.body.transform.position)){c.remaining=0;break;}
                if(c.remaining>0)continue;
                pendingCasts.RemoveAt(i);
                if(c.rune)Destroy(c.rune.gameObject);
                if(c.source==Item.Echo){
                    Fire(c.at,c.dir,false,c.damage,0);
                    var arrow=shots[shots.Count-1];
                    arrow.passes=c.passes;arrow.velocity=c.dir*c.speed;arrow.seeking=Has(9);
                    arrow.body.transform.localScale=new Vector3(2.65f,1.18f,1);
                    Sound(1,.38f);
                }else{
                    Sound(2,.37f);
                    if(c.source==Item.Starfall)Fx("Mira/lightning_strike",c.at+Vector2.up*1.4f,4.6f);
                    Burst(c.at,c.source==Item.Mine?2.85f:2.35f,c.damage,c.source==Item.Starfall?"Mira/void_collapse":
                        c.source==Item.Mine?"Mira/fire_burst":"Mira/shock_impact_ring");
                }
            }
        }
        bool SpecialMelee()
        {
            if(Equipped==Item.Disc||Equipped==Item.Tempest){
                BeginParry(2.65f,.05f);
                int count=Hand.hits+perks[4]*2;
                int power=Pow(Hand.damage)+perks[1];
                for(int i=0;i<count;i++){
                    Vector2 dir=Turn(aim,(i-(count-1)*.5f)*18);
                    Fire(player,dir,false,power,2);
                    var s=shots[shots.Count-1];
                    s.technique=Equipped;s.seeking=s.bounce=false;s.life=2.4f;s.passes=100;
                    s.body.sprite=Hand.icon;s.body.transform.localScale=Vector3.one;
                    Child(s.body,art.Strip("Mira/steel_spin")[3],Vector2.zero,2.65f,Color.white,8);
                }
                Fx("Mira/steel_spin",player+aim,2.65f);
                Smash(player,aim,2,.1f,power);
                return true;
            }
            if(Equipped==Item.Quake){
                BeginParry(3.75f,-.12f);StrikeArc(3.75f,-.12f,.24f);
                var target=Ground(attackDir,2.35f);
                Fx("Mira/ember_impact_ring",target,4.3f);
                PlaceCharge(Item.Quake,target,Pow(Hand.extra),.5f);return true;
            }
            if(Equipped!=Item.Pike)return false;
            float reach=4.65f*(Has(31)?1.25f:1);
            BeginParry(reach,.89f);
            int damage=Pow(Hand.damage)+2*perks[1];
            Smash(player,aim,reach,.965f,damage);
            var end=Ground(aim,reach);
            Trace(player,end,"Mira/ion_laser_mid",.56f);
            Fx("Mira/shock_thrust",end-aim*.65f,3.25f,Angle(aim));
            for(int i=mobs.Count-1;i>=0;i--){
                var m=mobs[i];Vector2 at=m.body.transform.position,v=at-player;
                float along=Vector2.Dot(v,aim),r=m.boss?1.7f:.65f;
                if(along<0||along>reach+r*.5f||(v-aim*along).magnitude>r+.22f||!Visible(at))continue;
                bool tip=along>=reach*.63f;
                Hurt(i,tip?damage*2:damage,tip?"Mira/steel_crit_burst":"Mira/steel_hit_spark",.22f);
            }
            return true;
        }
        void EmpowerArrow(Vector2 origin,Vector2 direction){
            var s=shots[shots.Count-1];
            if(Equipped==Item.Echo){
                for(int i=1;i<=2;i++)pendingCasts.Add(new PendingCast{source=Item.Echo,at=origin,dir=direction,
                    damage=s.damage,passes=s.passes,speed=s.velocity.magnitude,remaining=i*.105f});
            }else if(Equipped==Item.Starfall||Equipped==Item.StormBow){
                s.technique=Equipped;s.passes+=2;
                s.body.color=Equipped==Item.Starfall?new Color(1.8f,.8f,2):new Color(.85f,1.7f,2);
            }
        }
        bool FireSpecial(Vector2 at,Vector2 dir)
        {
            if(Equipped!=Item.Shard&&Equipped!=Item.Skip&&Equipped!=Item.Mine)return false;
            Fire(at,dir,false,Pow(Hand.damage),Equipped==Item.Shard?4:Equipped==Item.Skip?3:1);
            var s=shots[shots.Count-1];s.technique=Equipped;
            if(Equipped==Item.Mine){s.velocity=dir*12;s.seeking=false;}
            if(Equipped==Item.Skip)s.passes=3+perks[11];
            return true;
        }
        void SplitShot(Shot s,Vector2 at,Mob hit=null)
        {
            Fx("Mira/void_collapse",at,2.5f);
            for(int i=-1;i<=1;i++){
                Fire(at,Turn(s.velocity.normalized,i*21),false,Mathf.RoundToInt(s.damage*.6f),5);
                var fragment=shots[shots.Count-1];fragment.seeking=Has(9);
                if(hit!=null)fragment.hits=new HashSet<Mob>{hit};
            }
            s.life=0;
        }
        static bool ReturningBlade(Shot s)=>s.technique==Item.Disc||s.technique==Item.Tempest;
        void Recall(Shot s,Vector2 at){
            s.returning=true;s.hits?.Clear();
            s.velocity=(player-at).normalized*16;
        }
        void PrepareTechnique(Shot s,Vector2 p,float dt){
            if(!ReturningBlade(s))return;
            s.body.transform.Rotate(0,0,-740*dt);
            if(s.returning){
                if(Vector2.Distance(p,player)<.48f)s.life=0;
                else s.velocity=(player-p).normalized*16;
            }
        }
        bool TechniqueWall(Shot s,Vector2 p){
            if(ReturningBlade(s)&&!s.returning){Recall(s,p);return true;}
            if(s.technique==Item.Mine){PlaceCharge(Item.Mine,p,s.damage,3);s.life=0;return true;}
            return false;
        }
        bool TechniqueTravel(Shot s,Vector2 p){
            if(ReturningBlade(s)){
                if(!s.returning&&s.distance>=(Has(31)?9.4f:7.5f)){Recall(s,p);return true;}
                if(s.returning&&Vector2.Distance(p,player)<.48f){s.life=0;return true;}
            }
            if(s.technique==Item.Shard&&s.distance>=4){SplitShot(s,p);return true;}
            if(s.technique==Item.Mine&&s.distance>=4.8f){PlaceCharge(Item.Mine,p,s.damage,3);s.life=0;return true;}
            return false;
        }
        Mob ClosestTarget(Vector2 origin,float range,HashSet<Mob> exclude=null){
            Mob result=null;
            foreach(var m in mobs){
                if(exclude!=null&&exclude.Contains(m))continue;
                Vector2 p=m.body.transform.position;
                float d=(p-origin).magnitude;
                if(d>=range||!OpenLine(origin,p))continue;
                result=m;range=d;
            }
            return result;
        }
        bool TechniqueImpact(Shot s,Mob m,Vector2 p,int index){
            switch(s.technique){
                case Item.Mine:
                    PlaceCharge(Item.Mine,p,s.damage,3);s.life=0;return true;
                case Item.Shard:
                    Hurt(index,s.damage,"Magic/spark",.08f);SplitShot(s,p,m);return true;
                case Item.Skip:
                    Hurt(index,s.damage,"Mira/steel_hit_spark",.08f);
                    if(s.hits==null)s.hits=new HashSet<Mob>();
                    s.hits.Add(m);
                    var next=ClosestTarget(p,6.5f,s.hits);
                    if(s.passes--<=0||next==null){s.life=0;return true;}
                    var to=(Vector2)next.body.transform.position;
                    Trace(p,to);s.velocity=(to-p).normalized*s.velocity.magnitude;s.life=1;
                    s.body.transform.rotation=Quaternion.Euler(0,0,Angle(s.velocity));return true;
                case Item.Starfall:
                    PlaceCharge(Item.Starfall,m.body.transform.position,Mathf.RoundToInt(s.damage*10f/21f),.4f);break;
                case Item.StormBow:
                    // The direct hit is handled by the normal piercing path. Splash runs after it.
                    Fx("Mira/lightning_strike",p+Vector2.up*1.3f,4.1f);break;
            }
            return false;
        }
    }
}
