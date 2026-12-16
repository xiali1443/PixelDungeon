using UnityEngine;
using System.Collections.Generic;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        enum Kind { Melee, Beam, Volley, Familiar, Support }
        enum Item { None, Sword, Axe, Moon, Ray, Prism, Spark, Wand, Imp, Angel, Fury, Ward, Frost, Reaper, StormRod, Dusk, Spear, Hammer, IceBow, Ember, Jade, Wisp, Bastion, Blade, Maul, Wheel, Sabre, Drill, Triple, Nova, Cannon, Needle, Scatter, Pulse, Sweep, Sentinel, Veil, Equinox, Comet, Aurora, Covenant,
            // IDs 42 and 51 are retired. Keep the remaining save IDs stable.
            Disc, Quake=43, Pike, Shard, Skip, Mine, StormBow, Echo, Focus, Axis=52, Turret, Orbit, Bomber, Mender, Sand, Boots, Halo, Tempest, Starfall, Conduit, Legion, Eclipse }
        sealed class Weapon
        {
            public readonly string name,description;
            public readonly Kind kind;
            public readonly Sprite icon;
            public readonly float delay,angle,draw;
            public readonly int damage,hits,extra,grade;
            public readonly float dps;
            // Grade uses unbuffed direct damage plus an allowance for control, area and utility.
            public Weapon(string title,Kind type,Sprite sprite,float seconds,float rotation,string text,
                          int power,int utility,int count=1,int additional=0,bool myth=false,float drawTime=0)
            {
                name=title;kind=type;icon=sprite;delay=seconds;angle=rotation;description=text;
                damage=power;hits=count;extra=additional;draw=drawTime;
                dps=(power*count+additional)/(seconds+drawTime);
                float score=dps+utility;
                grade=myth?5:score>=23?4:score>=20?3:score>=17?2:score>=14?1:0;
            }
        }
        static readonly string[] classNames={"近战","激光","弹幕","召唤","增益"};
        readonly Dictionary<Item,Weapon> book=new Dictionary<Item,Weapon>();
        List<Item> itemOrder;
        readonly Item[] inventory=new Item[3];
        Item Equipped=>inventory[slot];
        Weapon Hand=>book[Equipped];
        void InitArsenal()
        {
            book[Item.Sword]=new Weapon("矿工短剑",Kind.Melee,art.Item("Dante",16,0,10),0.32f,-45,"快速扇形斩击，可斩落敌弹",4,0);
            book[Item.Axe]=new Weapon("陨铁战斧",Kind.Melee,art.Item("Echo",16,96,9),0.56f,-135,"大范围重击，击退身前敌人",9,2);
            book[Item.Moon]=new Weapon("月弧刃",Kind.Melee,art.Item("Dante",64,32,10),0.41f,-45,"近身斩击同时射出一道剑气",5,3,1,3);
            book[Item.Ray]=new Weapon("极光线圈",Kind.Beam,art.Item("steel-weapons",64,256,10),0.2f,-135,"按住左键，持续穿透直线上的敌人",3,3);
            book[Item.Prism]=new Weapon("双生棱镜",Kind.Beam,art.Item("gold-weapons",80,176,10),0.21f,-135,"持续释放两束交叉光线，适合近距离",2,4,2);
            book[Item.Spark]=new Weapon("流星连发器",Kind.Volley,art.Item("Micro",38,56,11),0.19f,0,"快速连射青色光弹",3,0);
            book[Item.Wand]=new Weapon("赤羽法杖",Kind.Volley,art.Icon("weapon_red_magic_staff"),0.54f,-90,"每次发射五枚扇形火羽",2,1,5);
            book[Item.Imp]=new Weapon("夜巡魔印",Kind.Familiar,art.Icon("imp_idle_anim_f0"),0.34f,0,"召唤小恶魔自动追击，换武器后保留",3,7);
            book[Item.Angel]=new Weapon("星灵契约",Kind.Familiar,art.Icon("angel_idle_anim_f0"),0.65f,0,"召唤星灵自动齐射，换武器后保留",2,9,3);
            book[Item.Fury]=new Weapon("赤焰战歌",Kind.Support,art.Item("potions",32,160,13),13f,0,"左键激活，6 秒内攻速提升 60%，切换武器有效",0,21);
            book[Item.Ward]=new Weapon("翠玉守护",Kind.Support,art.Item("armours",112,288,13),19f,0,"左键激活，恢复 1 点生命并抵挡两次伤害",0,19);
            book[Item.Frost]=new Weapon("霜针",Kind.Melee,art.Item("steel-weapons",0,128,9),0.27f,-135,"随刺击向前突进，可截断正面弹幕",4,3);
            book[Item.Reaper]=new Weapon("烬轮战镰",Kind.Melee,art.Item("bronze-weapons",208,224,8),0.68f,-135,"环身横扫，能斩落四周的弹幕",12,6);
            book[Item.StormRod]=new Weapon("鸣雷权杖",Kind.Volley,art.Item("gold-weapons",64,272,9),0.52f,-135,"命中召来落雷，波及附近的敌人",7,6);
            book[Item.Dusk]=new Weapon("暮影魔典",Kind.Volley,art.Item("books",192,128,13),0.4f,0,"连射暗影弹，可穿透一个敌人",6,3);
            book[Item.Spear]=new Weapon("焰驰长枪",Kind.Melee,art.Icon("weapon_spear"),0.48f,-90,"向前突进三格，贯穿沿途敌人",9,5);
            book[Item.Hammer]=new Weapon("碎星锤",Kind.Melee,art.Icon("weapon_big_hammer"),0.82f,-90,"震地重击，范围击退并砸碎裂墙",17,5);
            book[Item.IceBow]=new Weapon("霜枝弓",Kind.Volley,art.Icon("weapon_bow"),0.22f,0,"按住蓄力，松开射出穿透冰箭，减速 1.5 秒",15,5,drawTime:.72f);
            book[Item.Ember]=new Weapon("熔核魔杖",Kind.Volley,art.Icon("weapon_green_magic_staff"),0.61f,-90,"火球爆裂，波及周围敌人与木箱",11,7);
            book[Item.Jade]=new Weapon("翠晶共振器",Kind.Beam,art.Item("steel-weapons",80,224,10),0.25f,-135,"贯穿绿光，持续减速命中的敌人",4,6);
            book[Item.Wisp]=new Weapon("虚空契印",Kind.Familiar,art.Item("books",208,112,13),0.51f,0,"召唤虚灵，自动发射虚空飞弹",6,9);
            book[Item.Bastion]=new Weapon("辉光壁垒",Kind.Support,art.Item("armours",112,240,13),17f,0,"立刻补满护甲，震退附近敌人",0,24);
            book[Item.Blade]=new Weapon("迅影刀",Kind.Melee,art.Item("steel-weapons",96,64,9),0.22f,-135,"迅捷连斩，每第三击追加 3 点伤害",3,3,1,0);
            book[Item.Maul]=new Weapon("震山槌",Kind.Melee,art.Item("gold-weapons",16,256,9),0.72f,-135,"横扫敌人并大幅击退",13,4,1,0);
            book[Item.Wheel]=new Weapon("环刃",Kind.Melee,art.Item("bronze-weapons",224,288,9),0.42f,-135,"近身旋转攻击，环形挡弹",6,5,1,0);
            book[Item.Sabre]=new Weapon("逐月刀",Kind.Melee,art.Item("iron-weapons",176,112,9),0.56f,-135,"挥斩时放出两道剑气",6,4,1,6);
            book[Item.Drill]=new Weapon("钻星矛",Kind.Melee,art.Item("steel-weapons",112,208,9),0.39f,-135,"短距突刺，同时射出星弹",7,4,1,2);
            book[Item.Triple]=new Weapon("三弦弩",Kind.Volley,art.Item("Dante",64,368,10),0.28f,0,"按住蓄力，松开射出三支平行穿透箭",6,2,3,drawTime:.80f);
            book[Item.Nova]=new Weapon("星环法印",Kind.Volley,art.Item("books",144,96,13),0.94f,0,"环射八颗星弹",3,3,8,0);
            book[Item.Cannon]=new Weapon("轰鸣法典",Kind.Volley,art.Item("books",160,112,13),0.86f,0,"沉重的范围爆裂弹",14,5,1,0);
            book[Item.Needle]=new Weapon("穿云弓",Kind.Volley,art.Item("Dante",48,320,10),0.18f,0,"松开发射，满蓄力可连续命中 5 个敌人",13,3,drawTime:.56f);
            book[Item.Scatter]=new Weapon("鸦群魔杖",Kind.Volley,art.Item("gold-weapons",80,304,9),0.65f,-135,"三颗自动追踪的飞弹",4,4,3,0);
            book[Item.Pulse]=new Weapon("脉冲光轴",Kind.Beam,art.Item("bronze-weapons",64,192,9),0.38f,-135,"间歇脉冲，光束附带击退",7,3,1,0);
            book[Item.Sweep]=new Weapon("扇影双镜",Kind.Beam,art.Item("iron-weapons",80,256,9),0.25f,-135,"两束激光来回扫射",2,4,2,0);
            book[Item.Sentinel]=new Weapon("守望之眼",Kind.Familiar,art.Item("books",16,32,13),0.65f,0,"召来双发哨兵",4,9,2,0);
            book[Item.Veil]=new Weapon("夜幕斗篷",Kind.Support,art.Item("armours",80,176,13),16f,0,"两秒无敌，并重置冲刺",0,21,1,0);
            book[Item.Equinox]=new Weapon("日蚀轮刃",Kind.Melee,art.Item("bronze-weapons",208,224,9),0.5f,-135,"环斩同时发射三道剑气",10,10,1,9,true);
            book[Item.Comet]=new Weapon("群星坠落",Kind.Volley,art.Item("iron-weapons",80,256,9),0.65f,-135,"追踪爆裂弹三连发",6,9,3,0,true);
            book[Item.Aurora]=new Weapon("天幕棱镜",Kind.Beam,art.Item("steel-weapons",64,288,9),0.19f,-135,"双束激光，自带墙面折射",3,8,2,0,true);
            book[Item.Covenant]=new Weapon("长夜誓约",Kind.Familiar,art.Item("books",96,112,13),0.48f,0,"四发追踪魔灵，持续至换关",4,10,4,0,true);
            InitExpansion();
            itemOrder=new List<Item>(book.Keys);
            itemOrder.Sort();
            drawnBow=art.Icon("weapon_bow_2");
            restingBow=art.Icon("weapon_bow");
            InitMapIcons();

        }

        float beamHeld,bowCharge;int combo;
        bool drawing;
        Sprite drawnBow,restingBow;
        SpriteRenderer nockedArrow;
        void CancelBow(){
            bowCharge=0;drawing=false;
            if(nockedArrow){nockedArrow.enabled=false;nockedArrow.gameObject.SetActive(false);}
            if(blade&&Equipped!=Item.None&&Hand.draw>0)blade.sprite=restingBow;
        }
        void OnApplicationFocus(bool focused){if(!focused){CancelBow();waitingClick=true;}}
        void TickBow(bool held,bool pressed,float dt)
        {
            if(!drawing && swing<=0 && (held||pressed))drawing=true;
            if(!drawing)return;
            float prev=bowCharge;
            bowCharge=Mathf.Clamp01(bowCharge+dt*SpeedFactor/Hand.draw);
            if(prev<1 && bowCharge>=1){
                Sound(3,.36f);Fx("Magic/spark",player+aim*1.1f,1.3f);
            }
            if(held)return;
            float charge=bowCharge;
            CancelBow();Attack(charge);
        }
        void ShootArrow(Vector2 muzzle,Vector2 direction,int style,float charge){
            int power=Pow(Mathf.RoundToInt(Hand.damage*Mathf.Lerp(.16f,1,charge)));
            Fire(muzzle,direction,false,power,style);
            var arrow=shots[shots.Count-1];
            int full=Equipped==Item.Needle?4:Equipped==Item.IceBow?3:2;
            arrow.passes=perks[11]+1+Mathf.FloorToInt((full-1)*charge+.0001f);
            arrow.velocity*=Mathf.Lerp(.92f,1.85f,charge);
            arrow.body.transform.localScale=new Vector3(1.55f+1.15f*charge,.8f+.38f*charge,1);
        }
        bool Twin=>Equipped==Item.Axis||Equipped==Item.Prism||Equipped==Item.Sweep||Equipped==Item.Aurora;
        bool Spin=>Equipped==Item.Wheel||Equipped==Item.Reaper||Equipped==Item.Equinox;
        int Pow(int damage,int index=-1)=>Mathf.CeilToInt(damage*(1+.20f*upgrade[index<0?slot:index]));
        const int BeamParts=16;
        readonly SpriteRenderer[,] beamLines=new SpriteRenderer[4,BeamParts];
        SpriteRenderer familiar;
        Sprite[] familiarFrames;
        Item pet;
        float petTime,petShot,fury,supportDelay,beamTick;
        int shields;
        float SpeedFactor=>(1+.16f*perks[0])*(fury>0?1.6f:1);
        void StartWeapons()
        {
            ResetExpansion();CancelBow();fury=supportDelay=petTime=beamTick=parryTime=0; pet=Item.None;shields=0;
            familiar=secondPet=ghost=null;beamHeld=0;combo=0;
            for(int i=0;i<4;i++) for(int j=0;j<BeamParts;j++)
            {
                var r=Draw("Beam",art.Strip("Mira/ion_laser_mid")[0],player,8);
                r.enabled=false;beamLines[i,j]=r;
            }
            blade=Draw("Equipped",Hand.icon,player,7);
            nockedArrow=Draw("Nocked",art.Icon("weapon_arrow"),player,8);
            foreach(float offset in new[]{-.21f,.21f})
                Child(nockedArrow,nockedArrow.sprite,new Vector2(offset,-.13f),.87f,Color.white,8);
            nockedArrow.gameObject.SetActive(false);
            nockedArrow.enabled=false;
        }
        void HideBeams()
        {
            for(int i=0;i<4;i++) for(int j=0;j<BeamParts;j++)
                if(beamLines[i,j]) beamLines[i,j].enabled=false;
        }
        void Equip(int index)
        {
            if(index<0 || index>=3 || inventory[index]==Item.None) return;
            CancelBow();HideBeams();beamHeld=0;lungeTime=parryTime=0;slot=index;blade.sprite=Hand.icon;elapsed=100;
            blade.color=Color.white;blade.flipX=blade.flipY=false;
        }
        void UseWeapon(bool held,bool pressed,float dt)
        {
            fury-=dt; supportDelay-=dt; beamTick-=dt;
            TickExpansion(dt);TickPet(dt);TickGhost(dt);
            if(Hand.draw>0)TickBow(held,pressed,dt);
            else if(Hand.kind==Kind.Beam && held && swing<=0)
            {
                beamHeld+=dt;
                int rays=Twin?2:1;
                if(beamTick<=0)Sound(1,.32f);
                for(int i=0;i<rays;i++)
                {
                    Vector2 side=new Vector2(-aim.y,aim.x)*(i==0?-1:1);
                    Beam(i,rays==1||Equipped==Item.Axis?player:player+side*.23f,Equipped==Item.Axis?(i==0?aim:-aim):rays==1?aim:(aim-side*(Equipped==Item.Sweep?.38f*Mathf.Sin(beamHeld*4):.07f)).normalized,beamTick<=0);
                }
                if(beamTick<=0) beamTick=Hand.delay/SpeedFactor;
            }
            else
            {
                beamHeld=0;HideBeams();
                if(Hand.kind!=Kind.Beam && swing<=0 && (Hand.kind==Kind.Support||Hand.kind==Kind.Familiar?pressed:held))
                    Attack();
            }
            float t=elapsed/(Hand.delay*.65f/SpeedFactor);
            float rotation=Hand.kind!=Kind.Melee||t>=1?Angle(aim):Angle(attackDir)+Mathf.Lerp(66,-65,t);
            if((Thrust||Equipped==Item.Pike) && t<1) rotation=Angle(attackDir);
            if(Spin && t<1) rotation=Angle(attackDir)+90-360*t;
            if(Hand.kind==Kind.Support || Hand.kind==Kind.Familiar || Equipped==Item.Mine||Equipped==Item.Skip||Equipped==Item.Dusk||Equipped==Item.Cannon||Equipped==Item.Nova) rotation=0;
            blade.transform.rotation=Quaternion.Euler(0,0,rotation+Hand.angle);
            blade.flipY=(Equipped==Item.Spark||Equipped==Item.Shard) && aim.x<0;
            blade.sortingOrder=aim.y>.45f && elapsed>.23f?5:7;
            Vector2 facing=Hand.kind==Kind.Melee?Turn(Vector2.right,rotation):aim;
            // A drawn bow stays at arm's length, with the string pulled toward the hero.
            blade.transform.position=player+facing*(Hand.draw>0?1.08f:Thrust && t<1?.88f+.72f*Mathf.Sin(t*Mathf.PI):.88f);
            if(Hand.draw>0){
                // Inventory art can be diagonal. The in-world sprite is authored facing right.
                blade.sprite=drawing?drawnBow:restingBow;
                blade.color=Equipped==Item.Starfall?new Color(1.95f,1.1f,3.2f):Equipped==Item.StormBow?new Color(.9f,2.2f,2.6f):
                    Equipped==Item.IceBow?new Color(1.1f,1.5f,2.3f):Equipped==Item.Needle?new Color(1.6f,1.8f,1):new Color(2,1.35f,.75f);
                nockedArrow.enabled=drawing;
                if(nockedArrow.gameObject.activeSelf!=drawing)nockedArrow.gameObject.SetActive(drawing);
                if(nockedArrow.enabled){
                    nockedArrow.transform.position=blade.transform.position+(Vector3)aim*(.34f-.12f*bowCharge);
                    nockedArrow.transform.rotation=Quaternion.Euler(0,0,Angle(aim)-90);
                    nockedArrow.sortingOrder=blade.sortingOrder;
                    for(int j=0;j<2;j++){
                        var side=nockedArrow.transform.GetChild(j).gameObject;
                        if(side.activeSelf!=(Equipped==Item.Triple))side.SetActive(Equipped==Item.Triple);
                    }
                }
            }
        }
        void Attack(float charge=0)
        {
            if(Hand.kind==Kind.Support && supportDelay>0) return;
            Sound(Hand.kind==Kind.Melee?0:1);combo++;
            elapsed=0; attackDir=aim; swing=Hand.kind==Kind.Support||Hand.kind==Kind.Familiar?.3f:Hand.delay/SpeedFactor;
            if(Hand.kind==Kind.Support)
            {
                supportDelay=Hand.delay*(Has(33)?.7f:1)*(1-.15f*upgrade[slot]);
                if(ActivateCharm())return;
                if(Equipped==Item.Veil){grace=2;ready=0;Fx("Mira/void_eye",player,3);return;}
                if(Equipped==Item.Bastion){
                    armor=MaxArmor;Fx("Mira/radiant_aegis",player,5);
                    foreach(var m in mobs){
                        Vector2 at=m.body.transform.position,v=at-player;
                        if(!m.boss && v.magnitude<4 && Visible(at))m.body.transform.position=Move(at,v.normalized*2,.36f,true);
                    }
                    return;
                }
                if(Equipped==Item.Fury) {fury=6;Fx("Mira/ember_forge_wheel",player,3.4f);}
                else {health=Mathf.Min(MaxLife,health+1);shields=2;Fx("Mira/verdant_heal_circle",player,4);}
                return;
            }
            if(Hand.kind==Kind.Familiar)
            {
                RemoveSatellites();
                if(familiar) Destroy(familiar.gameObject);
                if(secondPet)Destroy(secondPet.gameObject);
                pet=Equipped;petPower=Pow(Hand.damage); petTime=Hand.grade==5?99999:14;petShot=0;
                if(DeployCompanion())return;
                familiarFrames=Cycle(pet==Item.Wisp?"goblin_idle":pet==Item.Imp?"imp_idle":"angel_idle");
                familiar=Draw("Familiar",familiarFrames[0],player,5,.94f);
                if(Has(17))secondPet=Draw("Twin",familiarFrames[0],player,5,.9f);
                if(pet==Item.Wisp||pet==Item.Covenant)familiar.color=new Color(.75f,.4f,1);
                Fx(pet==Item.Wisp?"Mira/void_eye":"Mira/arcane_keystone",player,3);return;
            }
            if(Hand.kind==Kind.Volley)
            {
                int style=Equipped==Item.Wand?1:Equipped==Item.StormRod?3:Equipped==Item.Dusk?4:
                    Equipped==Item.IceBow?6:Equipped==Item.Ember||Equipped==Item.Comet||Equipped==Item.Cannon?7:
                    Equipped==Item.Scatter||Equipped==Item.Nova?8:0;
                if(Hand.draw>0)Fx("Mira/steel_muzzle_flash",player+aim,1+charge,Angle(aim));
                else if(style==0)Fx("Mira/steel_muzzle_flash",player+aim*1.1f,1.4f,Angle(aim));
                int n=(Equipped==Item.Echo?1:Hand.hits)+perks[4]*2;
                for(int i=0;i<n;i++){
                    float offset=i-(n-1)*.5f;
                    Vector2 muzzle=player;
                    if(Equipped==Item.Triple){
                        var test=player+new Vector2(-aim.y,aim.x)*offset*.38f;
                        if(Clear(test,.08f,Fighting))muzzle=test;
                    }
                    var dir=Turn(aim,Equipped==Item.Nova?360f*i/n:Equipped==Item.Triple?0:offset*10);
                    if(Hand.draw>0){
                        ShootArrow(muzzle,dir,style,charge);
                        if(charge>=1)EmpowerArrow(muzzle,dir);
                    }else if(!FireSpecial(muzzle,dir))Fire(muzzle,dir,false,Pow(Hand.damage),style);
                }
                return;
            }
            if(SpecialMelee())return;
            bool heavy=Equipped==Item.Axe, moon=Equipped==Item.Moon||Equipped==Item.Sabre||Equipped==Item.Equinox;
            bool reaper=Spin, hammer=Equipped==Item.Hammer||Equipped==Item.Maul;
            float reach=reaper?3.12f:hammer?3.55f:Thrust?2.45f:heavy?2.9f:2.68f;
            float arc=reaper?-1f:Thrust?.72f:heavy||hammer?-.14f:.2f;
            BeginParry(reach*(Has(31)?1.25f:1),arc);
            if(Thrust){StartLunge();return;}
            if(heavy) Fx("Mira/steel_spin",player+aim*1.15f,4,Angle(aim));
            if(moon){
                int count=(Equipped==Item.Equinox?3:Equipped==Item.Sabre?2:1)+perks[4]*2;
                for(int i=0;i<count;i++)Fire(player,Turn(aim,(i-(count-1)*.5f)*13),false,Pow(3),2);
            }
            if(reaper)Fx("Cethiel/Fire",player,8.2f*slashScale,Angle(aim));
            else if(hammer)Fx("Mira/ember_impact_ring",player+aim*1.65f,5.8f);
            else Fx(moon?"Mira/ember_fang_cut":"Kitchen/crescent_slash",
                player+aim*(moon?1.55f:.3f),5.4f*slashScale,Angle(aim));
            StrikeArc(reach,arc,Equipped==Item.Maul?2.35f:hammer?1.35f:heavy?.82f:.36f);
        }
        bool Thrust=>Equipped==Item.Drill||Equipped==Item.Frost||Equipped==Item.Spear;
        float lungeTime,lungeSpeed;
        readonly HashSet<Mob> pierced=new HashSet<Mob>();
        readonly HashSet<Prop> struckProps=new HashSet<Prop>();
        void StartLunge()
        {
            bool spear=Equipped==Item.Spear;
            if(Equipped==Item.Drill)for(int j=-perks[4];j<=perks[4];j++)Fire(player,Turn(aim,j*13),false,Pow(2),8);
            lungeTime=Mathf.Min(swing*.64f,spear?.16f:.115f);
            lungeSpeed=(spear?3f:1.65f)/lungeTime;
            dash=0;grace=Mathf.Max(grace,lungeTime);
            pierced.Clear();struckProps.Clear();
            Fx(spear?"Mira/ember_thrust":"Mira/shock_thrust",player+attackDir*1.65f,4.5f,Angle(attackDir));
            if(!spear)Fx("Mira/frost_glyph",player,1.8f);
            Fx("Kitchen/dash_dust",player,2.4f,Angle(attackDir));
            StrikeArc(2.45f,.72f,.24f);
        }
        void StepLunge(float dt)
        {
            float step=Mathf.Min(dt,lungeTime);
            lungeTime-=step;
            player=Move(player,attackDir*(lungeSpeed*step),.32f,Fighting);
            StrikeArc(2.45f,.72f,.24f);
        }
        void StrikeArc(float reach,float arc,float push)
        {
            if(Has(31))reach*=1.25f;
            if(Has(27))push*=1.7f;
            int power=Pow(Hand.damage)+perks[1]*2+(Equipped==Item.Blade&&combo%3==0?3:0);
            Smash(player,attackDir,reach,arc,power);
            for(int i=mobs.Count-1;i>=0;i--){
                var m=mobs[i];Vector2 p=m.body.transform.position,v=p-player;
                if(v.magnitude>reach+(m.boss?1.45f:0) || (v.magnitude>.7f && Vector2.Dot(v.normalized,attackDir)<arc)
                    ||!Visible(p)||(Thrust&&!pierced.Add(m)))continue;
                Hurt(i,power,"Mira/steel_hit_spark",push);
            }
        }
        void Beam(int index,Vector2 from,Vector2 dir,bool pulse)
        {
            float length=0;
            for(float d=0;d<=19;d+=.08f)
            {
                if(!Clear(from+dir*d,.04f,Fighting)) break;
                length=d;
            }
            string id=Equipped==Item.Focus||Twin?"Mira/ruby_helix_":Equipped==Item.Jade?"Mira/jade_resonance_":"Mira/ion_laser_";
            int frame=(int)(clock*12)%8;
            float height=Equipped==Item.Focus?.8f+.17f*Heat: Twin?.8f:1.1f,cap=Mathf.Min(height,length*.5f),span=length-2*cap;
            int repeats=Mathf.CeilToInt(span/(2*height));
            float part=span/Mathf.Max(1,repeats);
            for(int j=0;j<BeamParts;j++){
                var r=beamLines[index,j];r.enabled=j<=repeats+1 && length>.04f;
                if(!r.enabled)continue;
                bool end=j==repeats+1;
                r.sprite=art.Strip(id+(j==0?"start":end?"end":"mid"))[frame];
                r.transform.position=from+dir*(j==0?cap*.5f:end?length-cap*.5f:cap+(j-.5f)*part);
                r.transform.rotation=Quaternion.Euler(0,0,Angle(dir));
                r.transform.localScale=new Vector3(j==0||end?cap:part*.5f+.01f,height,1);
            }
            if(index<2 && (Has(15)||Equipped==Item.Aurora)){
                if(length<18.95f && length>.15f){
                    var endPoint=from+dir*length;
                    Vector2 normal=!Clear(endPoint+Vector2.right*dir.x*.09f,.04f,Fighting)?Vector2.right:Vector2.up;
                    Beam(index+2,endPoint-dir*.04f,Vector2.Reflect(dir,normal),pulse);
                }else for(int j=0;j<BeamParts;j++)beamLines[index+2,j].enabled=false;
            }
            if(!pulse)return;
            foreach(var prop in nearby){
                var v=prop.Target-from;float d=Vector2.Dot(dir,v);
                if(prop.hp>0 && d>=0 && d<=length+.3f && (v-dir*d).magnitude<(prop.Wall?1.45f:.6f))StrikeProp(prop,Mathf.Max(3,Hand.damage));
            }
            Mob first=null;float closest=length+1;
            for(int i=mobs.Count-1;i>=0;i--)
            {
                Vector2 p=mobs[i].body.transform.position,v=p-from;
                float d=Vector2.Dot(dir,v);
                if(d>=0 && d<=length && (v-dir*d).magnitude<(mobs[i].boss?1.8f:.65f))
                {
                    var m=mobs[i];
                    if(Equipped==Item.Jade)m.slow=.65f;
                    if(Equipped==Item.Conduit&&d<closest){first=m;closest=d;}
                    Hurt(i,Pow(Hand.damage+Heat)+(Has(16)&&beamHeld>=1?2:0),"Tiny/hit_spark_frost",Equipped==Item.Pulse?.7f:0);
                }
            }
            if(first!=null)ChainLightning(first);
        }
        int Heat=>Equipped==Item.Focus?Mathf.Min(3,(int)(beamHeld/.55f)):0;
        void ChainLightning(Mob first){
            Vector2 at=first.body.transform.position;
            var seen=new HashSet<Mob>{first};
            for(int n=0;n<3;n++){
                Mob target=ClosestTarget(at,4.85f,seen);
                if(target==null)break;
                Vector2 to=target.body.transform.position;
                Trace(at,to,"Mira/ion_laser_mid",.63f);seen.Add(target);
                Hurt(mobs.IndexOf(target),Pow(3),"Magic/spark",0);at=to;
            }
        }
        SpriteRenderer secondPet,ghost;float ghostTime,ghostTick;int petPower;
        void TickGhost(float dt){
            if(!ghost)return;
            if((ghostTime-=dt)<=0){Destroy(ghost.gameObject);ghost=null;return;}
            Vector2 pos=player+Vector2.up*1.6f;
            if(!Clear(pos,.12f,Fighting))pos=player;
            ghost.transform.position=pos;
            if((ghostTick-=dt)<=0 && mobs.Count>0){
                Fire(pos,((Vector2)mobs[0].body.transform.position-pos).normalized,false,4,8,true);ghostTick=.55f;
            }
        }
        void TickPet(float dt)
        {
            if(!familiar) return;
            petTime-=dt;petShot-=dt;
            if(petTime<=0) {RemoveSatellites();if(secondPet)Destroy(secondPet.gameObject);if(familiar)Destroy(familiar.gameObject);familiar=null;pet=Item.None;return;}
            if(TickCompanion(dt))return;
            Vector2 p=player+new Vector2(Mathf.Cos(clock*2)*1.15f,.95f+Mathf.Sin(clock*2)*.42f);
            if(!Clear(p,.15f,Fighting)) p=player;
            familiar.transform.position=p;familiar.sprite=familiarFrames[(int)(clock*9)%4];
            if(secondPet){secondPet.transform.position=player-(p-player)+Vector2.up*.6f;secondPet.sprite=familiar.sprite;}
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
            petShot=book[pet].delay/(SpeedFactor*(Has(18)?1.4f:1));
            int count=book[pet].hits;
            for(int j=0;j<count;j++){
                var d=Turn(best.normalized,(j-(count-1)*.5f)*10);
                Fire(p,d,false,petPower,pet==Item.Wisp||pet==Item.Covenant?8:pet==Item.Imp?1:0,true);
                if(secondPet)Fire(player,d,false,petPower,8,true);
            }
        }
    }
}
