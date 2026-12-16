using UnityEngine;
using Room=EmberMine.FloorPlan.Room;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        Font hudFont;
        static readonly string[] RoomsZH={"入口","战斗","精英","宝箱","遭遇","首领","出口"};
        static readonly Color ink=new Color32(11,14,33,240),edge=new Color32(63,80,112,255),
            gold=new Color32(255,202,104,255),aqua=new Color32(100,234,241,255),muted=new Color32(176,194,222,255);
        static readonly Color[] classColors={gold,aqua,new Color32(255,138,113,255),new Color32(200,155,255,255),new Color32(137,239,154,255)};
        GUIStyle textStyle;
        static void Box(Rect r,Color c)
        {
            GUI.color=c; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=Color.white;
        }
        void Label(float x,float y,float w,float h,string value,Color color,int size=13,bool left=false)
        {
            textStyle.fontSize=size;
            textStyle.normal.textColor=color;
            textStyle.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            GUI.Label(new Rect(x,y,w,h),value,textStyle);
        }
        void Frame(Rect r,Color border,float inset=1)
        {
            Box(r,border);Box(new Rect(r.x+inset,r.y+inset,r.width-inset*2,r.height-inset*2),ink);
        }
        void SpriteIcon(Sprite pic,float x,float y,float size)
        {
            var rect=pic.rect;var tex=pic.texture;
            float ratio=Mathf.Min(size/rect.width,size/rect.height);
            float w=rect.width*ratio,h=rect.height*ratio;
            GUI.DrawTextureWithTexCoords(new Rect(x-w/2,y-h/2,w,h),tex,
                new Rect(rect.x/tex.width,rect.y/tex.height,rect.width/tex.width,rect.height/tex.height));
        }
        string RoomName(Room r)
        {
            if(r==floor.Encounter && visited.Contains(r)) return floor.IsShop?"商店":"伏击";
            return RoomsZH[(int)r.Kind];
        }
        Sprite mapSword,mapElite,mapCache,mapEvent,mapLoot,mirrorIcon;
        void InitMapIcons()
        {
            mapSword=art.Item("weapons",16,112,16);
            mapElite=art.Item("iron-weapons",16,208,16);
            mapCache=art.Item("chests",80,48,16);
            mapLoot=art.Item("chests",32,16,16);
            mapEvent=art.Item("books",208,144,16);
            mirrorIcon=art.Item("armours",112,64,16);
        }
        Sprite RoomIcon(Room room)
        {
            if(room==floor.Start) return art.Icon("wizzard_m_idle_anim_f0");
            if(room==floor.Treasure) return looted?art.Icon("chest_full_open_anim_f2"):mapCache;
            if(room==floor.Encounter){
                if(!visited.Contains(room))return mapEvent;
                if(floor.IsShop)return art.Icon("coin_anim_f0");
                if(claimed)return art.Icon("chest_full_open_anim_f2");
                return room==here&&mobs.Count>0?art.Icon("skull"):mapLoot;
            }
            if(room==floor.EndRoom)
                return floor.HasBoss&&!unlocked?art.Icon(bossActors[Act]+"_run_anim_f0"):art.Icon(unlocked?"doors_leaf_open":"doors_leaf_closed");
            return room.Kind==RoomKind.Elite?mapElite:mapSword;
        }
        void DrawMap(float width,bool all)
        {
            float pitch=all?84:23,cx=all?width/2:width-74,cy=all?270:74;
            float side=all?52:18,half=side/2,radius=all?223:62;
            if(all)Box(new Rect(0,0,width,540),new Color(.018f,.02f,.058f,.78f));
            Frame(new Rect(cx-radius,cy-radius,radius*2,radius*2),edge,all?2:1);
            foreach(var r in floor.Rooms)
            {
                if(!all&&!visited.Contains(r)) continue;
                float x=cx+(r.Col-2)*pitch,y=cy+(2-r.Row)*pitch;
                foreach(var t in r.Links)
                {
                    float dx=(t.Col-r.Col)*pitch,dy=(r.Row-t.Row)*pitch;
                    float b=all?6:2;
                    bool seen=visited.Contains(r)&&visited.Contains(t);
                    Box(new Rect(x+Mathf.Min(0,dx)-b/2,y+Mathf.Min(0,dy)-b/2,Mathf.Abs(dx)+b,Mathf.Abs(dy)+b),
                        seen?(Color)new Color32(78,153,171,255):edge);
                }
            }
            foreach(var r in floor.Rooms)
            {
                if(!all&&!visited.Contains(r)&&!r.Links.Exists(visited.Contains))continue;
                float x=cx+(r.Col-2)*pitch,y=cy+(2-r.Row)*pitch;
                bool current=r==here,seen=visited.Contains(r);
                Color c=r==floor.EndRoom?new Color(1,.34f,.37f):r==floor.Treasure?gold:r==floor.Encounter?
                    new Color(.75f,.58f,1):r.Kind==RoomKind.Elite?new Color(1,.55f,.3f):seen?muted:edge;
                if(current){
                    float pad=all?6:2;
                    Box(new Rect(x-half-pad,y-half-pad,side+2*pad,side+2*pad),new Color(.12f,.94f,1,.27f));
                }
                Frame(new Rect(x-half,y-half,side,side),current?aqua:c,all?(current?4:2):(current?2:1));
                if(current)Box(new Rect(x-half+2,y-half+2,side-4,side-4),new Color(.08f,.57f,.68f,.32f));
                bool cleared=seen&&!current&&(r.Kind==RoomKind.Battle||r.Kind==RoomKind.Elite);
                if(cleared)GUI.color=new Color(.65f,.74f,.88f,.62f);
                bool start=r==floor.Start;
                SpriteIcon(RoomIcon(r),x,y-(start?(all?6:2):0),start?(all?44:16):(all?36:14));
                GUI.color=Color.white;
                if(all&&current){
                    float bob=Mathf.Round(2*Mathf.Sin(Time.unscaledTime*5));
                    for(int i=0;i<4;i++)Box(new Rect(x-8+i*2,y-39+i*2+bob,16-i*4,2),aqua);
                }
            }
        }
        void DrawStats(float width)
        {
            Frame(new Rect(12,12,216,91),edge);
            for(int i=0;i<6;i++)SpriteIcon(art.Icon(i<health?"ui_heart_full":"ui_heart_empty"),31+i*19,29,17);
            SpriteIcon(art.Icon("coin_anim_f0"),159,29,15);
            Label(173,16,54,25,coins.ToString(),gold,14,true);
            Box(new Rect(22,42,112*Mathf.Clamp01(1-ready/DashDelay),3),aqua);
            Label(22,48,200,24,Code(stage)+"   "+regions[Act]+"   /   "+RoomName(here)+"房",Color.white,14,true);
            Label(22,73,200,21,"探索 "+visited.Count+" / "+floor.Rooms.Count+"     "+(skill<=0?"Q 雷潮已就绪":"Q 雷潮 "+skill.ToString("0.0")+" s"),muted,12,true);
            string status=(shields>0?"护盾 ×"+shields+"   ":"")+(fury>0?"战歌 "+Mathf.CeilToInt(fury)+"s   ":"")+
                (familiar?"召唤 "+Mathf.CeilToInt(petTime)+"s":"");
            if(status.Length>0){Box(new Rect(12,106,216,24),ink);Label(21,106,204,24,status,aqua,12,true);}
            for(int i=0;i<3;i++){
                float x=width*.5f-76+52*i;
                Frame(new Rect(x,452,48,46),slot==i?gold:edge,slot==i?2:1);
                if(inventory[i]!=Item.None)SpriteIcon(book[inventory[i]].icon,x+26,476,31);
                else Label(x+8,455,35,40,"空",edge,14);
                Label(x+2,453,14,16,(i+1).ToString(),slot==i?gold:muted,11);
            }
            if(perks[Mirror]>0){
                Frame(new Rect(width/2+87,460,31,31),aqua);
                SpriteIcon(mirrorIcon,width/2+102,475,24);
            }
            string weaponLabel=Hand.name+"   ·   "+classNames[(int)Hand.kind];
            if(Hand.kind==Kind.Support&&supportDelay>0)weaponLabel+="   "+Mathf.CeilToInt(supportDelay)+"s";
            Box(new Rect(width/2-120,424,240,24),ink);
            Label(0,424,width,24,weaponLabel,classColors[(int)Hand.kind]);
            foreach(var m in mobs)
            {
                if(m.boss)
                {
                    float w=Mathf.Min(310,width-480);
                    Frame(new Rect(width/2-w/2,12,w,43),edge);
                    Label(0,13,width,24,bosses[Act]+"     "+m.hp+" / "+m.max,gold,14);
                    Box(new Rect(width/2-w/2+9,39,(w-18)*m.hp/m.max,7),new Color(1,.2f,.31f));
                }
                else{
                    var v=cam.WorldToScreenPoint(m.body.transform.position);
                    float x=v.x*540/Screen.height-14,y=540-v.y*540/Screen.height-38;
                    Box(new Rect(x-1,y-1,30,6),ink);
                    Box(new Rect(x,y,28f*m.hp/m.max,4),new Color(1,.2f,.31f));
                }
            }
            if(panel!=Panel.None||choosing||complete||health<=0)return;
            string prompt=hintTime>0?hint:Prompt();
            if(here==floor.Start && visited.Count==1 && hintTime<=0 && !Input.GetKey(KeyCode.Tab))
                prompt=floor.HasBoss?"按住 Tab 找到红色首领房  ·  击败 "+bosses[Act]:"按住 Tab 寻找红框大门  ·  近战挥击可斩落敌弹";
            if(prompt.Length>0){
                Box(new Rect(width/2-220,381,440,33),ink);
                Label(0,381,width,33,prompt,gold,14);
            }
            if(clock<9||Input.GetKey(KeyCode.H)){
                Box(new Rect(0,505,width,35),ink);
                Label(0,505,width,35,"WASD 移动     左键 使用     1–3 切换     空格 冲刺     Q 雷潮     E 互动     Tab 地图     H 装备     R 新局     T 重试",muted);
            }
            if(Input.GetKey(KeyCode.H))
            {
                Label(0,121,width,32,"种子 "+runSeed+"   ·   "+(perks[Mirror]>0?"镜返  ·  近战反弹敌弹":"近战可斩落敌弹"),aqua,14);
                Frame(new Rect(width/2-235,161,470,177),edge);
                for(int i=0;i<3;i++){
                    var w=inventory[i]==Item.None?null:book[inventory[i]];
                    if(w!=null)SpriteIcon(w.icon,width/2-201,192+i*55,36);
                    Label(width/2-165,167+i*55,380,25,(i+1)+"   "+(w==null?"空槽":w.name+"   /   "+classNames[(int)w.kind]),gold,14,true);
                    if(w!=null)Label(width/2-165,190+i*55,380,25,w.description,muted,13,true);
                }
            }
        }
        void DrawPanel(float width)
        {
            Box(new Rect(0,0,width,540),new Color(.015f,.02f,.06f,.84f));
            bool replace=pending>=0,shop=panel==Panel.Shop;
            string title=replace?"选择替换的武器":shop?"旅行商店":panel==Panel.Chest?"宝箱  ·  二选一":"伏击战利品  ·  二选一";
            Label(0,68,width,42,title,gold,23);
            Label(0,112,width,28,replace?"获得 "+book[Displayed[pending]].name+" 后，原武器将被替换":shop?"持有 "+coins+" 金币":"选择后装入空槽，满槽时可指定替换",muted,14);
            int n=replace||shop?3:2;
            float step=Mathf.Min(220,(width-40)/n);
            for(int i=0;i<n;i++)
            {
                bool heal=!replace&&i==2;
                Item id=replace?inventory[i]:heal?Item.None:Displayed[i];
                Weapon w=id==Item.None?null:book[id];
                bool sold=heal?boughtHeal:w==null;
                float x=width/2+(i-n*.5f)*step+6,span=step-12;
                Rect rect=new Rect(x,159,span,215);
                Color c=heal?aqua:sold?muted:classColors[(int)w.kind];
                Frame(rect,rect.Contains(Event.current.mousePosition)?gold:edge,2);
                if(!sold)SpriteIcon(heal?art.Icon("flask_big_green"):w.icon,x+span/2,205,52);
                Label(x,237,span,28,sold?"售罄":heal?"生命药水":w.name,c,17);
                if(!sold){
                    Label(x,266,span,20,heal?"消耗品":classNames[(int)w.kind],muted,12);
                    string desc=heal?"恢复 3 点生命":w.description;
                    int split=desc.IndexOf('，',Mathf.Min(4,desc.Length));
                    if(split>0 && desc.Length>13) desc=desc.Substring(0,split)+"\n"+desc.Substring(split+1);
                    Label(x+9,287,span-18,46,desc,Color.white,13);
                    Label(x,335,span,28,"[ "+(i+1)+" ]   "+(replace?"替换":shop?Price(i)+" 金币":"领取"),gold,14);
                    if(GUI.Button(rect,GUIContent.none,GUIStyle.none)){if(replace)ConfirmItem(i);else SelectItem(i);return;}
                }
            }
            Label(0,396,width,30,hintTime>0?hint:"按数字键或点击选择     ·     E / Esc 返回",muted,14);
        }
