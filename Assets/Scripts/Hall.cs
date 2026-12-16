using UnityEngine;
using System.Collections.Generic;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        const string SaveKey="Mine6.Entry",KnownKey="Mine6.Seen",MedalKey="Mine6.Notes";
        static bool testing=false;
        bool hall,paused;
        int role,selected,tab,page,notes;
        string record;
        readonly HashSet<Item> seenItems=new HashSet<Item>();
        static readonly string[] medals={"","完成一个小关","击败一位首领","踏入隐藏房","拥有神话武器","在时限内完成试炼","突破九个小关"};
        static readonly string[] jobs={"矿灯术士","铁卫","夜行者"};
        static readonly string[] actors={"wizzard_m","knight_m","elf_f"};
        static readonly string[] traits={"雷潮冷却缩短 0.5 秒","护甲上限 +1","移速 +10% · 冲刺冷却 −15%"};
        bool Earned(int id)=>(notes&(1<<id))!=0;
        readonly List<Item> catalogue=new List<Item>();
        static readonly string[] filters={"全部","新增","近战","激光","弹幕","召唤","增益","神话"};
        int filter;
        int Pages=>Mathf.Max(1,(catalogue.Count+7)/8);
        string SourceHint(Item item){
            string route=null;
            switch(item){
                case Item.Sword:return "初始装备  ·  每次冒险携带";
                case Item.Equinox:route="原有近战（如矿工短剑）";break;
                case Item.Aurora:route="原有激光（如极光线圈）";break;
                case Item.Comet:route="除弓弩外的弹幕武器";break;
                case Item.Covenant:route="原有召唤（如夜巡魔印）";break;
                case Item.Tempest:route="新增近战（如飞返环刃）";break;
                case Item.Starfall:route="任意非神话弓弩";break;
                case Item.Conduit:route="新增激光（如聚焦光炬）";break;
                case Item.Legion:route="新增召唤（如驻地弩台）";break;
                case Item.Eclipse:route="任意非神话增益装备";break;
            }
            if(route!=null)return "以"+route+"为主材，锻造进化或熔炉融合";
            return book[item].kind==Kind.Support?"宝箱、商店、伏击战利品":
                book[item].grade>=3?"宝箱、商店、伏击、转盘、限时试炼、密室":"宝箱、商店、伏击、转盘";
        }
        void FilterBook(int index){
            page=0;filter=index;catalogue.Clear();
            foreach(var item in itemOrder){
                var w=book[item];
                if(index==0||index==1&&item>=FirstNew||index==7&&w.grade==5||
                    index>=2&&index<=6&&(int)w.kind==index-2)catalogue.Add(item);
            }
        }
        void InitHall(){
            FilterBook(0);
            hall=!testing;paused=false;
            if(!testing){
                ReadJournal(PlayerPrefs.GetString(HistoryKey,""));
                notes=PlayerPrefs.GetInt(MedalKey,0);
                foreach(var str in PlayerPrefs.GetString(KnownKey,"").Split(','))
                    if(int.TryParse(str,out var n)&&book.ContainsKey((Item)n))seenItems.Add((Item)n);
                record=PlayerPrefs.GetString(SaveKey,"");
            }
            seenItems.Add(Item.Sword);
        }
        void Note(int i){
            if(Earned(i))return;
            notes|=1<<i;
            if(!testing){PlayerPrefs.SetInt(MedalKey,notes);PlayerPrefs.Save();}
        }
        void Discover(Item w){
            if(!seenItems.Add(w)||testing)return;
            PlayerPrefs.SetString(KnownKey,string.Join(",",System.Linq.Enumerable.Select(seenItems,a=>(int)a)));PlayerPrefs.Save();
        }
        void SaveEntry(){
            if(Training)return;
            var list=new List<int>{runSeed,stage,role,health,armor,coins,slot,hearts,kills};
            foreach(var w in inventory)list.Add((int)w);
            list.AddRange(upgrade);list.AddRange(perks);list.Add(offerings);
            list.AddRange(new[]{runDamage,runHits,(int)runTime,roomsWon,untouched});
            record=string.Join(",",list);
            if(!testing){PlayerPrefs.SetString(SaveKey,record);PlayerPrefs.Save();}
        }
        void EndEntry(){
            record="";
            if(!testing){PlayerPrefs.DeleteKey(SaveKey);PlayerPrefs.Save();}
        }
        static Item SavedItem(int id)=>id==42?Item.Pike:id==51?Item.Focus:(Item)id;
        bool Restore(){
            if(string.IsNullOrEmpty(record))return false;
            var data=record.Split(',');
            int legacyLength=15+perks.Length;
            if(data.Length!=legacyLength&&data.Length!=legacyLength+1&&data.Length!=legacyLength+6)return false;
            int[] v=new int[data.Length];
            for(int i=0;i<v.Length;i++)if(!int.TryParse(data[i],out v[i])||(i>0&&v[i]<0))return false;
            int trades=v.Length==legacyLength?0:v[legacyLength];
            if(v[1]>8||v[2]>2||v[3]<1||v[3]>10||trades>9||v[6]>2||v[7]>3||v[9+v[6]]==0)return false;
            for(int i=0;i<3;i++){
                Item item=SavedItem(v[i+9]);
                if((item!=Item.None&&!book.ContainsKey(item))||v[i+12]>2)return false;
                v[i+9]=(int)item;
            }
            for(int i=0;i<perks.Length;i++)if(v[15+i]>(i<4?3:1))return false;
            if(v[3]>6+v[7]+v[15+23]-trades || v[4]>3+v[15+21]+(v[2]==1?1:0)+trades)return false;
            BeginLog();
            if(data.Length==legacyLength+6){
                runDamage=v[legacyLength+1];runHits=v[legacyLength+2];runTime=v[legacyLength+3];
                roomsWon=v[legacyLength+4];untouched=v[legacyLength+5];
            }
            offerings=trades;role=selected=v[2];runSeed=v[0];stage=v[1];health=v[3];armor=v[4];coins=v[5];slot=v[6];hearts=v[7];kills=v[8];
            idle=Cycle(actors[role]+"_idle");run=Cycle(actors[role]+"_run");
            for(int i=0;i<3;i++){inventory[i]=(Item)v[9+i];upgrade[i]=v[12+i];}
            ResetPerks(runSeed);
            System.Array.Copy(v,15,perks,0,perks.Length);
            choosing=complete=hall=paused=false;restoreIn=0;LoadStage();return true;
        }
        void Begin(int value){
            hall=paused=false;NewRun(value);SaveEntry();Sound(3);
        }
        void OpenHall(){
            tab=page=0;selected=role;paused=health>0&&!complete;hall=true;
        }
        void Resume(){
            if(paused){hall=paused=false;waitingClick=true;return;}
            if(!string.IsNullOrEmpty(record)&&Restore())return;
            tab=1;
        }
        void ReadHall(){
            if(ignoreHallFrame==Time.frameCount)return;
            if(tab==2){
                if(Input.GetKeyDown(KeyCode.LeftArrow))page=(page+Pages-1)%Pages;
                if(Input.GetKeyDown(KeyCode.RightArrow))page=(page+1)%Pages;
            }
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(tab!=0)tab=0;else if(paused)Resume();return;
            }
            if(tab==1){
                int choice=NumberKey();
                if(choice>=0&&(choice==0||Earned(choice)))selected=choice;
            }
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){
                if(tab==0)Resume();else if(tab==1)StartSelected();
            }
        }
        void StartSelected(){
            role=selected;Begin(seed==0?Random.Range(1,99999999):seed);
        }
        void Shade(float width)=>Box(new Rect(-1000,-1000,width+2000,2540),new Color(.012f,.016f,.052f,.79f));
        bool ActionButton(float x,float y,float w,float h,string label,Color c){
            var rect=new Rect(x,y,w,h);
            bool hover=rect.Contains(Event.current.mousePosition);
            Frame(rect,hover?gold:c);
            if(hover)Box(new Rect(x+2,y+2,w-4,h-4),new Color(.2f,.38f,.48f,.48f));
            Label(x+3,y,w-6,h,label,hover?gold:c,14);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }
        void DrawHall(float width){
            Shade(width);
            float cx=width*.5f,x=cx-311;
            Box(new Rect(x,53,622,2),edge);Box(new Rect(cx-48,52,96,4),gold);
            if(tab==0){
                Label(0,74,width,29,"E M B E R    /    M I N E",gold,14);
                Label(0,98,width,65,"余 烬 矿 坑",Color.white,40);
                Label(0,162,width,28,"三片遗迹     ·     九层深井     ·     一把短剑",aqua,14);
                for(int i=0;i<3;i++){
                    float pos=cx+(i-1)*112;
                    SpriteIcon(art.Icon(actors[i]+"_idle_anim_f"+((int)(Time.unscaledTime*6)%4)),pos,243,76);
                }
                bool can=paused||!string.IsNullOrEmpty(record);
                if(ActionButton(cx-166,305,332,46,paused?"继续探索":can?"继续上次冒险   /   小关入口":"选择角色    ·    开始冒险",gold))Resume();
                if(can&&ActionButton(cx-166,360,332,38,"开启新冒险",aqua))tab=1;
                if(ActionButton(cx-166,can?407:361,152,39,"图鉴与试炼   "+seenItems.Count+"/"+book.Count,aqua)){tab=2;FilterBook(0);}
                if(ActionButton(cx-8,can?407:361,84,39,"成就",muted))tab=3;
                if(ActionButton(cx+82,can?407:361,84,39,"战绩",muted))tab=4;
                if(!Application.isEditor&&ActionButton(cx-63,502,126,28,"退出游戏",muted))Application.Quit();
                Label(0,465,width,32,"Enter  确认       Esc  暂停或返回       M  声音"+(mutedAudio?"关":"开"),muted,12);
                return;
            }
            if(tab!=2)Label(x,62,622,45,tab==1?"选择探险者":tab==4?"最 近 战 绩":"远 征 成 就",gold,23);
            if(tab==1){
                for(int i=0;i<3;i++){
                    float a=x+i*210;
                    bool open=i==0||Earned(i);
                    Frame(new Rect(a,126,202,223),i==selected?gold:edge,2);
                    GUI.color=open?Color.white:Color.gray;
                    SpriteIcon(art.Icon(actors[i]+"_idle_anim_f0"),a+101,195,84);GUI.color=Color.white;
                    Label(a,246,202,30,jobs[i],open?aqua:muted,18);
                    Label(a+8,277,186,54,open?traits[i]:medals[i]+"后解锁",open?Color.white:muted);
                    if(open&&GUI.Button(new Rect(a,126,202,223),GUIContent.none,GUIStyle.none))selected=i;
                }
                if(ActionButton(cx-145,371,290,47,string.IsNullOrEmpty(record)?"带上短剑出发":"出发并替换旧进度",gold)){StartSelected();return;}
            }else if(tab==2){
                for(int i=0;i<filters.Length;i++)
                    if(ActionButton(x+78*i,66,75,36,filters[i],i==filter?gold:muted))FilterBook(i);
                Item highlighted=Item.None;
                for(int i=0;i<8&&page*8+i<catalogue.Count;i++){
                    Item w=catalogue[page*8+i];
                    var entry=book[w];bool found=seenItems.Contains(w);
                    float a=x+i%2*314,b=115+i/2*80;
                    var tile=new Rect(a,b,308,73);
                    bool hover=tile.Contains(Event.current.mousePosition);
                    Frame(tile,hover?gold:found?Rarity[entry.grade]:edge,hover?2:1);
                    SpriteIcon(entry.icon,a+34,b+36,41);
                    Label(a+64,b+4,239,23,(found?"已收集   ":"未收集   ")+entry.name,Rarity[entry.grade],14,true);
                    Label(a+64,b+25,239,19,Rating(entry),muted,11,true);
                    Label(a+64,b+42,238,30,entry.description,Color.white,11,true);
                    if(hover){highlighted=w;Label(a+242,b+4,62,23,"试用",gold,12);}
                    if(GUI.Button(tile,GUIContent.none,GUIStyle.none)){Train(w);return;}
                }
                if(Pages>1&&ActionButton(x,451,110,36,"上一页",aqua))page=(page+Pages-1)%Pages;
                if(Pages>1&&ActionButton(x+512,451,110,36,"下一页",aqua))page=(page+1)%Pages;
                Label(0,489,width,22,(page+1)+" / "+Pages+"   ·   "+catalogue.Count+" 件   ·   点击试用，练习不解锁图鉴",muted,12);
                Label(0,511,width,23,highlighted==Item.None?"悬停查看获得方式":SourceHint(highlighted),highlighted==Item.None?muted:gold,12);
            }else if(tab==4)DrawHistory(x);
            else{
                for(int i=1;i<medals.Length;i++){
                    float y=63+i*55;
                    Frame(new Rect(x+44,y,534,44),Earned(i)?gold:edge);
                    SpriteIcon(PerkIcon(i+4),x+78,y+22,28);
                    Label(x+110,y,333,44,medals[i]+(i<=2?"     ·     解锁"+jobs[i]:""),Color.white,14,true);
                    Label(x+445,y,130,44,Earned(i)?"已达成":"未达成",Earned(i)?gold:muted);
                }
            }
            if(ActionButton(cx-70,451,140,36,"返回大厅",aqua))tab=0;
        }
    }
}
