using UnityEngine;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        static float Angle(Vector2 p)=>Mathf.Atan2(p.y,p.x)*Mathf.Rad2Deg;
        static Vector2 Turn(Vector2 dir,float degrees)=>Quaternion.Euler(0,0,degrees)*dir;
        void Fx(string clip,Vector2 at,float scale,float angle=0)
        {
            var frames=art.Strip(clip);
            var body=Draw(clip,frames[0],at,9,scale);
            body.transform.rotation=Quaternion.Euler(0,0,angle);
            if(clip=="Tiny/impact_ring_frost"||clip=="Pixogen/WaterWave"){
                body.sortingOrder=3; body.color=new Color(1,1,1,.5f);
            }
            effects.Add(new Effect {body=body,frames=frames,fps=clip.StartsWith("Tiny/")?18:clip.StartsWith("Manu/")?50:clip=="Cethiel/Fire"?15:clip=="Cethiel/Ice"?34:24});
        }
        void TickFx(float dt)
        {
            for(int i=effects.Count-1;i>=0;i--)
            {
                var e=effects[i];
                int frame=(int)((e.age+=dt)*e.fps);
                if(frame>=e.frames.Length) {Destroy(e.body.gameObject);effects.RemoveAt(i);}
                else e.body.sprite=e.frames[frame];
            }
        }
        void Fire(Vector2 origin,Vector2 dir,bool enemy,int power=1,int style=0)
        {
            var body=Draw(enemy?"Ember":"Spark",glow,origin,8,enemy?.95f:.7f);
            body.color=enemy?new Color(1,.04f,.15f):new Color(.12f,.94f,1);
            Child(body,glow,Vector2.zero,.45f,Color.white,9);
            if(!enemy && style==1) body.color=new Color(1,.39f,.08f);
            if(!enemy && style==3) body.color=new Color(1,.85f,.15f);
            if(!enemy && style==4) body.color=new Color(.86f,.17f,1);
            if(!enemy && style==2)
            {
                body.sprite=art.Strip("Kitchen/crescent_slash")[3];
                body.color=Color.white;
                body.transform.localScale=Vector3.one*2.4f;
                body.transform.rotation=Quaternion.Euler(0,0,Angle(dir));
                body.transform.GetChild(0).gameObject.SetActive(false);
            }
            shots.Add(new Shot{body=body,velocity=dir*(enemy?5.2f+.42f*Act:style==2?12:17),
                style=style,enemy=enemy,damage=power+level,life=enemy?4:1.45f});
        }
        // The cut works at swing startup and for a short active interval, never during recovery.
        float parryTime,parryReach,parryArc;
        Vector2 parryDirection;
        void BeginParry(float reach,float arc)
        {
            parryTime=Mathf.Min(.27f,swing*.58f);
            parryDirection=attackDir;parryReach=reach;parryArc=arc;
            foreach(var s in shots) if(s.enemy && s.life>0)
                TryParry(s,s.body.transform.position);
        }
        bool TryParry(Shot s,Vector2 p)
        {
            if(!s.enemy || s.life<=0 || parryTime<=0 || Hand.kind!=Kind.Melee) return false;
            Vector2 delta=p-player;
            if(delta.sqrMagnitude>parryReach*parryReach ||
                (parryArc>-1 && Vector2.Dot(delta.normalized,parryDirection)<parryArc) || !Visible(p)) return false;
            if(perks[Mirror]==0){
                s.life=0;
                s.body.enabled=false;
                s.body.transform.GetChild(0).gameObject.SetActive(false);
                Fx("Magic/spark",p,1.24f);
            }else{
                s.enemy=false;
                s.velocity=(s.velocity.sqrMagnitude>.0001f?-s.velocity.normalized:parryDirection)*13f;
                s.damage=5+level+perks[1]*2;s.life=1.6f;s.style=5;
                s.body.color=new Color(.04f,1,.82f);
                s.body.transform.localScale=Vector3.one*1.15f;
                Fx("Magic/spark",p,1.68f);
                Fx("Tiny/hit_spark_frost",p,1.4f,Angle(s.velocity));
            }
            return true;
        }
        void Storm()
        {
            skill=StormDelay; grace=Mathf.Max(.4f,grace);
            Fx("Pixogen/WaterWave",player,5.2f);
            Fx("Tiny/impact_ring_frost",player,8f);
            for(int i=mobs.Count-1;i>=0;i--)
            {
                var m=mobs[i];
                Vector2 p=m.body.transform.position;
                if((p-player).sqrMagnitude>49 || !Visible(p)) continue;
                Fx("Pixogen/ElectricLighting1",p+Vector2.up*1.08f,5.4f);
                Hurt(i,4+level,"Tiny/zap_frost",.75f);
            }
            foreach(var s in shots)
                if(s.enemy && Vector2.Distance(player,s.body.transform.position)<5) s.life=0;
        }
        void Hurt(int index,int damage,string effect,float push)
        {
            var m=mobs[index];
            Vector2 p=m.body.transform.position;
            m.hp-=damage; m.flash=.1f; shake=Mathf.Max(shake,push*.16f);
            Fx(effect,p,2.1f);
            if(m.hp<=0)
            {
                coins+=m.boss?30:3;
                Fx(m.boss?"Kitchen/arcane_burst":"Tiny/explosion_arcane",p,m.boss?6:2);
                Destroy(m.body.gameObject);mobs.RemoveAt(index);
                if(mobs.Count==0)
                {
                    foreach(var s in shots) if(s.enemy) s.life=0;
                    foreach(var g in gates) Destroy(g.gameObject);
                    gates.Clear();
                    if(health>0) ClearRoom();
                    Fx("Pixogen/Explosion_03",p,2.4f);
                }
            }
            else if(!m.boss) m.body.transform.position=Move(p,(p-player).normalized*push,.36f,true);
        }
        void DamagePlayer()
        {
            if(grace>0||health<=0||complete) return;
            if(shields>0) shields--;else health--;
            grace=1;shake=.17f;
            Fx("Pixogen/VoidShield",player,2.6f);
        }
        void TickShots(float dt)
        {
            for(int i=shots.Count-1;i>=0;i--)
            {
                var s=shots[i]; s.life-=dt;
                Vector2 p=s.body.transform.position;
                int count=1+(int)(s.velocity.magnitude*dt/.2f);
                for(int j=0;j<count && s.life>0;j++)
                {
                    p+=s.velocity*(dt/count);
                    if(!Clear(p,.08f,mobs.Count>0))
                    {s.life=0;Fx("Tiny/hit_spark_mono",p,.85f);break;}
                    if(s.enemy)
                    {
                        if(TryParry(s,p))break;
                        if(Vector2.Distance(player,p)<.51f) {DamagePlayer();s.life=0;}
                    }
                    else for(int k=mobs.Count-1;k>=0;k--)
                    {
                        var m=mobs[k];
                        if(m==s.pierced || Vector2.Distance(p,m.body.transform.position)>(m.boss?1.9f:.61f)) continue;
                        if(s.style==3){
                            Fx("Magic/Lightning",p,4.2f);
                            for(int z=mobs.Count-1;z>=0;z--){
                                var near=mobs[z];
                                if(near==m || ((Vector2)near.body.transform.position-p).sqrMagnitude<4.84f)
                                    Hurt(z,near==m?s.damage:2+level,"Magic/spark",.12f);
                            }
                        }else{
                            if(s.style==4)Fx("Magic/Dark-Bolt",p,2.75f);
                            if(s.style==5)Fx("Manu/6",p+Vector2.down*.68f,3.5f);
                            if(s.style==1)Fx("Magic/Fire-bomb",p+Vector2.up*.55f,1.85f);
                            Hurt(k,s.damage,s.style==5?"Magic/spark":"Kitchen/electric_impact",.12f);
                            if(s.style==4 && s.pierced==null){s.pierced=m;break;}
                        }
                        s.life=0;break;
                    }
                }
                if(s.life<=0){Destroy(s.body.gameObject);shots.RemoveAt(i);}
                else s.body.transform.position=p;
            }
            parryTime=Mathf.Max(0,parryTime-dt);
        }
        void BossPattern(Mob m,Vector2 p,Vector2 direction)
        {
            m.phase++;
            bool angry=m.hp<=m.max/2;
            if(Act==0)
            {
                int count=angry?4:3;
                for(int i=-count;i<=count;i++) Fire(p,Turn(direction,i*17),true);
            }
            else if(Act==1)
            {
                int n=angry?16:12;
                for(int i=0;i<n;i++) Fire(p,Turn(Vector2.right,i*360f/n+m.phase*13),true);
            }
            else
            {
                float turn=m.phase*23;
                int n=angry?6:4;
                for(int i=0;i<n;i++)
                {
                    var d=Turn(Vector2.up,turn+360f*i/n);
                    Fire(p,d,true);Fire(p,Turn(d,11),true);
                }
                if(m.phase%2==0) for(int i=-1;i<=1;i++) Fire(p,Turn(direction,i*19),true);
            }
        }
        void TickEnemies(float dt)
        {
            foreach(var m in mobs)
            {
                Vector2 p=m.body.transform.position,delta=player-p;
                bool line=Visible(p), casting=m.ranged && line && delta.magnitude<11;
                if(casting)
                {
                    float before=m.cast;
                    m.cast-=dt;
                    if(before>.34f && m.cast<=.34f) Fx("Pixogen/FireFlamme",p+Vector2.up*(m.boss?1.9f:.72f),m.boss?4:2.3f);
                    if(m.cast<=0)
                    {
                        if(m.boss) BossPattern(m,p,delta.normalized);
                        else for(int i=-1;i<=1;i++) Fire(p,Turn(delta.normalized,i*13),true);
                        Fx("Tiny/sparkle_ember",p,2);
                        m.cast=m.boss?(m.hp<m.max*.5f?1.04f:1.5f):2.25f;
                    }
                }
                bool stop=(casting && delta.magnitude<(m.boss?5.4f:6f))||delta.magnitude<.94f;
                Vector2 dir=Seek(p);
                if(line && Clear(p+delta.normalized*.46f,.36f,true)) dir=delta.normalized;
                if(m.boss && !Inside(p+dir*.3f,2.2f)) dir=(Center(here)-p).normalized;
                if(!stop)
                {
                    foreach(var other in mobs)
                    {
                        if(other==m)continue;
                        Vector2 away=p-(Vector2)other.body.transform.position;
                        if(away.sqrMagnitude<2.05f) dir+=away.normalized*(1.5f-away.magnitude)*1.6f;
                    }
                    m.body.transform.position=Move(p,Vector2.ClampMagnitude(dir,1)*m.speed*dt,m.boss?2.1f:.36f,true);
                }
                if(delta.sqrMagnitude<.8f && delta.sqrMagnitude>.0001f)
                    m.body.transform.position=Move(p,-delta.normalized*dt*2f,.36f,true);
                m.flash-=dt;
                m.body.color=m.flash>0?new Color(1,.45f,.46f):casting&&m.cast<.35f?new Color(1,.55f,.22f):Color.white;
                m.body.flipX=delta.x<0;
                m.body.sprite=m.frames[(int)(clock*(stop?5:9))%4];
                if(delta.magnitude<(m.boss?1.95f:1f)&&line) DamagePlayer();
            }
        }
    }
}