#if UNITY_EDITOR
        bool previewMap;
#else
        const bool previewMap=false;
#endif
        bool ShowingMap=>Input.GetKey(KeyCode.Tab)||previewMap;
        void OnGUI()
        {
            if(floor==null||Screen.height<1||!blade)return;
            var old=GUI.matrix;var saved=GUI.skin.label.font;
            GUI.skin.label.font=hudFont;
            if(textStyle==null) textStyle=new GUIStyle(GUI.skin.label){wordWrap=true,richText=false};
            float s=Mathf.Min(Screen.height/540f,Screen.width/720f),width=Screen.width/s;
            GUI.matrix=Matrix4x4.TRS(new Vector3(0,(Screen.height-540*s)/2,0),Quaternion.identity,new Vector3(s,s,1));
            bool fullMap=ShowingMap&&panel==Panel.None&&!choosing&&health>0&&!complete;
            if(!fullMap)DrawStats(width);
            DrawMap(width,fullMap);
            if(health<=0||complete){
                Box(new Rect(0,0,width,540),new Color(.025f,.03f,.08f,.8f));
                Label(0,185,width,54,complete?"九关通关   ·   深渊已平息":"冒险结束   ·   "+Code(stage),gold,26);
                Label(0,247,width,36,"持有 "+coins+" 金币   /   本局种子 "+runSeed,Color.white,15);
                Label(0,306,width,40,"R   新的一局        T   相同种子重试",aqua,14);
            }
            else if(choosing)DrawChoice(width);
            else if(panel!=Panel.None)DrawPanel(width);
            GUI.skin.label.font=saved;GUI.matrix=old;
        }
    }
}
