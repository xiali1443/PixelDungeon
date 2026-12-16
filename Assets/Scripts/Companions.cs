using UnityEngine;
using System.Collections.Generic;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        Item charm;
        float charmTime,repairTime;
        bool bootFlight;
        readonly List<SpriteRenderer> halo=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> satellites=new List<SpriteRenderer>();
        Vector2 station;
        float BulletTempo=>charm==Item.Sand?.4f:charm==Item.Eclipse?0:1;
        string ActiveCharm=>charm==Item.Halo?"星环 ×"+halo.Count:charm==Item.None?"":
            (charm==Item.Sand?"迟滞 ":charm==Item.Boots?"裂地 ":"时隙 ")+Mathf.CeilToInt(charmTime)+"s";

        void ClearHalo(){
            foreach(var node in halo)if(node)Destroy(node.gameObject);
            halo.Clear();
        }
        bool ActivateCharm(){
            if(Equipped!=Item.Sand&&Equipped!=Item.Eclipse&&Equipped!=Item.Halo&&Equipped!=Item.Boots)return false;
            ClearHalo();charm=Equipped;charmTime=6;
            if(charm==Item.Halo){
                for(int i=0;i<3;i++)halo.Add(Draw("Ward star",art.Strip("Mira/spark_orb")[2],player,7,1.35f));
                Fx("Mira/radiant_aegis",player,3.4f);
            }else if(charm==Item.Boots){
                ready=0;Fx("Mira/ember_forge_wheel",player,3.2f);
            }else if(charm==Item.Sand)Fx("Mira/frost_nova",player,5);
            else{fury=charmTime=5;Fx("Mira/void_eye",player,5.5f);}
            return true;
        }
        void TickCharm(float dt){
            if(charm==Item.None)return;
            if(charm==Item.Halo){
                for(int i=0;i<halo.Count;i++){
                    var star=halo[i];
                    star.sprite=art.Strip("Mira/spark_orb")[(int)(clock*14)%6];
                    star.transform.position=player+Turn(Vector2.right,clock*138+i*360f/halo.Count)*1.52f;
                }
                return;
            }
            if((charmTime-=dt)>0)return;
            if(charm==Item.Eclipse){
                foreach(var s in shots)if(s.enemy&&s.life>0){
                    s.life=0;Fx("Magic/spark",s.body.transform.position,1.3f);
                }
                Fx("Mira/void_collapse",player,4);
            }
            charm=Item.None;
        }
        bool Intercept(Shot s,Vector2 p){
            if(halo.Count==0||Vector2.Distance(player,p)>1.55f||!Visible(p))return false;
            s.life=0;
            int last=halo.Count-1;
            Destroy(halo[last].gameObject);halo.RemoveAt(last);
            if(halo.Count==0)charm=Item.None;
            Fx("Mira/radiant_aegis",p,1.85f);Sound(3,.32f);
            return true;
        }
        void TickBoots(){
            if(!bootFlight&&dash>0&&charm==Item.Boots){
                ready=Mathf.Min(ready,.41f);bootFlight=true;
                Burst(player,2.2f,6+Act,"Mira/ember_impact_ring");
            }else if(bootFlight&&dash<=0){
                bootFlight=false;Burst(player,2.6f,8+Act,"Mira/ember_impact_ring");
            }
        }

        void RemoveSatellites(){
            if(satellites.Count>0)familiar=null;
            foreach(var star in satellites)if(star)Destroy(star.gameObject);
            satellites.Clear();
        }
        bool DeployCompanion(){
            repairTime=5;
            if(pet==Item.Mender)return false;
            if(pet==Item.Orbit||pet==Item.Legion){
                int n=Has(17)?4:2;
                for(int i=0;i<n;i++){
                    var bladelet=Draw("Star blade",Hand.icon,player,7,1.04f);
                    if(pet==Item.Legion)bladelet.sprite=book[Item.Orbit].icon;
                    Child(bladelet,glow,Vector2.zero,2.1f,pet==Item.Legion?new Color(.68f,.32f,1,.56f):new Color(1,.62f,.2f,.5f),5);
                    satellites.Add(bladelet);
                }
                familiar=satellites[0];
            }else if(pet==Item.Turret){
                station=Ground(aim,2.6f);
                familiar=Draw("Turret",Hand.icon,station,5,1.1f);
                Child(familiar,art.Strip("Mira/arcane_keystone")[4],Vector2.zero,1.75f,Color.white,3);
                if(Has(17))secondPet=Draw("Twin turret",Hand.icon,Ground(-aim,2.6f),5,1.1f);
            }else if(pet==Item.Bomber){
                familiarFrames=Cycle("imp_idle");
                familiar=Draw("Blaster",familiarFrames[0],player,6,.92f);
                familiar.color=new Color(1,.58f,.46f);
                if(Has(17))secondPet=Draw("Twin blaster",familiarFrames[0],player,6,.92f);
            }else return false;
            Fx("Mira/arcane_keystone",player,3.2f);return true;
        }
        void ShootFrom(SpriteRenderer unit,Vector2 from,bool turret){
            var target=ClosestTarget(from,14);
            if(target==null)return;
            Vector2 dir=((Vector2)target.body.transform.position-from).normalized;
            if(turret)unit.transform.rotation=Quaternion.Euler(0,0,Angle(dir)-45);
            Fire(from,dir,false,petPower,turret?0:8,true);
            var shot=shots[shots.Count-1];
            if(turret)shot.passes++;else shot.seeking=true;
        }
        void ChaseBlast(SpriteRenderer unit,float dt,bool pulse){
            Vector2 p=unit.transform.position;
            if((p-player).sqrMagnitude>144||!Clear(p,.18f,Fighting))p=player;
            var target=ClosestTarget(p,12);
            Vector2 dest=target==null?player:(Vector2)target.body.transform.position;
            unit.flipX=p.x>dest.x;
            p=Move(p,Vector2.ClampMagnitude(dest-p,dt*9),.18f,Fighting);
            unit.transform.position=p;
            unit.sprite=familiarFrames[(int)(clock*9)%4];
            if(target!=null&&pulse&&(p-dest).sqrMagnitude<4.4f)
                Burst(p,2.35f,petPower,"Mira/fire_burst",null,.05f);
        }
        bool TickCompanion(float dt){
            if(pet==Item.Mender){
                if((repairTime-=dt)<=0){
                    repairTime=5;
                    if(armor<MaxArmor){armor++;Fx("Mira/radiant_aegis",player,2.2f);}
                }
                return false;
            }
            if(pet!=Item.Orbit&&pet!=Item.Legion&&pet!=Item.Turret&&pet!=Item.Bomber)return false;
            bool pulse=petShot<=0;
            if(pulse)petShot=book[pet].delay/(SpeedFactor*(Has(18)?1.4f:1));
            if(pet==Item.Turret){
                familiar.transform.position=station;
                if(pulse)ShootFrom(familiar,station,true);
                if(secondPet){
                    var other=(Vector2)secondPet.transform.position;
                    if((other-station).sqrMagnitude>36||!Clear(other,.12f,Fighting))secondPet.transform.position=player;
                    if(pulse)ShootFrom(secondPet,secondPet.transform.position,true);
                }
                return true;
            }
            if(pet==Item.Bomber){
                ChaseBlast(familiar,dt,pulse);if(secondPet)ChaseBlast(secondPet,dt,pulse);
                return true;
            }
            for(int j=0;j<satellites.Count;j++){
                var unit=satellites[j];float angle=clock*207+j*360f/satellites.Count;
                Vector2 p=Ground(Turn(Vector2.right,angle),2.25f);
                unit.transform.position=p;unit.transform.rotation=Quaternion.Euler(0,0,angle*2);
                if(!pulse)continue;
                if(pet==Item.Legion)ShootFrom(unit,p,false);
                for(int k=mobs.Count-1;k>=0;k--){
                    var m=mobs[k];Vector2 target=m.body.transform.position;
                    if(Vector2.Distance(target,p)<(m.boss?2.45f:1.48f)&&OpenLine(p,target))
                        Hurt(k,petPower,"Mira/steel_hit_spark",.09f);
                }
            }
            return true;
        }
    }
}
