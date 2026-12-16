using System.Collections.Generic;
using UnityEngine;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        // A second runner owns the practice world. The paused run stays intact in memory.
        MineRun trainer,owner;
        bool Training=>owner!=null;
        Item practiceItem;
        int formation;
        float volleyIn;
        Vector3 savedCamera;
        float savedZoom;
        readonly Queue<(float time,int damage)> impacts=new Queue<(float,int)>();
        int recentDamage,practiceDamage,practiceCount,bestHit,deflections;
        static readonly string[] drills={"单体木桩","穿透阵列","移动靶","镜返练习"};

        void Train(Item w){
            if(trainer||Training||w==Item.None)return;
            savedCamera=cam.transform.position;savedZoom=cam.orthographicSize;
            content.gameObject.SetActive(false);
            trainer=new GameObject("Practice").AddComponent<MineRun>();
            trainer.owner=this;trainer.practiceItem=w;
            trainer.slashScale=slashScale;
        }
        void LeaveTraining(){
            owner.content.gameObject.SetActive(true);
            cam.transform.position=owner.savedCamera;cam.orthographicSize=owner.savedZoom;
            owner.trainer=null;owner.waitingClick=true;
            owner.ignoreHallFrame=Time.frameCount;
            gameObject.SetActive(false);Destroy(gameObject);
        }
        void InitTraining(){
            NewRun(1998);
            foreach(var prop in nearby)prop.sprite.gameObject.SetActive(false);
            nearby.Clear();
            foreach(var r in here.Links)Seal(r);
            InitTargets();
        }
        void ResetMeter(){
            impacts.Clear();numbers.Clear();
            recentDamage=practiceDamage=practiceCount=bestHit=deflections=0;
        }
        void ClearProjectiles(){
            foreach(var projectile in shots)Destroy(projectile.body.gameObject);
            shots.Clear();parryTime=0;HideBeams();
        }
        void InitTargets(){
            ClearProjectiles();ResetMeter();ResetExpansion();
            foreach(var e in effects)Destroy(e.body.gameObject);
            effects.Clear();
            foreach(var m in mobs)Destroy(m.body.gameObject);
            mobs.Clear();
            if(familiar)Destroy(familiar.gameObject);
            if(secondPet)Destroy(secondPet.gameObject);
            familiar=secondPet=null;pet=Item.None;
            petTime=petShot=beamTick=beamHeld=grace=ready=dash=shake=swing=lungeTime=fury=supportDelay=0;
            combo=shields=0;volleyIn=1.4f;
            health=MaxLife;armor=practiceItem==Item.Mender?1:MaxArmor;
            if(book[practiceItem].kind==Kind.Support){health=3;armor=1;}
            perks[Mirror]=formation==3?1:0;
            inventory[0]=practiceItem;
            inventory[1]=practiceItem==Item.Sword?Item.IceBow:Item.Sword;
            inventory[2]=practiceItem==Item.Ray?Item.Triple:Item.Ray;
            Equip(0);waitingClick=true;
            var center=Center(here);
            player=center+Vector2.left*3.6f;hero.transform.position=player;aim=Vector2.right;
            int count=formation==1?3:1;
            for(int i=0;i<count;i++){
                Vector2 pos=center+Vector2.right*(formation==1?i*2.45f:2);
                var cycle=Cycle(formation==3?"orc_shaman_idle":"masked_orc_idle");
                var target=Draw("Training target",cycle[0],pos,4,1.25f);
                target.flipX=true;
                Child(target,shadow,Vector2.down*.51f,1.3f,Color.white,2);
                Child(target,glow,Vector2.zero,2.7f,new Color(1,.49f,.1f,.34f),3);
                mobs.Add(new Mob{body=target,frames=cycle,hp=10000,max=10000});
            }
            clock=0;Follow();UseWeapon(false,false,0);
        }
        void RecordHit(int damage){
            impacts.Enqueue((clock,damage));
            recentDamage+=damage;practiceDamage+=damage;practiceCount++;bestHit=Mathf.Max(damage,bestHit);
        }
        void PruneHits(){
            while(impacts.Count>0&&clock-impacts.Peek().time>=5)recentDamage-=impacts.Dequeue().damage;
        }
        void TickTargets(float dt){
            PruneHits();
            foreach(var m in mobs){
                m.flash-=dt;m.slow-=dt;
                m.body.color=m.flash>0?new Color(1,.42f,.36f):m.slow>0?aqua:Color.white;
                m.body.sprite=m.frames[(int)(clock*6)%4];
                if(formation==2){
                    m.phase+=Mathf.RoundToInt(dt*1000*(m.slow>0?.5f:1));
                    m.body.transform.position=Center(here)+new Vector2(2,Mathf.Sin(m.phase*.0016f)*2.7f);
                }
                if(formation==3&&(volleyIn-=dt)<=0){
                    Vector2 from=m.body.transform.position;
                    var dir=(player-from).normalized;
                    for(int j=-1;j<=1;j++)Fire(from,Turn(dir,j*13),true);
                    volleyIn=1.55f;
                }
            }
        }
        bool PracticeKeys(){
            if(Input.GetKeyDown(KeyCode.Escape)){LeaveTraining();return true;}
            int delta=Input.mouseScrollDelta.y<0?1:
                Input.mouseScrollDelta.y>0?-1:0;
            if(delta!=0){
                var choices=owner.catalogue;
                int index=(choices.IndexOf(practiceItem)+choices.Count+delta)%choices.Count;
                practiceItem=choices[index];owner.page=index/8;
                InitTargets();return true;
            }
            if(Input.GetKeyDown(KeyCode.E)){formation=(formation+1)%4;InitTargets();return true;}
            if(Input.GetKeyDown(KeyCode.R)){InitTargets();return true;}
            return false;
        }
        void DrawPractice(float width){
            DrawFloats(width);
            Frame(new Rect(16,14,262,104),edge,2);
            Label(28,20,190,24,"试 炼 场    /    "+drills[formation],gold,14,true);
            Label(28,46,100,34,(recentDamage/5f).ToString("0.0"),aqua,27,true);
            Label(136,51,112,24,"近 5 秒 DPS",muted,13,true);
            Label(28,82,242,24,"伤害 "+practiceDamage+"   命中 "+practiceCount+"   最高 "+bestHit,Color.white,12,true);
            Frame(new Rect(width-298,14,282,104),edge,2);
            SpriteIcon(Hand.icon,width-266,49,40);
            Label(width-236,21,208,26,SlotName(slot),Rarity[Hand.grade],16,true);
            Label(width-236,48,208,22,Rating(Hand),muted,11,true);
            Label(width-289,70,264,42,Hand.description,Color.white,12);
            foreach(var m in mobs){
                var at=cam.WorldToViewportPoint(m.body.transform.position);
                float x=at.x*width,y=540*(1-at.y);
                Box(new Rect(x-19,y+22,38,2),gold);
            }
            DrawCharge(width,-13);
            Frame(new Rect(width/2-201,419,402,69),edge);
            for(int i=0;i<3;i++){
                float x=width/2-190+47*i;
                Frame(new Rect(x,430,42,44),slot==i?gold:edge,slot==i?2:1);
                SpriteIcon(book[inventory[i]].icon,x+22,454,30);
                Label(x,430,14,14,(i+1).ToString(),muted,11);
            }
            string status=formation==3?"已反弹 "+deflections+" 枚   ·   切近战迎击":
                Hand.kind==Kind.Support||pet==Item.Mender?"生命 "+health+"   护甲 "+armor+"   护盾 "+shields:
                "左键攻击    1–3 切换";
            Label(width/2-35,429,225,22,status,aqua,13);
            Label(width/2-35,453,225,22,Equipped==Item.Focus?"热度  "+Heat+" / 3":ActiveCharm!=""?ActiveCharm:fury>0?"战歌生效中":supportDelay>0?"增益冷却  "+supportDelay.ToString("0.0")+" 秒":"练习不改变冒险进度",muted,12);
            Box(new Rect(0,502,width,38),ink);
            Label(0,502,width,38,"WASD 移动     滚轮 换武器（"+filters[owner.filter]+"）    E 换阵型     R 重置     Esc 返回图鉴",Color.white,13);
        }
    }
}
