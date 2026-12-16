using System.Collections.Generic;
using UnityEngine;
using Room=EmberMine.FloorPlan.Room;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        sealed class Prop
        {
            public Vector2 point,normal;
            public Room room,other;
            public SpriteRenderer sprite;
            public Prop twin;
            public int hp;
            public bool Wall=>other!=null;
            public Vector2 Target=>point-normal*.55f;
        }
        readonly List<Prop> props=new List<Prop>();
        readonly List<Prop> nearby=new List<Prop>();
        void SetNearby(){
            nearby.Clear();
            foreach(var p in props)if(p.room==here && p.hp>0)nearby.Add(p);
        }
        void MakeCrate(Room room,Vector2 position)
        {
            if(!floor.Open(Mathf.RoundToInt(position.x),Mathf.RoundToInt(position.y)))return;
            var sprite=Draw("Breakable crate",art.Icon("crate"),position,3,1.18f);
            props.Add(new Prop{point=position,room=room,sprite=sprite,hp=3});
        }
        Prop MarkWall(Room room,Room other)
        {
            Vector2 n=(Center(other)-Center(room)).normalized;
            var pos=Center(room)+n*((n.x==0?room.Ry:room.Rx)+1);
            var sprite=Draw("Cracked masonry",art.Icon("wall_hole_2"),pos,3);
            Vector2 side=new Vector2(-n.y,n.x);
            Child(sprite,art.Icon("wall_hole_1"),side,1,new Color(1,.72f,.4f),3);
            Child(sprite,art.Icon("wall_hole_1"),-side,1,new Color(1,.72f,.4f),3);
            Child(sprite,glow,Vector2.zero,2.7f,new Color(1,.45f,.04f,.52f),4);
            Child(sprite,art.Strip("Mira/ember_forge_wheel")[3],Vector2.zero,1.42f,Color.white,5);
            var p=new Prop{room=room,other=other,point=pos,normal=n,hp=9,sprite=sprite};
            props.Add(p);return p;
        }
        void SetupProps()
        {
            props.Clear();
            MakeCrate(here,player+new Vector2(4,3));
            MakeCrate(here,player+new Vector2(5,3));
            Decorate();
            foreach(var a in floor.Rooms){
                if(a!=floor.Start)MakeCrate(a,Center(a)+new Vector2(-a.Rx+2,2));
                foreach(var b in floor.Rooms){
                    if((a.X>=b.X && a.Y>=b.Y)||!floor.CanBreach(a,b))continue;
                    var left=MarkWall(a,b);var right=MarkWall(b,a);
                    left.twin=right;right.twin=left;
                }
            }
            SetNearby();
        }
        void StrikeProp(Prop p,int power)
        {
            if(p.hp<=0)return;
            p.hp-=power;
            if(p.Wall)p.twin.hp=p.hp;
            if(p.hp>0){
                p.sprite.color=new Color(1,.54f,.24f);
                if(p.Wall)p.twin.sprite.color=p.sprite.color;
                Fx("Mira/steel_hit_spark",p.Target,1.75f);return;
            }
            Destroy(p.sprite.gameObject);
            if(!p.Wall){
                coins+=Has(24)?3:1;Fx("Mira/steel_crit_burst",p.point,2.1f);return;
            }
            Destroy(p.twin.sprite.gameObject);
            if(!floor.Breach(p.room,p.other))return;
            art.PaintPassage(world.sprite.texture,floor,p.room,p.other);
            flowTarget=-1;
            if(Fighting) Seal(p.other);
            shake=.18f;
            Fx("Mira/ember_impact_ring",p.point,4f);
            Say(Fighting?"通道已打通  ·  清场后解除封锁":"捷径已打通  ·  地图已更新");
        }
        void Smash(Vector2 from,Vector2 dir,float range,float arc,int power)
        {
            foreach(var p in nearby){
                if(p.hp<=0)continue;
                Vector2 v=p.Target-from;
                if(v.magnitude<=range+.35f && (arc<=-1 || Vector2.Dot(v.normalized,dir)>=arc)
                   && Visible(p.Target) && (!Thrust||struckProps.Add(p))) StrikeProp(p,Mathf.Max(3,power));
            }
        }
        bool HitProp(Vector2 pos,int damage)
        {
            foreach(var p in nearby){
                if(p.hp<=0)continue;
                var v=pos-p.Target;
                if(p.Wall?Mathf.Abs(Vector2.Dot(v,p.normal))<.4f && v.sqrMagnitude<2.25f:v.sqrMagnitude<.41f){
                    StrikeProp(p,Mathf.Max(3,damage));return true;
                }
            }
            return false;
        }
        void BlastProps(Vector2 from,float radius,int damage)
        {
            foreach(var p in nearby)
                if(p.hp>0 && (p.Target-from).sqrMagnitude<radius*radius && Visible(p.Target))StrikeProp(p,Mathf.Max(3,damage));
        }
        string CrackHint()
        {
            foreach(var p in nearby)
                if(p.hp>0&&p.Wall&&(p.Target-player).sqrMagnitude<10)
                    return "攻击橙色裂墙开辟捷径   ·   "+p.hp+" / 9";
            return "";
        }
    }
}
