#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        void TestSources(){
            NewRun(1998);
            Check((int)Item.Covenant==40 && (int)FirstNew==41 && book.Count==62,"item IDs");
            FilterBook(1);Check(catalogue.Count==22&&Pages==3,"new catalogue");
            int total=0;
            for(int i=2;i<=6;i++){
                FilterBook(i);total+=catalogue.Count;
                foreach(var item in catalogue)Check((int)book[item].kind==i-2,"category");
            }
            Check(total==book.Count,"catalogue coverage");
            FilterBook(7);Check(catalogue.Count==9&&Pages==2,"mythic pages");
            foreach(var item in catalogue)Check(book[item].grade==5,"mythic filter");
            FilterBook(0);
            Check(Evolve(Item.Pike)==Item.Tempest&&Evolve(Item.Focus)==Item.Conduit&&
                Evolve(Item.IceBow)==Item.Starfall&&Evolve(Item.Mender)==Item.Legion&&
                Evolve(Item.Boots)==Item.Eclipse&&Evolve(Item.Shard)==Item.Comet,"evolution paths");
            var rolled=new HashSet<Item>();
            var savedFloor=floor;
            for(int seed=1;seed<=180;seed++){
                floor=new FloorPlan(seed,seed%9);PlanLoot();
                foreach(var pair in new[]{chestItems,stock,spoils}){
                    Check(book[pair[0]].kind!=Kind.Support&&book[pair[0]].kind!=book[pair[1]].kind,"reward diversity");
                    foreach(var w in pair){
                        Check(book[w].grade!=5&&w!=Item.Sword,"drop pool exclusion");rolled.Add(w);
                    }
                }
            }
            floor=savedFloor;
            Check(rolled.Count==52,"all regular weapons obtainable "+rolled.Count);
            inventory[0]=Item.IceBow;inventory[1]=Item.Conduit;inventory[2]=Item.Eclipse;
            Equip(2);SaveEntry();NewRun(1919);
            Check(Restore()&&inventory[0]==Item.IceBow&&inventory[1]==Item.Conduit&&Equipped==Item.Eclipse,"high-ID checkpoint");
            Check(!book.ContainsKey((Item)42)&&!book.ContainsKey((Item)51)&&
                (int)Item.Quake==43&&(int)Item.Axis==52&&(int)Item.Eclipse==64,"stable IDs");
            var legacy=record.Split(',');
            legacy[6]="1";legacy[9]="42";legacy[10]="51";legacy[12]="1";legacy[13]="2";
            record=string.Join(",",legacy);
            Check(Restore()&&inventory[0]==Item.Pike&&Equipped==Item.Focus&&inventory[2]==Item.Eclipse
                &&upgrade[0]==1&&upgrade[1]==2,"retired slots");
            var previous=journal;
            var history=new Journal();
            history.runs.Add(new Result{loadout=new[]{42,51,64}});
            ReadJournal(JsonUtility.ToJson(history));
            Check(journal.runs.Count==1&&string.Join(",",journal.runs[0].loadout)=="0,0,64","legacy journal");
            journal=previous;
            Debug.Log("[V13] IDs, restore, filters, 180 loot seeds / 52 non-starter drops, 9 mythics OK");
        }

        void TestTechniques(){
            var failures=new List<string>();
            void Verify(bool success,string message){if(!success)failures.Add(message);}
            void Prepare(Item w,int layout=1){
                practiceItem=w;formation=layout;InitTargets();aim=Vector2.right;
            }
            void Step(int frames){
                for(int j=0;j<frames;j++){clock+=.02f;TickExpansion(.02f);TickShots(.02f);}
            }
            Prepare(Item.Disc);Attack();Step(67);
            Verify(practiceCount==4&&shots.Count==0,"disc outward and home "+practiceCount);
            Prepare(Item.Tempest);Attack();Verify(shots.Count==3,"three discs");
            Prepare(Item.Quake);Attack();Step(26);Verify(practiceDamage==17,"quake double");
            Prepare(Item.Pike);Attack();Verify(practiceDamage==14,"pike tip");
            Prepare(Item.Shard);Attack();Step(10);Verify(shots.Count==3&&practiceCount==1,"split");
            Prepare(Item.Skip);Attack();Step(34);Verify(practiceCount==3,"jump unique");
            Prepare(Item.Mine);Attack();Step(14);Verify(pendingCasts.Count==1&&practiceCount==0,"fuse placed");
            Step(16);Verify(practiceCount>0&&pendingCasts.Count==0,"proximity burst");
            Prepare(Item.StormBow);Attack(1);Step(22);Verify(practiceCount>=4,"bow lightning splash");
            Prepare(Item.Echo);Attack(.1f);Verify(pendingCasts.Count==0&&shots.Count==1,"short draw");
            Prepare(Item.Echo);Attack(1);Equip(1);Step(32);Verify(practiceCount==9,"echo retains volleys");
            Prepare(Item.Starfall);Attack(1);Step(16);
            Verify(pendingCasts.Count==3,"starfall marks");Step(27);Verify(practiceDamage==93,"delayed starfall "+practiceDamage);
            Prepare(Item.Focus);UseWeapon(true,true,.2f);int cold=bestHit;
            UseWeapon(true,false,1.6f);Verify(bestHit==cold+3,"focus heats");UseWeapon(false,false,.01f);Verify(Heat==0,"heat reset");
            Prepare(Item.Axis);mobs[2].body.transform.position=player-Vector2.right*1.8f;
            UseWeapon(true,true,.02f);Verify(practiceCount==3,"reverse beam");
            Prepare(Item.Conduit);mobs[2].body.transform.position+=Vector3.up*1.7f;
            UseWeapon(true,true,.02f);Verify(practiceCount==4,"lateral chain lightning");
            Prepare(Item.Turret);Attack();Vector2 at=station;player+=Vector2.up;TickPet(.01f);
            Verify((Vector2)familiar.transform.position==at&&shots.Count==1,"anchored turret");
            Prepare(Item.Orbit);Attack();TickPet(.02f);Verify(practiceCount>0&&satellites.Count==2,"orbital contact");
            Prepare(Item.Bomber);Attack();for(int i=0;i<55;i++)TickPet(.02f);
            Verify(practiceCount>0,"chasing blast");
            Prepare(Item.Mender);Attack();TickPet(5.1f);Verify(armor==2&&shots.Count>0,"repair");
            Prepare(Item.Legion);Attack();TickPet(.01f);Verify(shots.Count==2&&satellites.Count==2,"legion");
            Prepare(Item.Sand);Attack();Equip(1);Verify(BulletTempo==.4f,"slow after swap");
            Prepare(Item.Boots);Attack();dash=.14f;ready=.85f;TickBoots();
            player+=Vector2.right*3;dash=0;TickBoots();Verify(ready<.42f&&practiceCount>0,"boot impacts");
            Prepare(Item.Halo);Attack();
            for(int j=0;j<3;j++)Fire(player+aim,Vector2.left,true);
            TickShots(.01f);Verify(halo.Count==0&&shots.Count==0,"three wards");
            Prepare(Item.Eclipse);Attack();Fire(player+aim*3,Vector2.left,true);
            at=shots[0].body.transform.position;Step(15);
            Verify((Vector2)shots[0].body.transform.position==at&&fury>0,"standstill");
            Step(240);Verify(shots.Count==0&&charm==Item.None,"release");
            Prepare(Item.Orbit);perks[17]=1;Attack();TickPet(.02f);Verify(satellites.Count==4,"twin orbit");
            TickPet(15);Verify(!familiar&&satellites.Count==0,"orbital expiry");perks[17]=0;
            Prepare(Item.Sand);Attack();Fire(player+aim*3,Vector2.left,true);
            at=shots[0].body.transform.position;Step(5);
            Verify(Mathf.Abs(at.x-shots[0].body.transform.position.x-.224f)<.003f,"bullet motion");
            Prepare(Item.Disc);Verify(halo.Count+pendingCasts.Count+satellites.Count==0,"reset");
            Check(failures.Count==0,string.Join(", ",failures));
            Debug.Log("[V13] all 22 new mechanics OK");
        }

        IEnumerator Showcase(MineRun a){
            foreach(var w in new[]{Item.Tempest,Item.Conduit,Item.Starfall,Item.Legion}){
                a.practiceItem=w;a.formation=1;a.InitTargets();
                yield return null;
                a.aim=Vector2.right;a.hero.flipX=a.scarf.flipX=false;a.scarf.transform.position=a.player+new Vector2(-.85f,.14f);
                if(w==Item.Conduit||w==Item.Tempest){
                    a.mobs[1].body.transform.position+=Vector3.up*1.8f;
                    a.mobs[2].body.transform.position-=Vector3.up*1.6f;
                }
                if(w==Item.Conduit)a.UseWeapon(true,true,.02f);
                else if(w==Item.Legion){
                    a.Attack();a.TickPet(.016f);
                    a.Equip(2);a.UseWeapon(true,true,.02f);
                }else{
                    a.UseWeapon(true,true,1);a.UseWeapon(false,false,.016f);
                }
                int steps=w==Item.Starfall?15:w==Item.Tempest?24:w==Item.Legion?7:0;
                for(int j=0;j<steps;j++){a.TickExpansion(.02f);a.TickShots(.02f);}
                yield return new WaitForEndOfFrame();Capture(w.ToString()+"13");
            }
        }
    }
}
#endif
