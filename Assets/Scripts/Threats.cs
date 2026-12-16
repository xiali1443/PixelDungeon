using UnityEngine;
using System.Collections.Generic;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        static readonly string[] variants={"","orc_warrior","pumpkin_dude","elf_f","wogol","doc","chort"};
        enum Danger { Burst, Shot, Ice, Snow, Jump, Laser, Clone, Dig, Charge }
        class Warning{
            public Danger kind;
            public Mob caster;
            public Vector2 from,to;
            public float delay,radius;
            public SpriteRenderer marker;
        }
        readonly List<Warning> warnings=new List<Warning>();
        readonly List<Warning> pillars=new List<Warning>();
        Sprite pixel;
        float chill;
        int Phase(Mob m)=>m.hp*3>m.max*2?1:m.hp*3>m.max?2:3;
        bool Blocked(Vector2 p,float radius){
            foreach(var wall in pillars)if((wall.to-p).sqrMagnitude<(.55f+radius)*(.55f+radius))return true;
            return false;
        }
        void ResetThreats(){
            foreach(var list in new[]{warnings,pillars}){
                foreach(var w in list)if(w.marker)Destroy(w.marker.gameObject);
                list.Clear();
            }
            chill=0;
        }
        void Warn(Danger kind,Vector2 to,float delay,float radius,Mob caster=null){
            Vector2 start=caster==null?to:(Vector2)caster.body.transform.position;
            bool line=kind==Danger.Shot||kind==Danger.Laser||kind==Danger.Charge;
            if(!pixel)pixel=art.BeamPixel();
            var sign=Draw("Warning",line?pixel:glow,line?(start+to)/2:to,line?7:3,radius*2.4f);
            if(line){
                sign.transform.rotation=Quaternion.Euler(0,0,Angle(to-start));
                sign.transform.localScale=new Vector3((to-start).magnitude,kind==Danger.Charge?.44f:kind==Danger.Laser?.16f:.077f,1);
            }else{
                Child(sign,art.Strip("Mira/danger_spawn_warning")[2],Vector2.zero,.94f,Color.white,3);
            }
            sign.color=new Color(1,.09f,.16f,.65f);
            warnings.Add(new Warning{kind=kind,from=start,to=to,delay=delay,radius=radius,caster=caster,marker=sign});
        }
        void TickThreats(float dt){
            chill-=dt;
            for(int i=pillars.Count-1;i>=0;i--)if((pillars[i].delay-=dt)<=0){
                Destroy(pillars[i].marker.gameObject);pillars.RemoveAt(i);
            }
            for(int i=warnings.Count-1;i>=0;i--){
                var w=warnings[i];var m=w.caster;
                var c=w.marker.color;c.a=.55f+.35f*Mathf.Sin(clock*19);w.marker.color=c;
                bool cancelled=m!=null&&m.hp<=0;
                if(!cancelled&&(w.delay-=dt)>0)continue;
                warnings.RemoveAt(i);Destroy(w.marker.gameObject);
                if(cancelled)continue;
                var d=(w.to-w.from).normalized;
                switch(w.kind){
                    case Danger.Charge:m.rush=.43f;m.facing=d;continue;
                    case Danger.Shot:
                        Fire(w.from,d,true);shots[shots.Count-1].velocity*=1.85f;continue;
                    case Danger.Laser:
                        var ray=Draw("Flare",pixel,(w.to+w.from)*.5f,8);
                        ray.color=new Color(1,.25f,.3f);
                        ray.transform.rotation=Quaternion.Euler(0,0,Angle(d));
                        ray.transform.localScale=new Vector3((w.to-w.from).magnitude,.36f,1);
                        Destroy(ray.gameObject,.23f);
                        float along=Mathf.Clamp(Vector2.Dot(player-w.from,d),0,(w.to-w.from).magnitude);
                        if((player-w.from-d*along).magnitude<.52f)DamagePlayer();
                        continue;
                    case Danger.Ice:
                        if(Clear(w.to,.65f,true)&&(player-w.to).magnitude>1.25f&&!mobs.Exists(a=>Vector2.Distance(a.body.transform.position,w.to)<(a.boss?3:1.2f))){
                            w.marker=Draw("Ice",art.Icon("column"),w.to,4,1.3f);
                            w.marker.color=new Color(.4f,.9f,1);w.delay=4.25f;pillars.Add(w);
                        }
                        break;
                    case Danger.Snow:if((player-w.to).magnitude<w.radius)chill=1.15f;break;
                    case Danger.Dig:
                    case Danger.Jump:
                        if(Clear(w.to,m.boss?2.1f:.4f,true))m.body.transform.position=w.to;
                        break;
                    case Danger.Clone:
                        var copy=Draw("Shade",m.frames[0],w.to,5,1.6f);
                        copy.color=new Color(1,.45f,.8f,.7f);Destroy(copy.gameObject,1);
                        for(int j=-2;j<=2;j++)Fire(w.to,Turn((player-w.to).normalized,j*18),true);
                        continue;
                }
                if((player-w.to).magnitude<w.radius)DamagePlayer();
                Fx(w.kind==Danger.Snow||w.kind==Danger.Ice?"Mira/ice_shatter":"Mira/fire_burst",w.to,w.radius*2.35f);
                shake=Mathf.Max(.09f,shake);
            }
        }
        void BossMove(Mob m,Vector2 p,Vector2 d){
            int phase=Phase(m),n=m.sequence++;
            m.cooldown=3.5f-.48f*phase;
            if(Act==0){
                if(n%3==0){
                    Warn(Danger.Burst,p,.75f,3.65f,m);
                    if(phase>=2)for(int k=0;k<5;k++)Warn(Danger.Burst,p+d*(2+k*1.7f),.85f+k*.16f,1.25f,m);
                }else if(n%3==1)Warn(Danger.Charge,p+d*8,.75f,1,m);
                else{
                    for(int j=0;j<phase+2;j++)Warn(Danger.Burst,player+Turn(Vector2.right,j*137)*j*.96f,.8f+j*.15f,1.35f,m);
                }
                if(phase==3)for(int j=0;j<2;j++)Warn(Danger.Jump,Vector2.Lerp(player,Center(here),j*.45f),1.15f+j*.65f,2,m);
            }else if(Act==1){
                for(int j=-2;j<=2;j++){
                    Vector2 target=player+Turn(d,90)*j*1.55f;
                    if(Inside(target,.52f))Warn(Danger.Ice,target,.94f+Mathf.Abs(j)*.14f,1,m);
                }
                if(phase>=2)Warn(Danger.Snow,player,1.3f,3.5f,m);
                if(phase==3)for(int j=0;j<8;j++)Warn(Danger.Snow,Center(here)+Turn(Vector2.right,j*45)*4,1.65f,1.22f,m);
            }else{
                for(int j=1-phase;j<phase;j++)Warn(Danger.Laser,p+Turn(d,j*26)*16,.87f,1,m);
                if(phase>=2)for(int j=-1;j<=1;j+=2)Warn(Danger.Clone,Center(here)+Vector2.right*j*5,1.32f,1,m);
                if(phase==3)for(int j=0;j<6;j++)Warn(Danger.Burst,player+Turn(d,60*j)*(.82f*j),1+j*.17f,1.6f,m);
            }
        }
        bool ActionFor(Mob m,int index,float dt){
            Vector2 p=m.body.transform.position,delta=player-p;
            if(m.digging>0){
                m.digging-=dt;
                m.body.color=new Color(.45f,.32f,.5f,.35f);
                if(m.digging<=0)m.body.color=Color.white;
                return true;
            }
            if(m.rush>0){
                m.rush-=dt;m.body.transform.position=Move(p,m.facing*dt*18,m.boss?2.1f:.36f,true);
                if(delta.magnitude<(m.boss?2:1))DamagePlayer();
                return true;
            }
            if(m.type==2&&m.sequence>0)m.flash=.12f;
            if(m.type==1)m.facing=Turn(m.facing,Mathf.Clamp(Vector2.SignedAngle(m.facing,delta),-dt*82,dt*82));
            if((m.cooldown-=dt)>0)return false;
            m.cooldown=m.elite?2.6f:3.65f;
            if(m.boss){BossMove(m,p,delta.normalized);return false;}
            switch(m.type){
                case 1:if(m.elite)Warn(Danger.Charge,p+delta.normalized*6,.55f,1,m);break;
                case 2:
                    if(delta.magnitude<2.2f){
                        if(m.sequence++==0){Warn(Danger.Burst,p,.72f,m.elite?3:2.3f);m.cooldown=.73f;m.speed=0;}
                        else{Hurt(index,1000,"Tiny/explosion_arcane",0,true);return true;}
                    }else m.cooldown=.1f;
                    break;
                case 3:
                    if(Visible(p)){Warn(Danger.Shot,p+delta.normalized*15,.87f,1,m);m.slow=1;}
                    else m.cooldown=.42f;
                    break;
                case 4:
                    if(m.sequence<2&&mobs.Count<15){
                        var where=p+delta.normalized*1.5f;
                        if(!Clear(where,.36f,true))break;
                        var anim=Cycle("tiny_zombie_run");m.sequence++;
                        mobs.Add(new Mob{body=Draw("Servant",anim[0],where,4),frames=anim,hp=4+Act,max=4+Act,speed=3});
                        Fx("Mira/danger_spawn_pop",where,2);
                    }break;
                case 5:
                    foreach(var other in mobs)if(other!=m&&other.hp<other.max&&Vector2.Distance(other.body.transform.position,p)<6){
                        other.hp=Mathf.Min(other.max,other.hp+(m.elite?5:3));Fx("Pixogen/HolyCross",other.body.transform.position,2);
                    }break;
                case 6:
                    m.digging=.9f;
                    Warn(Danger.Dig,player+delta.normalized*.6f,.91f,1.35f,m);
                    m.slow=1;Fx("Kitchen/dash_dust",p,2);break;
                default:
                    if(m.elite&&Visible(p))Warn(Danger.Shot,p+delta.normalized*14,1,1,m);
                    break;
            }
            return false;
        }
    }
}
