using System.Collections.Generic;
using UnityEngine;
using Room=EmberMine.FloorPlan.Room;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        readonly int[] upgrade=new int[3];
        readonly HashSet<Room> used=new HashSet<Room>();
        readonly Dictionary<Room,SpriteRenderer> relics=new Dictionary<Room,SpriteRenderer>();
        int hearts,kills,offerings;
        bool siteOpen,revealed;
        float trialTime;
        Item prize,hidden,trophy;
        string SiteTitle=>new[]{"星火锻台","幸运转盘","血契祭坛","限时试炼","双星熔炉","旅人营地","密室宝藏"}[(int)here.Kind-7];
        Sprite SiteIcon(RoomKind kind){
            switch(kind){
                case RoomKind.Forge:return art.Icon("weapon_big_hammer");
                case RoomKind.Draw:return art.Icon("coin_anim_f0");
                case RoomKind.Shrine:return art.Icon("flask_big_red");
                case RoomKind.Trial:return art.Icon("skull");
                case RoomKind.Fusion:return book[Item.Aurora].icon;
                case RoomKind.Camp:return art.Icon("ui_heart_full");
                default:return mapCache;
            }
        }
        void SetupSites(){
            used.Clear();relics.Clear();siteOpen=revealed=false;trialTime=0;
            var rng=new System.Random(floor.Seed^92407);
            List<Item> pool=new List<Item>(), rare=new List<Item>();
            foreach(var item in itemOrder){
                var w=book[item];
                if(item==Item.Sword||w.grade==5||w.kind==Kind.Support)continue;
                pool.Add(item);if(w.grade>=3)rare.Add(item);
            }
            prize=pool[rng.Next(pool.Count)];hidden=rare[rng.Next(rare.Count)];trophy=rare[rng.Next(rare.Count)];
            foreach(var r in floor.Rooms)if((int)r.Kind>=7){
                var icon=Draw("Relic",SiteIcon(r.Kind),Center(r),3,1.35f);
                relics.Add(r,icon);
                Child(icon,glow,Vector2.zero,3,new Color(.38f,.88f,1,.34f),1);
                Child(icon,glow,Vector2.up*.92f,1,new Color(.55f,.85f,1,.33f),2);
                icon.transform.GetChild(1).localScale=new Vector3(.85f,3.7f,1);
            }
        }
        Item Evolve(Item item){
            var w=book[item];
            if(w.grade==5)return item;
            if(w.kind==Kind.Support)return Item.Eclipse;
            if(w.draw>0)return Item.Starfall;
            if(item>=FirstNew){
                switch(w.kind){
                    case Kind.Melee:return Item.Tempest;
                    case Kind.Beam:return Item.Conduit;
                    case Kind.Familiar:return Item.Legion;
                }
            }
            switch(w.kind){
                case Kind.Melee:return Item.Equinox;
                case Kind.Beam:return Item.Aurora;
                case Kind.Volley:return Item.Comet;
                default:return Item.Covenant;
            }
        }
        Item Reward=>here.Kind==RoomKind.Secret?hidden:here.Kind==RoomKind.Trial?trophy:prize;
        string SlotName(int i)=>inventory[i]==Item.None?"空槽":book[inventory[i]].name+(upgrade[i]>0?" +"+upgrade[i]:"");
        int ForgeCost(int i)=>8+upgrade[i]*6;
        int First(int i)=>i==2?1:0;
        int Last(int i)=>i==0?1:2;
        string Option(int i){
            switch(here.Kind){
                case RoomKind.Camp:return i==0?"恢复全部生命与护甲":i==1&&hearts<3?"生命上限 +1，回复 1 点":"";
                case RoomKind.Shrine:return i!=0?"":MaxLife<=1?"至少保留 1 点生命上限":
                    $"生命上限  {MaxLife} → {MaxLife-1}        护甲上限  {MaxArmor} → {MaxArmor+1}";
                case RoomKind.Forge:
                    var w=inventory[i];
                    if(w==Item.None||book[w].grade==5)return "";
                    return SlotName(i)+"   →   "+(upgrade[i]==2?book[Evolve(w)].name:book[w].kind==Kind.Support?"冷却缩短 15%":"基础伤害 +20%")+"    /    "+ForgeCost(i)+" 金币";
                case RoomKind.Fusion:
                    int a=First(i),b=Last(i);
                    if(inventory[a]==Item.None||inventory[b]==Item.None||book[inventory[a]].grade==5)return "";
                    return SlotName(a)+"  +  "+SlotName(b)+"   →   "+book[Evolve(inventory[a])].name+"    /    24 金币";
                case RoomKind.Draw:if(!revealed)return i==0?"花 12 金币抽取一件武器":"";
                    break;
            }
            return (inventory[i]==Item.None?"放入":"替换")+"  "+SlotName(i);
        }
        void ReadSite(){
            hintTime-=Time.deltaTime;
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.E)){siteOpen=false;waitingClick=true;return;}
            int i=NumberKey();if(i>=0)ApplySite(i);
        }
        bool Spend(int price){
            if(coins<price){Say("金币不足");return false;}
            coins-=price;return true;
        }
        void Give(int i,Item w){
            inventory[i]=w;upgrade[i]=0;Equip(i);Discover(w);
            if(book[w].grade==5)Note(4);
        }
        void ApplySite(int i){
            if(!siteOpen||used.Contains(here)||Option(i)=="")return;
            switch(here.Kind){
                case RoomKind.Forge:
                    if(!Spend(ForgeCost(i)))return;
                    if(upgrade[i]==2)Give(i,Evolve(inventory[i]));
                    else upgrade[i]++;
                    break;
                case RoomKind.Fusion:
                    if(!Spend(24))return;
                    int a=First(i),b=Last(i);
                    inventory[b]=Item.None;upgrade[b]=0;Give(a,Evolve(inventory[a]));break;
                case RoomKind.Camp:
                    if(i==0){health=MaxLife;armor=MaxArmor;}
                    else {hearts++;health++;} break;
                case RoomKind.Shrine:
                    if(MaxLife<=1){Say("至少保留 1 点生命上限");return;}
                    offerings++;health=Mathf.Min(health,MaxLife);armor=Mathf.Min(armor+1,MaxArmor);break;
                default:
                    if(here.Kind==RoomKind.Draw&&!revealed){if(Spend(12)){revealed=true;hintTime=0;Sound(3);}return;}
                    Give(i,Reward);break;
            }
            siteOpen=false;waitingClick=true;used.Add(here);relics[here].gameObject.SetActive(false);
            Sound(3);Fx("Pixogen/FireWork_002",Center(here),4);
            Say(SiteTitle+"   ·   已完成");
        }
        void SiteUI(float width){
            float x=width/2-245;
            bool shrine=here.Kind==RoomKind.Shrine;
            Shade(width);Frame(new Rect(x,87,490,shrine?260:370),edge);
            SpriteIcon(SiteIcon(here.Kind),x+54,136,40);
            Label(x,109,490,38,SiteTitle,gold,22);
            Label(x+347,112,125,30,coins+" 金币",gold,14);
            bool select=here.Kind==RoomKind.Secret||here.Kind==RoomKind.Trial||here.Kind==RoomKind.Draw&&revealed;
            if(select){
                var w=book[Reward];
                SpriteIcon(w.icon,x+55,185,31);
                Label(x+78,155,380,28,w.name+"     "+Rating(w),Rarity[w.grade],15);
                Label(x+78,183,380,23,w.description,muted);
            }else Label(x+20,154,450,44,here.Kind==RoomKind.Shrine?"本局生效，献出 1 点生命上限，换取 1 格可恢复护甲":here.Kind==RoomKind.Fusion?"消耗两件武器，按前一件进化，神话不可作主材":here.Kind==RoomKind.Forge?"每层一次，强化到 +2 后可在下一座锻台进化":"本房间只能领取一次",muted);
            for(int i=0;i<3;i++){
                string msg=Option(i);
                if(msg==""&&here.Kind!=RoomKind.Forge&&here.Kind!=RoomKind.Fusion)continue;
                if(ActionButton(x+28,216+53*i,434,43,(i+1)+"     "+(msg==""?"无可用装备":msg),msg!=""?aqua:edge)){ApplySite(i);return;}
            }
            Label(x,shrine?284:390,490,36,hintTime>0?hint:"E  /  Esc    离开",gold);
        }
    }
}
