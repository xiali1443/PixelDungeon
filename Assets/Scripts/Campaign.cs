using UnityEngine;
using System.Collections.Generic;
using Room = EmberMine.FloorPlan.Room;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        enum Panel { None, Chest, Shop, Spoils }
        static readonly string[] regions={"失落矿坑","霜辉遗城","熔火深渊"};
        static readonly string[] bosses={"岩窟巨魔","永冻巨像","焚星魔君"};
        static readonly string[] bossActors={"ogre","big_zombie","big_demon"};
        int runSeed,stage;
        int Act=>stage/3;
        static string Code(int i)=>(i/3+1)+"-"+(i%3+1);
        bool unlocked,looted,claimed,boughtHeal,waitingClick;
        SpriteRenderer eventProp,exit;
        readonly Item[] chestItems=new Item[2],stock=new Item[2],spoils=new Item[2];
        Panel panel;
        int pending=-1;
        string hint;
        float hintTime;
        Item[] Displayed=>panel==Panel.Shop?stock:panel==Panel.Chest?chestItems:spoils;
        static Vector2 Center(Room r)=>new Vector2(r.X,r.Y);
        bool Near=>here!=null && (player-Center(here)).sqrMagnitude<2.35f*2.35f;
        void Say(string text){hint=text;hintTime=2.25f;}
        void NewRun(int value)
        {
            BeginLog();runSeed=value;stage=0;health=6;armor=MaxArmor;restoreIn=0;coins=slot=0;complete=false;
            inventory[0]=Item.Sword;inventory[1]=inventory[2]=Item.None;
            ResetPerks(value);
            offerings=hearts=kills=0;armor=MaxArmor;System.Array.Clear(upgrade,0,3);
            string actor=role==1?"knight_m":role==2?"elf_f":"wizzard_m";
            idle=Cycle(actor+"_idle");run=Cycle(actor+"_run");
            LoadStage();
        }
        void PlanLoot()
        {
            var pool=new List<Item>();
            foreach(var item in itemOrder)
                if(item!=Item.Sword && book[item].grade<5 && System.Array.IndexOf(inventory,item)<0) pool.Add(item);
            var rng=new System.Random(floor.Seed^79613);
            foreach(var options in new[]{chestItems,stock,spoils})
            {
                for(int i=0;i<2;i++)
                {
                    var valid=pool.FindAll(w=>(i==0 || book[w].kind!=book[options[0]].kind) &&
                        (i!=0 || book[w].kind!=Kind.Support));
                    if(valid.Count==0) valid=pool;
                    int Weight(Item w){
                        int rarity=book[w].grade;
                        return rarity==4?2+Act*5:rarity==3?6+Act*4:rarity==2?12:15-Act*5;
                    }
                    int total=0;
                    foreach(var w in valid)total+=Weight(w);
                    int roll=rng.Next(total);Item item=valid[0];
                    foreach(var w in valid)if((roll-=Weight(w))<0){item=w;break;}
                    options[i]=item;pool.Remove(item);
                }
            }
        }
        void PlaceRewards()
        {
            panel=Panel.None;pending=-1;waitingClick=true;
            unlocked=looted=claimed=boughtHeal=false;
            hintTime=0;hint="";exit=eventProp=null;
            PlanLoot();
            cache=Draw("Cache",art.Icon("chest_full_open_anim_f0"),Center(floor.Treasure),2,1.5f);
            Child(cache,glow,Vector2.zero,3,new Color(1,.65f,.1f,.32f),1);
            eventProp=Draw("Encounter",art.Icon("chest_full_open_anim_f0"),Center(floor.Encounter),2,1.3f);
            eventProp.color=new Color(.76f,.52f,1);
            Child(eventProp,glow,Vector2.zero,3,new Color(.7f,.3f,1,.32f),1);
        }
        void RevealEvent()
        {
            if(floor.IsShop)
            {
                eventProp.sprite=art.Icon("angel_idle_anim_f0");
                eventProp.color=Color.white;
                Say("旅行商人  ·  靠近后按 E 交易");
            }
            else
            {
                eventProp.gameObject.SetActive(false);
                Say("遭遇伏击  ·  击败敌人夺回补给");
            }
        }
        void ClearRoom()
        {
            roomsWon++;
            if(roomHits==runHits){
                untouched++;
                if(here.Kind==RoomKind.Battle||here.Kind==RoomKind.Elite){
                    Say("无伤清场  ·  本局第 "+untouched+" 间");
                    hintTime=1.35f;
                }
            }
            health=Mathf.Min(MaxLife,health+perks[5]);
            if(Has(38))shields=Mathf.Max(1,shields);
            if(Has(36)&&(here==floor.Encounter||here.Kind==RoomKind.Trial||here.Kind==RoomKind.Elite))coins+=10;
            if(here.Kind==RoomKind.Boss)Note(2);
            if(here.Kind==RoomKind.Trial){
                if(trialTime>0){Note(5);Say("挑战完成  ·  中央领取武器");}
                else{coins+=6;used.Add(here);Say("超时  ·  获得 6 金币，房门已开");}
            }
            if(here==floor.Encounter && !floor.IsShop)
            {
                eventProp.gameObject.SetActive(true);
                eventProp.color=Color.white;
                coins+=8;Say("伏击解除  ·  靠近战利品按 E 领取");
            }
            if(here!=floor.EndRoom) return;
            unlocked=true;
            if(stage==8) {complete=true;Note(6);FinishLog();EndEntry();HideBeams();return;}
            portalAge=0;
            exit=Draw("Gate",art.Strip("Mira/arcane_portal_open")[0],Center(here),2,3.3f);
            Child(exit,glow,Vector2.zero,2.2f,new Color(.12f,.92f,1,.58f),1);
            Fx("Kitchen/arcane_burst",Center(here),4);
            Say("出口已开启  ·  可继续探索或返回出口");
        }
        string Prompt()
        {
            if(Fighting)return "";
            string crack=CrackHint();if(crack.Length>0)return crack;
            if((int)here.Kind>=7&&!used.Contains(here))return (Near?"E   ":"靠近中央  ·  ")+SiteTitle;
            if(here==floor.EndRoom && unlocked) return Near?"E   结束 "+Code(stage)+"  ·  选择强化后前往 "+Code(stage+1):"靠近中央出口结束本关";
            if(here==floor.Treasure && !looted) return Near?"E   开启宝箱  ·  两件武器任选一件":"靠近中央宝箱";
            if(here==floor.Encounter && (floor.IsShop||!claimed))
                return floor.IsShop?(Near?"E   旅行商店":"靠近商人交易"):(Near?"E   领取战利品":"靠近中央宝箱");
            return "";
        }
        void Interact()
        {
            if(!Near||Fighting||health<=0||complete||choosing||panel!=Panel.None)return;
            if((int)here.Kind>=7&&!used.Contains(here)){siteOpen=true;hintTime=0;HideBeams();return;}
            if(here==floor.EndRoom && unlocked){OfferPerks();HideBeams();return;}
            if(here==floor.Treasure && !looted) panel=Panel.Chest;
            if(here==floor.Encounter && (floor.IsShop||!claimed)) panel=floor.IsShop?Panel.Shop:Panel.Spoils;
            if(panel!=Panel.None){pending=-1;hintTime=0;HideBeams();}
        }
        void ClosePanel()
        {
            panel=Panel.None;pending=-1;waitingClick=true;hintTime=0;
        }
        int Price(int i)=>panel!=Panel.Shop?0:Mathf.CeilToInt((i==2?6:8+Act*2+4*book[stock[i]].grade)*(Has(25)?.7f:1));
        void SelectItem(int i)
        {
            if(panel==Panel.None || pending>=0) return;
            if(i==2 && panel==Panel.Shop)
            {
                if(boughtHeal||health>=MaxLife){Say(boughtHeal?"药水已售罄":"生命已满");return;}
                if(coins<Price(2)){Say("金币不足");return;}
                boughtHeal=true;coins-=Price(2);health=Mathf.Min(MaxLife,health+3);
                Fx("Pixogen/HolyCross",player,3); Say("已恢复生命");return;
            }
            if(i<0||i>=2||Displayed[i]==Item.None)return;
            if(coins<Price(i)){Say("金币不足，清理战斗房可赚取金币");return;}
            pending=i;hintTime=0;
            int free=System.Array.IndexOf(inventory,Item.None);
            if(free>=0) ConfirmItem(free);
        }
        void ConfirmItem(int target)
        {
            if(pending<0||panel==Panel.None||target<0||target>=3||coins<Price(pending))return;
            Item w=Displayed[pending];
            if(w==Item.None)return;
            bool damage=book[w].kind!=Kind.Support;
            for(int i=0;i<3;i++) if(i!=target && inventory[i]!=Item.None && book[inventory[i]].kind!=Kind.Support) damage=true;
            if(!damage){Say("请保留至少一件攻击武器");return;}
            coins-=Price(pending);
            if(panel==Panel.Shop) stock[pending]=Item.None;
            else
            {
                var renderer=panel==Panel.Chest?cache:eventProp;
                renderer.sprite=art.Icon("chest_full_open_anim_f2");
                if(panel==Panel.Chest)looted=true;else claimed=true;
                Fx("Pixogen/FireWork_002",Center(here)+Vector2.up,4);
            }
            inventory[target]=w;upgrade[target]=0;Discover(w);Sound(3);Equip(target);ClosePanel();
            Say(book[w].name+"   ·   "+book[w].description);
            Fx("Tiny/sparkle_ember",player,2.8f);
        }
        void ReadPanel()
        {
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.E))
            {if(pending>=0)pending=-1;else ClosePanel();return;}
            int choice=NumberKey();
            if(choice<0)return;
            if(pending>=0)ConfirmItem(choice);else SelectItem(choice);
        }
        int NumberKey()=>Input.GetKeyDown(KeyCode.Alpha1)?0:Input.GetKeyDown(KeyCode.Alpha2)?1:Input.GetKeyDown(KeyCode.Alpha3)?2:-1;
    }
}
