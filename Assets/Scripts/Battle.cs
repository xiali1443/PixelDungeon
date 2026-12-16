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
            if(clip.StartsWith("Mira/") && (clip.Contains("spawn")||clip.Contains("wheel")||clip.Contains("aegis")||clip.Contains("glyph")||clip.Contains("keystone")||clip.Contains("circle")||clip.Contains("eye")))body.sortingOrder=3;
            effects.Add(new Effect {body=body,frames=frames,fps=clip=="Mira/danger_spawn_warning"?frames.Length/1.15f:clip.StartsWith("Mira/")?20:clip.StartsWith("Tiny/")?18:clip.StartsWith("Manu/")?50:clip=="Cethiel/Fire"?15:clip=="Cethiel/Ice"?34:24});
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
        static readonly string[] BoltArt={"plasma_projectile","fireball","","spark_orb","void_projectile","arcane_projectile","ice_shard","fireball","arcane_missile"};
        void Fire(Vector2 origin,Vector2 dir,bool enemy,int power=1,int style=0,bool ally=false)
        {
            var body=Draw(enemy?"Ember":"Spark",glow,origin,8,enemy?.95f:.7f);
            body.color=enemy?new Color(1,.04f,.15f):new Color(.12f,.94f,1);
            if(enemy)Child(body,glow,Vector2.zero,.45f,Color.white,9);
            if(!enemy && style==2)
            {
                body.sprite=art.Strip("Kitchen/crescent_slash")[3];
                body.color=Color.white;
                body.transform.localScale=Vector3.one*2.4f;
                body.transform.rotation=Quaternion.Euler(0,0,Angle(dir));
            }
            Sprite[] frames=null;
            if(!enemy && style!=2){
                frames=art.Strip("Mira/"+BoltArt[style]);
                body.sprite=frames[0];body.color=Color.white;
                body.transform.rotation=Quaternion.Euler(0,0,Angle(dir));
                body.transform.localScale=Vector3.one*(style==7?1.9f:1.4f);
            }
            shots.Add(new Shot{body=body,anim=frames,passes=enemy?0:perks[11]+(style==4?1:0),
                bounce=!enemy&&Has(10),seeking=!enemy&&(Has(9)||(ally?pet==Item.Covenant:Equipped==Item.Scatter||Equipped==Item.Comet)),
                velocity=dir*(!enemy&&Has(37)?1.4f:1)*(enemy?5.6f+.46f*Act:style==2?12:17),
                style=style,enemy=enemy,damage=power,life=enemy?4:1.45f});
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
                if(Training)deflections++;
                s.enemy=false;
                s.velocity=(s.velocity.sqrMagnitude>.0001f?-s.velocity.normalized:parryDirection)*13f;
                s.damage=(5+level+perks[1]*2)*(Has(14)?2:1);s.seeking=Has(9);s.bounce=Has(10);s.passes=perks[11];Sound(3,.35f);s.life=1.6f;s.style=5;
                s.anim=art.Strip("Mira/arcane_projectile");
                s.body.transform.rotation=Quaternion.Euler(0,0,Angle(s.velocity));
                s.body.color=new Color(.15f,1,.92f);
                s.body.transform.localScale=Vector3.one*1.15f;
                Fx("Magic/spark",p,1.68f);
                Fx("Tiny/hit_spark_frost",p,1.4f,Angle(s.velocity));
            }
            return true;
        }
        void Storm()
        {
            skill=StormDelay; grace=Mathf.Max(.4f,grace);
            int power=(6+level)*(Has(26)?2:1);
            Sound(4); BlastProps(player,Has(26)?8:5,power);
            Fx("Mira/arcane_keystone",player,6.3f);
            Fx("Tiny/impact_ring_frost",player,8f);
            for(int i=mobs.Count-1;i>=0;i--)
            {
                var m=mobs[i];
                Vector2 p=m.body.transform.position;
                if((p-player).sqrMagnitude>(Has(26)?100:49) || !Visible(p)) continue;
                Fx("Pixogen/ElectricLighting1",p+Vector2.up*1.08f,5.4f);
                Hurt(i,power,"Tiny/zap_frost",.75f);
            }
            foreach(var s in shots)
                if(s.enemy && Vector2.Distance(player,s.body.transform.position)<(Has(26)?8:5)) s.life=0;
        }
        void Hurt(int index,int damage,string effect,float push,bool selfDestruct=false)
        {
            var m=mobs[index];
            Vector2 p=m.body.transform.position;
            bool crit=Has(7)&&Random.value<.2f;
            damage+=Has(35)&&armor==MaxArmor?1:0;
            if(Has(29)&&health*2<=MaxLife)damage=Mathf.CeilToInt(1.4f*damage);
            if(Has(34)&&m.boss)damage=Mathf.CeilToInt(1.3f*damage);
            if(Has(39)&&m.hp*10<m.max*3)damage=Mathf.CeilToInt(1.5f*damage);
            if(crit)damage*=2;
            if(m.type==1&&Vector2.Dot((player-p).normalized,m.facing)>.4f)damage=Mathf.Max(1,damage/3);
            if(Training){
                RecordHit(damage);FloatText(p,damage,crit);m.flash=.09f;Fx(effect,p,2.1f);return;
            }
            if(!selfDestruct&&health>0&&!complete)runDamage+=Mathf.Min(damage,m.hp);
            FloatText(p,selfDestruct?m.hp:damage,crit);
            m.hp-=damage; m.flash=.1f; shake=Mathf.Max(shake,push*.16f);
            Fx(effect,p,2.1f);
            if(m.hp<=0)
            {
                kills++;freeze=m.boss?.09f:.027f;
                Sound(2,.44f);
                if(Has(8)&&kills%12==0)health=Mathf.Min(MaxLife,health+1);
                if(Has(20))ready=0;
                if(Has(13)&&kills%5==0){
                    if(!ghost)ghost=Draw("Echo",art.Icon("angel_idle_anim_f0"),player,6,.8f);
                    ghost.color=new Color(.5f,.9f,1,.78f);ghostTime=8;ghostTick=0;
                }
                coins+=m.boss?24:1;
                Fx(m.boss?"Kitchen/arcane_burst":"Tiny/explosion_arcane",p,m.boss?6:2);
                Destroy(m.body.gameObject);mobs.RemoveAt(index);
                if(mobs.Count==0)
                {
                    FinishWave();
                    Fx("Pixogen/Explosion_03",p,2.4f);
                }
            }
            else if(!m.boss) m.body.transform.position=Move(p,(p-player).normalized*push,.36f,true);
        }
        void DamagePlayer()
        {
            if(grace>0||health<=0||complete) return;
            if(Training){Fx("Pixogen/VoidShield",player,1.8f);grace=.28f;return;}
            if(shields==0)runHits++;
            if(shields>0)shields--;
            else{
                restoreIn=Has(22)?2.5f:4;
                if(armor>0){
                    armor--;
                    if(armor==0&&Has(30))foreach(var bolt in shots)if(bolt.enemy&&Vector2.Distance(player,bolt.body.transform.position)<6)bolt.life=0;
                    if(armor==0)Fx("Mira/shock_impact_ring",player,2.7f);
                }else health--;
            }
            Sound(4,.6f);
            if(health<=0){FinishLog();EndEntry();}
            grace=.8f;shake=.17f;
            Fx("Pixogen/VoidShield",player,2.6f);
        }
        void TickShots(float dt)
        {
            for(int i=shots.Count-1;i>=0;i--)
            {
                var s=shots[i];
                float step=s.enemy?dt*BulletTempo:dt;
                s.life-=step;
                Vector2 p=s.body.transform.position;
                if(s.life>0)PrepareTechnique(s,p,step);
                if(s.seeking){
                    Vector2 seek=Vector2.zero;float nearest=81;
                    foreach(var mob in mobs){
                        var delta=(Vector2)mob.body.transform.position-p;
                        if(s.hits!=null&&s.hits.Contains(mob)||delta.sqrMagnitude>=nearest)continue;
                        seek=delta;nearest=delta.sqrMagnitude;
                    }
                    if(seek.sqrMagnitude>.001f){
                        s.velocity=Turn(s.velocity,Mathf.Clamp(Vector2.SignedAngle(s.velocity,seek),-480*dt,480*dt));
                        s.body.transform.rotation=Quaternion.Euler(0,0,Angle(s.velocity));
                    }
                }
                if(s.anim!=null)s.body.sprite=s.anim[(int)(clock*14)%s.anim.Length];
                int count=1+(int)(s.velocity.magnitude*step/.2f);
                for(int j=0;j<count && s.life>0;j++)
                {
                    Vector2 delta=s.velocity*(step/count);
                    p+=delta;s.distance+=delta.magnitude;
                    if(TechniqueTravel(s,p))break;
                    bool prop=!s.enemy&&HitProp(p,s.damage);
                    if(prop||!Clear(p,.08f,Fighting))
                    {
                        if(TechniqueWall(s,p-delta)){p-=delta;break;}
                        if(prop){s.life=0;break;}
                        if(s.bounce){
                            s.bounce=false;p-=delta;
                            if(!Clear(p+Vector2.right*delta.x,.08f,Fighting))s.velocity.x*=-1;else s.velocity.y*=-1;
                            s.body.transform.rotation=Quaternion.Euler(0,0,Angle(s.velocity));continue;
                        }
                        s.life=0;Fx("Tiny/hit_spark_mono",p,.85f);break;}
                    if(s.enemy)
                    {
                        if(TryParry(s,p)||Intercept(s,p))break;
                        if(Vector2.Distance(player,p)<.51f) {DamagePlayer();s.life=0;}
                    }
                    else for(int k=mobs.Count-1;k>=0;k--)
                    {
                        var m=mobs[k];
                        if((s.hits!=null&&s.hits.Contains(m)) || Vector2.Distance(p,m.body.transform.position)>(m.boss?1.9f:.61f)) continue;
                        if(TechniqueImpact(s,m,p,k))break;
                        if(s.style==3||s.style==7){
                            bool flame=s.style==7;
                            if(flame){Fx("Mira/fire_burst",p,4.8f);BlastProps(p,2.7f,s.damage);}
                            else Fx("Mira/lightning_strike",p+Vector2.up*1.2f,4.1f);
                            for(int z=mobs.Count-1;z>=0;z--){
                                var near=mobs[z];
                                if(near==m || ((Vector2)near.body.transform.position-p).sqrMagnitude<(flame?7.29f:4.84f))
                                    Hurt(z,near==m?s.damage:flame?5+level:3+level,"Magic/spark",.12f);
                            }
                        }else{
                            if(s.style==6){m.slow=1.5f;Fx(s.hits==null?"Mira/ice_shatter":"Mira/frost_nova",p,2.1f);}
                            if(s.style==8)Fx("Mira/void_collapse",p,2.2f);
                            if(s.style==4)Fx("Magic/Dark-Bolt",p,2.75f);
                            if(s.style==5)Fx("Manu/6",p+Vector2.down*.68f,3.5f);
                            if(s.style==1)Fx("Magic/Fire-bomb",p+Vector2.up*.55f,1.85f);
                            Hurt(k,s.damage,s.style==5?"Magic/spark":"Kitchen/electric_impact",.12f);
                            if(s.technique==Item.StormBow)Burst(p,2.35f,s.damage/2,"Mira/shock_impact_ring",m);
                            
                        }
                        if(Has(12))for(int z=mobs.Count-1;z>=0;z--)
                            if(mobs[z]!=m&&((Vector2)mobs[z].body.transform.position-p).sqrMagnitude<4)Hurt(z,2,"Magic/spark",0);
                        if(s.passes-->0){
                            if(s.hits==null)s.hits=new System.Collections.Generic.HashSet<Mob>();
                            s.hits.Add(m);break;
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
            TickThreats(dt);
            for(int k=mobs.Count-1;k>=0;k--)
            {
                var m=mobs[k];
                if(ActionFor(m,k,dt))continue;
                Vector2 p=m.body.transform.position,delta=player-p;
                m.slow-=dt;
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
                        m.cast=m.boss?(m.hp<m.max*.5f?1.00f:1.43f):2.2f-Act*.1f;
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
                    m.body.transform.position=Move(p,Vector2.ClampMagnitude(dir,1)*m.speed*(m.slow>0?(m.boss?.78f:.5f):1)*dt,m.boss?2.1f:.36f,true);
                }
                if(delta.sqrMagnitude<.8f && delta.sqrMagnitude>.0001f)
                    m.body.transform.position=Move(p,-delta.normalized*dt*2f,.36f,true);
                m.flash-=dt;
                m.body.color=m.flash>0?new Color(1,.45f,.46f):casting&&m.cast<.35f?new Color(1,.55f,.22f):m.slow>0?new Color(.36f,.83f,1):m.elite?new Color(1,.72f,.42f):Color.white;
                m.body.flipX=delta.x<0;
                m.body.sprite=m.frames[(int)(clock*(stop?5:9))%4];
                if(delta.magnitude<(m.boss?1.95f:1f)&&line) DamagePlayer();
            }
        }
    }
}
