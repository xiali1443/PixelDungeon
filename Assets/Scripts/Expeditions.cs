using System;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;
using Room=EmberMine.FloorPlan.Room;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        [Serializable] sealed class Result{
            public int seed,stage,role,seconds,kills,hits,damage,rooms,clean,coins;
            public bool won;
            public int[] loadout;
        }
        [Serializable] sealed class Journal{public List<Result> runs=new List<Result>();}
        const string HistoryKey="Mine6.Journal";
        Journal journal=new Journal();
        int runDamage,runHits,roomsWon,untouched,roomHits,ignoreHallFrame=-1;
        float runTime;
        bool resultLogged;
        int confirmRestart;
        string TimeLabel(int seconds)=>seconds/60+" 分 "+(seconds%60).ToString("00")+" 秒";
        void BeginLog(){
            resultLogged=false;runTime=0;runHits=runDamage=roomHits=roomsWon=untouched=confirmRestart=0;
        }
        void ReadJournal(string data){
            if(string.IsNullOrEmpty(data))return;
            try{
                var saved=JsonUtility.FromJson<Journal>(data);
                if(saved==null||saved.runs==null)return;
                saved.runs.RemoveAll(r=>r==null||r.stage<0||r.stage>8||r.role<0||r.role>=jobs.Length||
                    r.loadout==null||r.loadout.Length!=3||Array.Exists(r.loadout,w=>w!=0&&!book.ContainsKey(SavedItem(w))));
                if(saved.runs.Count>6)saved.runs.RemoveRange(6,saved.runs.Count-6);
                // Leave retired icons blank without changing the historical result.
                foreach(var run in saved.runs)
                    for(int i=0;i<run.loadout.Length;i++)
                        if(!book.ContainsKey((Item)run.loadout[i]))run.loadout[i]=0;
                journal=saved;
            }catch(ArgumentException){Debug.LogWarning("Unreadable journal skipped");}
        }
        void FinishLog(){
            if(resultLogged||Training||(!complete&&health>0))return;
            resultLogged=true;
            journal.runs.Insert(0,new Result{seed=runSeed,stage=stage,role=role,won=complete,seconds=(int)runTime,
                damage=runDamage,kills=kills,hits=runHits,rooms=roomsWon,clean=untouched,coins=coins,
                loadout=Array.ConvertAll(inventory,x=>(int)x)});
            if(journal.runs.Count>6)journal.runs.RemoveAt(6);
            if(!testing){PlayerPrefs.SetString(HistoryKey,JsonUtility.ToJson(journal));PlayerPrefs.Save();}
        }
        void DrawHistory(float x){
            if(journal.runs.Count==0){
                SpriteIcon(mapEvent,x+311,222,57);
                Label(x,268,622,38,"完成一次冒险后，这里会保留最近六局战绩",muted,14);
            }
            int i=0;
            foreach(var r in journal.runs){
                float y=106+i++*55;
                Frame(new Rect(x,y,622,51),r.won?gold:edge);
                SpriteIcon(art.Icon(actors[r.role]+"_idle_anim_f0"),x+29,y+22,36);
                Label(x+55,y+1,161,25,(r.won?"通关  ":"止步  ")+Code(r.stage)+"   "+jobs[r.role],r.won?gold:aqua,13,true);
                Label(x+55,y+24,196,23,"种子 "+r.seed,muted,11,true);
                Label(x+218,y+1,264,25,"击杀 "+r.kills+"     伤害 "+r.damage+"     受击 "+r.hits,Color.white,13,true);
                Label(x+218,y+24,264,23,TimeLabel(r.seconds)+"    无伤清场 "+r.clean+" / "+r.rooms,muted,12,true);
                for(int k=0;k<3;k++)if(r.loadout[k]!=0)SpriteIcon(book[(Item)r.loadout[k]].icon,x+501+k*43,y+25,31);
            }
        }
        void DrawRunResult(float width){
            Shade(width);
            float x=width/2-249;
            Frame(new Rect(x,58,498,422),complete?gold:edge,2);
            Label(x,80,498,46,complete?"九关通关  ·  深渊已平息":"冒险结束  ·  "+Code(stage),gold,24);
            Label(x,129,498,26,jobs[role]+"    /    "+TimeLabel((int)runTime)+"    /    种子 "+runSeed,muted,14);
            DrawRunStats(x+19,178);
            for(int i=0;i<3;i++){
                float a=x+24+i*150;
                if(inventory[i]==Item.None)continue;
                SpriteIcon(book[inventory[i]].icon,a+75,292,42);
                Label(a,316,150,24,SlotName(i),Rarity[book[inventory[i]].grade]);
            }
            Label(x,346,498,29,"剩余金币  "+coins,muted,13);
            if(ActionButton(x+24,392,145,46,"R   新冒险",aqua)){Begin(Random.Range(1,99999999));return;}
            if(ActionButton(x+177,392,145,46,"T   同种子重试",gold)){Begin(runSeed);return;}
            if(ActionButton(x+330,392,145,46,"Esc   大厅",muted))OpenHall();
        }
        void DrawRunStats(float x,float y){
            string[] labels={"击杀","有效伤害","受击","无伤清场"};
            string[] values={kills.ToString(),runDamage.ToString(),runHits.ToString(),untouched+" / "+roomsWon};
            for(int i=0;i<4;i++){
                float a=x+i*115;
                Box(new Rect(a,y,112,72),new Color(.09f,.13f,.22f));
                Label(a,y+3,112,26,labels[i],muted);
                Label(a,y+31,112,35,values[i],aqua,19);
            }
        }

        bool HandleRestart(){
            if(confirmRestart!=0){
                if(Input.GetKeyDown(KeyCode.Escape)){confirmRestart=0;waitingClick=true;}
                else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))RestartNow();
                return true;
            }
            if(siteOpen||panel!=Panel.None||choosing||ShowingMap||Input.GetKey(KeyCode.H))return false;
            int mode=Input.GetKeyDown(KeyCode.R)?1:Input.GetKeyDown(KeyCode.T)?2:0;
            if(mode==0)return false;
            confirmRestart=mode;CancelBow();HideBeams();
            if(complete||health<=0)RestartNow();
            return true;
        }
        void RestartNow(){Begin(confirmRestart==1?Random.Range(1,99999999):runSeed);}
        void ConfirmRestartUI(float width){
            Shade(width);float x=width/2-204;
            Frame(new Rect(x,170,408,194),gold,2);
            Label(x,186,408,37,confirmRestart==1?"重新生成地牢？":"用相同种子重开？",gold,20);
            Label(x+10,229,388,37,"将替换 "+Code(stage)+" 的存档，装备和本局能力都会重置",muted);
            if(ActionButton(x+27,287,170,43,"Esc   继续探索",aqua)){confirmRestart=0;waitingClick=true;return;}
            if(ActionButton(x+211,287,170,43,"Enter   确认重开",gold))RestartNow();
        }

        bool CanTravel(Room to)=>to!=null&&here!=to&&visited.Contains(to)&&!Training&&!Fighting&&!hall&&!choosing&&
            !siteOpen&&panel==Panel.None&&health>0&&!complete&&confirmRestart==0;
        void Travel(Room to){
            if(!CanTravel(to))return;
            CancelBow();ClearProjectiles();waitingClick=true;
            dash=lungeTime=swing=shake=0;elapsed=100;
            player=Center(to);Enter(to);
            hero.transform.position=player;scarf.transform.position=player+new Vector2(aim.x<0?.85f:-.85f,.14f);
            blade.transform.position=player+aim*.88f;shimmer.transform.position=blade.transform.position;
            cameraFocus=player;Follow();hintTime=0;
            Fx("Mira/arcane_keystone",player,2.7f);Sound(3,.65f);
        }
    }
}
