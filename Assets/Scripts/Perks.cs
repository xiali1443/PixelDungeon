using UnityEngine;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        System.Random perkRng;
        const int Mirror=6;
        readonly int[] perks=new int[40],offers=new int[3];
        static readonly string[] names={"疾风","重刃","引雷","踏风","分裂火花","余烬复苏","镜返","鹰眼","汲取","寻星","折返","贯穿","碎裂","亡者回响","锋芒","棱光","聚焦","双重契约","羁绊","幻步","追击","铁壁","急修","强健","拾荒","商会徽记","风暴之心","重压","飞步","破釜沉舟","破盾脉冲","裂空","后援","涌流","斩首","锐意","贪财","加速弹道","星幕","猎手"};
        static readonly string[] info={"攻速提高 16%","近战伤害增加 2","雷潮冷却缩短 1 秒","冲刺冷却缩短 20%","弹幕和剑气额外发射两枚","清场后恢复 1 点生命","近战将敌弹打回敌人","攻击有 20% 概率暴击，造成双倍伤害","每击杀 12 个敌人恢复 1 点生命","弹体和剑气转向附近敌人","弹体碰墙反弹一次","弹体多穿过一个敌人","弹体命中时对附近敌人造成 2 点伤害","每击杀 5 个敌人召来灵体助战 8 秒","反弹的敌弹伤害翻倍","激光遇墙折射一次","持续照射 1 秒后每次伤害增加 2","额外召唤一只同步攻击的伙伴","召唤物攻速额外提高 40%","冲刺留下伤害残影","击杀刷新冲刺冷却","护甲上限增加 1 并回满","回甲等待缩短至 2.5 秒","生命上限增加 1 并回满","击破木箱额外得到 2 金币","商店商品打七折","雷潮伤害翻倍并扩大范围","近战击退提高 70%","移动速度提高 15%","生命不超过一半时增伤 40%","护甲耗尽时清除附近弹幕","近战挥击范围提高 25%","每次换关额外回血 2 点","增益类冷却缩短 30%","对首领伤害提高 30%","满甲时单次伤害加 1","精英、伏击和挑战清场额外得 10 金币","友方弹体飞行速度提高 40%","每次清场后至少保留 1 层护盾","对生命低于三成的敌人增伤 50%"};
        bool Has(int id)=>perks[id]>0;
        bool choosing;
        float DashDelay=>(role==2?.68f:.8f)*Mathf.Pow(.8f,perks[3]);
        float StormDelay=>(role==0?4.5f:5)-perks[2];
        void ResetPerks(int value)
        {
            perkRng=new System.Random(value^7351);
            System.Array.Clear(perks,0,perks.Length);
            choosing=false;
        }
        bool Carries(Kind category)=>System.Array.Exists(inventory,w=>w!=Item.None&&book[w].kind==category);
        bool Synergy(int id){
            switch(id){
                case 14:return Has(Mirror)&&Carries(Kind.Melee);
                case 15:case 16:return Carries(Kind.Beam);
                case 17:case 18:return Carries(Kind.Familiar);
                case 19:return Has(3)||Has(20)||role==2;
                case 20:return Has(3)||Has(19)||role==2;
                case 4:case 9:case 10:case 11:case 12:case 37:
                    return Carries(Kind.Volley)||System.Array.Exists(inventory,w=>w==Item.Moon||w==Item.Sabre||w==Item.Equinox||w==Item.Drill);
                case 21:case 22:case 35:return role==1||Has(21)||Has(22)||Has(35);
                case 26:return Has(2);
                case 31:case 27:return Carries(Kind.Melee)&&Has(1);
                case 33:return Carries(Kind.Support);
                default:return false;
            }
        }
        void OfferPerks()
        {
            if(choosing || stage>=8 || !unlocked)return;
            perkRng=new System.Random(floor.Seed^7351);
            var pool=new System.Collections.Generic.List<int>();
            for(int k=0;k<names.Length;k++)
                if(perks[k]<(k<4?3:1) && (k!=14 || Has(Mirror)))pool.Add(k);
            int featured=stage==0 && perks[Mirror]==0?perkRng.Next(3):-1;
            int match=Mirror;
            if(featured<0){
                var tied=pool.FindAll(Synergy);
                if(tied.Count>0){featured=perkRng.Next(3);match=tied[perkRng.Next(tied.Count)];}
            }
            if(featured>=0)pool.Remove(match);
            for(int i=0;i<3;i++)
            {
                if(i==featured){offers[i]=match;continue;}
                int j=perkRng.Next(pool.Count);
                offers[i]=pool[j]; pool.RemoveAt(j);
            }
            choosing=true;Sound(3);
        }
        void ReadChoice()
        {
            if(Input.GetKeyDown(KeyCode.Alpha1)) Pick(0);
            else if(Input.GetKeyDown(KeyCode.Alpha2)) Pick(1);
            else if(Input.GetKeyDown(KeyCode.Alpha3)) Pick(2);
        }
        void Pick(int i)
        {
            if(!choosing)return;
            int id=offers[i];perks[id]++;choosing=false;
            if(id==21)armor=MaxArmor;
            if(id==23)health=MaxLife;
            Note(1);
            stage++;
            health=Mathf.Min(MaxLife,health+(Has(32)?3:1));
            LoadStage();SaveEntry();
            Fx("Tiny/sparkle_ember",player,3);
        }
        readonly Sprite[] perkIcons=new Sprite[40];
        Sprite PerkIcon(int i){
            if(i==Mirror)return mirrorIcon;
            if(!perkIcons[i])perkIcons[i]=art.Item(i%2==0?"books":"armours",i%8*16,(i/8*2+i%2)*16,16);
            return perkIcons[i];
        }
        void DrawChoice(float width)
        {
            Box(new Rect(0,0,width,540),new Color(.016f,.014f,.06f,.78f));
            Label(0,78,width,34,"深 层 回 响     /     "+(stage+1)+"   ·   8",aqua,16);
            Label(0,390,width,30,"选择一项能力带入下一层    ·    青色标记与当前装备或能力联动    ·    按住 H 查看能力",muted);
            var heading=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=18,fontStyle=FontStyle.Bold};
            var sub=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=13,wordWrap=true};
            heading.normal.textColor=new Color(1,.85f,.54f);sub.normal.textColor=Color.white;
            GUI.Label(new Rect(0,134,width,40),Code(stage)+"  通关    ·    选择强化进入 "+Code(stage+1),heading);
            float span=Mathf.Min(208,(width-20)/3);
            for(int i=0;i<3;i++)
            {
                int id=offers[i];
                float x=width/2+span*(i-1.5f)+4,w=span-8;
                var rect=new Rect(x,184,w,185);
                bool hover=rect.Contains(Event.current.mousePosition);
                Box(rect,hover?new Color(1,.75f,.3f):new Color(.29f,.46f,.65f));
                Box(new Rect(x+2,186,w-4,181),new Color(.07f,.09f,.18f));
                bool linked=Synergy(id);
                if(linked){
                    Box(new Rect(x+2,186,w-4,4),aqua);
                    Label(x+7,194,48,24,"联动",aqua,12);
                }
                if(perks[id]>0)Label(x+w-52,194,45,24,"Lv."+(perks[id]+1),gold,12);
                SpriteIcon(PerkIcon(id),x+w/2,225,38);
                GUI.Label(new Rect(x,248,w,30),names[id],heading);
                GUI.Label(new Rect(x+9,278,w-18,46),info[id],sub);
                GUI.Label(new Rect(x,331,w,25),"[ "+(i+1)+" ]",sub);
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none)) {Pick(i);return;}
            }
        }
    }
}
