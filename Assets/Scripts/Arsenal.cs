using UnityEngine;
using System.Collections.Generic;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        enum Kind { Melee, Beam, Volley, Familiar, Support }
        enum Item { None, Sword, Axe, Moon, Ray, Prism, Spark, Wand, Imp, Angel, Fury, Ward, Frost, Reaper, StormRod, Dusk }
        sealed class Weapon
        {
            public readonly string name,description;
            public readonly Kind kind;
            public readonly Sprite icon;
            public readonly float delay,angle;
            public Weapon(string title,Kind type,Sprite sprite,float seconds,float rotation,string text)
            { name=title;kind=type;icon=sprite;delay=seconds;angle=rotation;description=text; }
        }
        static readonly string[] classNames={"近战","激光","弹幕","召唤","增益"};
        readonly Dictionary<Item,Weapon> book=new Dictionary<Item,Weapon>();
        readonly Item[] inventory=new Item[3];
        Item Equipped=>inventory[slot];
        Weapon Hand=>book[Equipped];
        void InitArsenal()
        {
            book[Item.Sword]=new Weapon("矿工短剑",Kind.Melee,art.Item("Dante",16,0,10),.31f,-45,"快速扇形斩击，可斩落敌弹");
            book[Item.Axe]=new Weapon("陨铁战斧",Kind.Melee,art.Item("Echo",16,96,9),.58f,-135,"大范围重击，击退身前敌人");
            book[Item.Moon]=new Weapon("月弧刃",Kind.Melee,art.Item("Dante",64,32,10),.4f,-45,"近身斩击同时射出一道剑气");
            book[Item.Ray]=new Weapon("极光线圈",Kind.Beam,art.Item("steel-weapons",64,256,10),.13f,-135,"按住左键，持续穿透直线上的敌人");
            book[Item.Prism]=new Weapon("双生棱镜",Kind.Beam,art.Item("gold-weapons",80,176,10),.18f,-135,"持续释放两束交叉光线，适合近距离");
            book[Item.Spark]=new Weapon("流星连发器",Kind.Volley,art.Item("Micro",38,56,11),.15f,0,"快速连射青色光弹");
            book[Item.Wand]=new Weapon("赤羽法杖",Kind.Volley,art.Icon("weapon_red_magic_staff"),.48f,-90,"每次发射五枚扇形火羽");
            book[Item.Imp]=new Weapon("夜巡魔印",Kind.Familiar,art.Icon("imp_idle_anim_f0"),.5f,0,"召唤小恶魔自动追击，换武器后保留");
            book[Item.Angel]=new Weapon("星灵契约",Kind.Familiar,art.Icon("angel_idle_anim_f0"),.5f,0,"召唤星灵自动齐射，换武器后保留");
            book[Item.Fury]=new Weapon("赤焰战歌",Kind.Support,art.Item("potions",32,160,13),.35f,0,"左键激活，6 秒内攻速提升 60%，切换武器有效");
            book[Item.Ward]=new Weapon("翠玉守护",Kind.Support,art.Item("armours",112,288,13),.35f,0,"左键激活，恢复 1 点生命并抵挡两次伤害");
            book[Item.Frost]=new Weapon("霜针",Kind.Melee,art.Item("steel-weapons",0,128,9),.21f,-135,"快速向前突刺，可连续截断正面弹幕");
            book[Item.Reaper]=new Weapon("烬轮战镰",Kind.Melee,art.Item("bronze-weapons",208,224,8),.76f,-135,"环身横扫，能斩落四周的弹幕");
            book[Item.StormRod]=new Weapon("鸣雷权杖",Kind.Volley,art.Item("gold-weapons",64,272,9),.54f,-135,"命中召来落雷，波及附近的敌人");
            book[Item.Dusk]=new Weapon("暮影魔典",Kind.Volley,art.Item("books",192,128,13),.42f,0,"连射暗影弹，可穿透一个敌人");
            InitMapIcons();
            beamPixel=art.BeamPixel();
        }

        Sprite beamPixel;
        readonly SpriteRenderer[,] beamLines=new SpriteRenderer[2,2];
        SpriteRenderer familiar;
        Sprite[] familiarFrames;
        Item pet;
        float petTime,petShot,fury,supportDelay,beamTick;
        int shields;
        float SpeedFactor=>(1+.16f*perks[0])*(fury>0?1.6f:1);
        void StartWeapons()
        {
            fury=supportDelay=petTime=beamTick=parryTime=0; pet=Item.None;shields=0;
            familiar=null;
            for(int i=0;i<2;i++) for(int j=0;j<2;j++)
            {
                var r=Draw("Beam",beamPixel,player,8+j);
                r.enabled=false;beamLines[i,j]=r;
            }
            blade=Draw("Equipped",Hand.icon,player,7);
        }
        void HideBeams()
        {
            for(int i=0;i<2;i++) for(int j=0;j<2;j++)
                if(beamLines[i,j]) beamLines[i,j].enabled=false;
        }
        void Equip(int index)
        {
            if(index<0 || index>=3 || inventory[index]==Item.None) return;
            HideBeams();parryTime=0;slot=index;blade.sprite=Hand.icon;elapsed=100;
            blade.flipX=blade.flipY=false;
        }
        void UseWeapon(bool held,bool pressed,float dt)
        {
            fury-=dt; supportDelay-=dt; beamTick-=dt;
            TickPet(dt);
            if(Hand.kind==Kind.Beam && held && swing<=0)
            {
                int rays=Equipped==Item.Prism?2:1;
                for(int i=0;i<rays;i++)
                {
                    Vector2 side=new Vector2(-aim.y,aim.x)*(i==0?-1:1);
                    Beam(i,rays==1?player:player+side*.23f,rays==1?aim:(aim-side*.07f).normalized,beamTick<=0);
                }
                if(beamTick<=0) beamTick=Hand.delay/SpeedFactor;
            }
            else
            {
                HideBeams();
                if(Hand.kind!=Kind.Beam && swing<=0 && (Hand.kind==Kind.Support||Hand.kind==Kind.Familiar?pressed:held))
                    Attack();
            }
            float t=elapsed/(Hand.delay*.65f/SpeedFactor);
            float rotation=Hand.kind!=Kind.Melee||t>=1?Angle(aim):Angle(attackDir)+Mathf.Lerp(66,-65,t);
            if(Equipped==Item.Frost && t<1) rotation=Angle(attackDir);
            if(Equipped==Item.Reaper && t<1) rotation=Angle(attackDir)+90-360*t;
            if(Hand.kind==Kind.Support || Hand.kind==Kind.Familiar || Equipped==Item.Dusk) rotation=0;
            blade.transform.rotation=Quaternion.Euler(0,0,rotation+Hand.angle);
            blade.flipY=Equipped==Item.Spark && aim.x<0;
            blade.sortingOrder=aim.y>.45f && elapsed>.23f?5:7;
            Vector2 facing=Hand.kind==Kind.Melee?Turn(Vector2.right,rotation):aim;
            blade.transform.position=player+facing*(Equipped==Item.Frost && t<1?.88f+.72f*Mathf.Sin(t*Mathf.PI):.88f);
        }
        void Attack()
        {
            if(Hand.kind==Kind.Support && supportDelay>0) return;
            elapsed=0; attackDir=aim; swing=Hand.delay/SpeedFactor;
            if(Hand.kind==Kind.Support)
            {
                supportDelay=Equipped==Item.Fury?13:19;
                if(Equipped==Item.Fury) {fury=6;Fx("Tiny/fire_burst_ember",player,3.4f);}
                else {health=Mathf.Min(6,health+1);shields=2;Fx("Pixogen/VoidShield",player,4);}
                return;
            }
            if(Hand.kind==Kind.Familiar)
            {
                if(familiar) Destroy(familiar.gameObject);
                pet=Equipped; petTime=14;petShot=0;
                familiarFrames=Cycle(pet==Item.Imp?"imp_idle":"angel_idle");
                familiar=Draw("Familiar",familiarFrames[0],player,5,.94f);
                Fx("Kitchen/arcane_burst",player,3);return;
            }
            if(Hand.kind==Kind.Volley)
            {
                if(Equipped==Item.StormRod || Equipped==Item.Dusk){
                    bool lightning=Equipped==Item.StormRod;
                    for(int i=-perks[4];i<=perks[4];i++)
                        Fire(player,Turn(aim,i*12),false,lightning?5:4,lightning?3:4);
                    return;
                }
                bool fire=Equipped==Item.Wand;
                Fx(fire?"Tiny/fire_burst_ember":"Tiny/fire_burst_frost",player+aim*1.12f,1.25f);
                int count=(fire?2:0)+perks[4];
                for(int i=-count;i<=count;i++) Fire(player,Turn(aim,i*(fire?10:12)),false,2,fire?1:0);
                return;
            }
            bool heavy=Equipped==Item.Axe, moon=Equipped==Item.Moon;
            bool frost=Equipped==Item.Frost, reaper=Equipped==Item.Reaper;
            float reach=reaper?3.12f:frost?3.35f:heavy?2.9f:2.68f;
            float arc=reaper?-1f:frost?.72f:heavy?-.14f:.2f;
            BeginParry(reach,arc);
            if(heavy) Fx("Pixogen/WindGround",player+aim*1.1f+Vector2.down*.3f,3.2f,Angle(aim));
            if(moon) for(int i=-perks[4];i<=perks[4];i++) Fire(player,Turn(aim,i*12),false,3,2);
            if(reaper) Fx("Cethiel/Fire",player,8.2f*slashScale,Angle(aim));
            else if(frost) Fx("Cethiel/Ice",player+aim*1.75f,4.3f*slashScale,Angle(aim)-45);
            else Fx(heavy?"Kitchen/cross_slash":"Kitchen/crescent_slash",
                player+aim*(heavy?1.25f:.3f),(heavy?5.55f:5.9f)*slashScale,Angle(aim));
            for(int i=mobs.Count-1;i>=0;i--)
            {
                var m=mobs[i]; Vector2 p=m.body.transform.position,delta=p-player;
                if(delta.magnitude>(reach+(m.boss?1.45f:0)) ||
                    (delta.magnitude>.7f && Vector2.Dot(delta.normalized,aim)<arc) || !Visible(p)) continue;
                Hurt(i,(reaper?9:frost?2:heavy?8:moon?4:3)+level+perks[1]*2,heavy?"Kitchen/fire_impact":"Kitchen/hit_spark",heavy?.82f:.36f);
            }
        }
        void Beam(int index,Vector2 from,Vector2 dir,bool pulse)
        {
            float length=0;
            for(float d=0;d<=19;d+=.08f)
            {
                if(!Clear(from+dir*d,.04f,mobs.Count>0)) break;
                length=d;
            }
            var c=Equipped==Item.Prism?new Color(1,.24f,.57f,.6f):new Color(.01f,.86f,1,.6f);
            for(int j=0;j<2;j++)
            {
                var r=beamLines[index,j];r.enabled=true;
                r.color=j==0?c:Color.white;
                r.transform.position=from+dir*(length*.5f);
                r.transform.rotation=Quaternion.Euler(0,0,Angle(dir));
                r.transform.localScale=new Vector3(length,j==0?.32f+.05f*Mathf.Sin(clock*65):.085f,1);
            }
            if(!pulse) return;
            for(int i=mobs.Count-1;i>=0;i--)
            {
                Vector2 p=mobs[i].body.transform.position,v=p-from;
                float d=Vector2.Dot(dir,v);
                if(d>=0 && d<=length && (v-dir*d).magnitude<(mobs[i].boss?1.8f:.65f))
                    Hurt(i,2+level,"Tiny/hit_spark_frost",0);
            }
        }
        void TickPet(float dt)
        {
            if(!familiar) return;
            petTime-=dt;petShot-=dt;
            if(petTime<=0) {Destroy(familiar.gameObject);familiar=null;pet=Item.None;return;}
            Vector2 p=player+new Vector2(Mathf.Cos(clock*2)*1.15f,.95f+Mathf.Sin(clock*2)*.42f);
            if(!Clear(p,.15f,mobs.Count>0)) p=player;
            familiar.transform.position=p;familiar.sprite=familiarFrames[(int)(clock*9)%4];
            if(petShot>0 || mobs.Count==0) return;
            float nearest=14; Vector2 best=Vector2.zero;
            foreach(var m in mobs)
            {
                Vector2 q=m.body.transform.position;
                if((q-p).magnitude>=nearest||!Visible(q)) continue;
                best=q-p;nearest=best.magnitude;
            }
            if(nearest>=14) return;
            familiar.flipX=best.x<0;
            petShot=(pet==Item.Imp?.32f:.67f)/SpeedFactor;
            int side=pet==Item.Imp?0:1;
            for(int j=-side;j<=side;j++) Fire(p,Turn(best.normalized,j*10),false,pet==Item.Imp?3:2,pet==Item.Imp?1:0);
        }
    }
}
