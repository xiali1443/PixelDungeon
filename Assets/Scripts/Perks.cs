using UnityEngine;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        System.Random perkRng;
        const int Mirror=6;
        readonly int[] perks=new int[Mirror+1], offers=new int[3];
        static readonly string[] names={"疾风","重刃","引雷","踏风","分裂火花","余烬复苏","镜返"};
        static readonly string[] info={"攻击速度提高 16%","近战伤害增加 2 点","雷潮冷却缩短 1 秒","冲刺冷却缩短 20%","弹幕与剑气额外发射两枚","每次清房恢复 1 点生命","近战击回敌弹\n沿原路飞回并伤害敌人"};
        static readonly string[] symbols={"coin_anim_f0","flask_big_red","flask_big_blue","flask_big_green","flask_big_yellow","ui_heart_full"};
        bool choosing;
        float DashDelay=>.8f*Mathf.Pow(.8f,perks[3]);
        float StormDelay=>5-perks[2];
        void ResetPerks(int value)
        {
            perkRng=new System.Random(value^7351);
            System.Array.Clear(perks,0,perks.Length);
            choosing=false;
        }
        void OfferPerks()
        {
            if(choosing || stage>=8 || !unlocked)return;
            var pool=new System.Collections.Generic.List<int>{0,1,3};
            if(perks[2]<3) pool.Add(2);
            if(perks[4]==0) pool.Add(4);
            if(perks[5]==0) pool.Add(5);
            if(perks[Mirror]==0) pool.Add(Mirror);
            int featured=stage==0 && perks[Mirror]==0?perkRng.Next(3):-1;
            if(featured>=0)pool.Remove(Mirror);
            for(int i=0;i<3;i++)
            {
                if(i==featured){offers[i]=Mirror;continue;}
                int j=perkRng.Next(pool.Count);
                offers[i]=pool[j]; pool.RemoveAt(j);
            }
            choosing=true;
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
            perks[offers[i]]++;choosing=false;
            stage++;
            health=Mathf.Min(6,health+1);
            LoadStage();
            Fx("Tiny/sparkle_ember",player,3);
        }
        void DrawChoice(float width)
        {
            Box(new Rect(0,0,width,540),new Color(.016f,.014f,.06f,.78f));
            var heading=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=18,fontStyle=FontStyle.Bold};
            var sub=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=13,wordWrap=true};
            heading.normal.textColor=new Color(1,.85f,.54f);sub.normal.textColor=Color.white;
            GUI.Label(new Rect(0,134,width,40),Code(stage)+"  通关    ·    选择强化进入 "+Code(stage+1),heading);
            float span=Mathf.Min(208,(width-20)/3);
            for(int i=0;i<3;i++)
            {
                int id=offers[i];
                float x=width/2+span*(i-1.5f)+4,w=span-8;
                var rect=new Rect(x,190,w,164);
                bool hover=rect.Contains(Event.current.mousePosition);
                Box(rect,hover?new Color(1,.75f,.3f):new Color(.29f,.46f,.65f));
                Box(new Rect(x+2,192,w-4,160),new Color(.07f,.09f,.18f));
                if(id==Mirror)SpriteIcon(mirrorIcon,x+w/2,225,38);
                else GUI.DrawTexture(new Rect(x+w/2-18,207,36,36),art.Load("Dungeon/"+symbols[id]),ScaleMode.ScaleToFit);
                GUI.Label(new Rect(x,248,w,30),names[id],heading);
                GUI.Label(new Rect(x+4,278,w-8,36),info[id],sub);
                GUI.Label(new Rect(x,316,w,25),"[ "+(i+1)+" ]",sub);
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none)) {Pick(i);return;}
            }
        }
    }
}
