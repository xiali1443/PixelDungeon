using UnityEngine;
using System.Collections.Generic;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        // Keep the existing 1..40 IDs stable for checkpoints, discovery and the journal.
        const Item FirstNew=Item.Disc;
        void InitExpansion()
        {
            book[Item.Disc]=new Weapon("飞返环刃",Kind.Melee,art.Item("steel-weapons",240,256,10),0.76f,-135,"回旋刃飞出再折返，往返各命中一次",6,4,1,6);
            book[Item.Quake]=new Weapon("余震战锤",Kind.Melee,art.Item("bronze-weapons",32,176,9),0.81f,-135,"砸地后留下印记，半秒后再次震击",10,4,1,7);
            book[Item.Pike]=new Weapon("白鹭长戟",Kind.Melee,art.Item("steel-weapons",288,64,8),0.5f,-135,"长距离刺击，戟尖命中造成双倍伤害",7,5,1,0);
            book[Item.Shard]=new Weapon("碎光匣",Kind.Volley,art.Item("Micro",56,38,11),0.59f,0,"命中或飞出四格后分裂为三枚碎片",5,3,1,9);
            book[Item.Skip]=new Weapon("跳星魔典",Kind.Volley,art.Item("books",80,32,13),0.44f,0,"在四个不同目标之间依次弹跳",6,6,1,0);
            book[Item.Mine]=new Weapon("伏雷符",Kind.Volley,art.Item("books",48,48,13),0.85f,0,"布下感应雷，敌人靠近或三秒后爆炸",15,6,1,0);
            book[Item.StormBow]=new Weapon("引雷长弓",Kind.Volley,art.Item("Dante",0,336,10),0.24f,0,"蓄力穿透，满弦命中会引雷波及周围",14,6,1,0,drawTime:0.68f);
            book[Item.Echo]=new Weapon("回声连弩",Kind.Volley,art.Item("Dante",48,352,10),0.27f,0,"满蓄力后沿瞄准方向连续射出三箭",6,4,3,0,drawTime:0.65f);
            book[Item.Focus]=new Weapon("聚焦光炬",Kind.Beam,art.Item("gold-weapons",80,240,10),0.2f,-135,"持续照射逐步升温，最高每跳多三点",3,5,1,0);
            book[Item.Axis]=new Weapon("双极光栅",Kind.Beam,art.Item("bronze-weapons",80,208,10),0.21f,-135,"朝前后两端同时发射激光",3,2,2,0);
            book[Item.Turret]=new Weapon("驻地弩台",Kind.Familiar,art.Item("Dante",32,336,10),0.42f,0,"向前部署固定弩台，再次点击可移位",6,4,1,0);
            book[Item.Orbit]=new Weapon("护身星盘",Kind.Familiar,art.Item("gold-weapons",272,192,10),0.44f,-135,"召来两枚环绕星刃，接触时切割敌人",7,5,1,0);
            book[Item.Bomber]=new Weapon("爆裂灵使",Kind.Familiar,art.Item("books",192,32,13),0.82f,0,"召唤灵使追击，近身后反复引爆",11,7,1,0);
            book[Item.Mender]=new Weapon("缮甲精灵",Kind.Familiar,art.Item("books",112,64,13),0.55f,0,"跟随射击，每五秒修复一格护甲",4,12,1,0);
            book[Item.Sand]=new Weapon("迟滞沙漏",Kind.Support,art.Item("potions",176,80,13),14f,0,"六秒内敌弹减速六成，换武器仍生效",0,20,1,0);
            book[Item.Boots]=new Weapon("裂地战靴",Kind.Support,art.Item("armours",112,144,13),15f,0,"六秒内可频繁冲刺，起点和落点震击",0,22,1,0);
            book[Item.Halo]=new Weapon("守夜星环",Kind.Support,art.Item("armours",64,64,13),18f,0,"召来三颗卫星，自动拦截靠近的敌弹",0,22,1,0);
            book[Item.Tempest]=new Weapon("万刃归潮",Kind.Melee,art.Item("gold-weapons",256,304,9),0.76f,-135,"三道回旋刃同时飞出，归途再斩一次",5,8,3,15,myth:true);
            book[Item.Starfall]=new Weapon("星陨天弓",Kind.Volley,art.Item("Dante",48,368,10),0.26f,0,"满弦贯穿沿线敌人，每个落点引发星爆",21,10,1,10,myth:true,drawTime:0.71f);
            book[Item.Conduit]=new Weapon("雷网棱镜",Kind.Beam,art.Item("steel-weapons",80,304,10),0.18f,-135,"持续光束从首个命中点跳向三个邻敌",5,9,1,0,myth:true);
            book[Item.Legion]=new Weapon("星轨卫队",Kind.Familiar,art.Item("books",160,160,13),0.42f,0,"一对环刃自动追射，持续到换关",6,10,2,0,myth:true);
            book[Item.Eclipse]=new Weapon("时隙王冠",Kind.Support,art.Item("armours",80,240,13),18f,0,"五秒内敌弹凝滞，攻速提升六成，结束清弹",0,30,1,0,myth:true);
        }
    }
}
