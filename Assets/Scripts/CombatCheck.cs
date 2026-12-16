#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using System.IO;
namespace EmberMine
{
    public sealed partial class MineRun
    {
        [UnityEditor.MenuItem("Ember Mine/Run combat checks %&#k")]
        static void BeginTest()
        {
            if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
            UnityEditor.SessionState.SetBool("EmberMineCheck",true);
            UnityEditor.EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InspectPlay()
        {
            if(!UnityEditor.SessionState.GetBool("EmberMineCheck",false)) return;
            UnityEditor.SessionState.SetBool("EmberMineCheck",false);
            UnityEditor.EditorApplication.delayCall+=()=>{
                var runner=Object.FindFirstObjectByType<MineRun>();
                if(runner) runner.StartCoroutine(runner.Exercise());
                else Debug.LogError("[EmberMine] No runner");
            };
        }
        void Capture(string file)
        {
            int w=Screen.width,h=Screen.height;
            if(w<12 || h<12) return;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            var data=tex.GetPixels32();
            Destroy(tex);
            string folder=Path.Combine(Application.dataPath,"../Temp/MineChecks");
            Directory.CreateDirectory(folder);
            using(var bw=new BinaryWriter(File.Create(Path.Combine(folder,file+".bmp"))))
            {
                bw.Write((ushort)0x4d42); bw.Write(54+w*h*4);bw.Write(0);bw.Write(54);bw.Write(40);bw.Write(w);bw.Write(h);
                bw.Write((ushort)1);bw.Write((ushort)32);bw.Write(0);bw.Write(w*h*4);
                for(int k=0;k<4;k++)bw.Write(0);
                foreach(var q in data){bw.Write(q.b);bw.Write(q.g);bw.Write(q.r);bw.Write((byte)255);}
            }
        }
        void Check(bool condition,string message)
        {
            if(!condition)throw new System.InvalidOperationException("[V4] check failed "+Code(stage)+" / "+message);
        }
        void Warp(FloorPlan.Room room,int distance=0)
        {
            player=Center(room)+Vector2.left*distance;
            hero.transform.position=player;
            cameraFocus=Center(room);Enter(room);Follow();
        }
        void DefeatGroup()
        {
            while(mobs.Count>0) Hurt(0,1000,"Kitchen/hit_spark",0);
            Check(gates.Count==0&&!choosing,"no per-room upgrade");
        }
        void TestCut()
        {
            NewRun(1998);aim=Vector2.right;
            Fire(player+Vector2.right*2,Vector2.left,true);
            Fire(player+Vector2.left*2,Vector2.right,true);
            Fire(player+Vector2.right,Vector2.right,false);
            Fire(player+Vector2.right*2.8f,Vector2.left,true);
            Attack();
            Check(shots[0].life<=0 && shots[1].life>0 && shots[2].life>0 && shots[3].life>0,"sword arc, friendly and range");
            TickShots(.04f);
            Check(shots.Count==2 && health==6,"incoming bullet during active frames");
            parryTime=0;
            Fire(player+Vector2.right*.61f,Vector2.left,true);
            TickShots(.04f);
            Check(health==5,"recovery is vulnerable");
            NewRun(1998);aim=Vector2.right;Attack();inventory[1]=Item.Wand;Equip(1);
            Fire(player+Vector2.right*.59f,Vector2.left,true);TickShots(.04f);
            Check(health==5,"switch cancels parry");
            foreach(Item held in new[]{Item.Axe,Item.Moon,Item.Frost,Item.Reaper}){
                NewRun(1998);aim=Vector2.right;inventory[0]=held;Equip(0);
                Fire(player+Vector2.right*2,Vector2.left,true);
                Fire(player+Vector2.left*2,Vector2.right,true);
                Attack();
                Check(shots[0].life<=0 && (shots[1].life<=0)==(held==Item.Reaper),"all melee arcs");
            }
            NewRun(1998);stage=2;LoadStage();Warp(floor.EndRoom,6);
            aim=Vector2.right;perks[Mirror]=1;
            Fire(player+Vector2.right*2,Vector2.left,true);
            int hp=mobs[0].hp;
            Attack();
            Check(!shots[0].enemy && shots[0].velocity.x>0 && shots[0].life>0,"deflection");
            for(int n=0;n<6;n++)TickShots(.04f);
            Check(mobs[0].hp==hp-5 && health==6 && shots.Count==0,"reflected damage once");
            NewRun(1998);Warp(floor.Rooms.Find(r=>r.Kind==RoomKind.Elite),6);
            aim=Vector2.right;
            foreach(var m in mobs)m.hp=100;
            inventory[0]=Item.Dusk;Equip(0);Attack();
            for(int n=0;n<10;n++)TickShots(.04f);
            Check(shots.Count==0 && mobs[1].hp==96 && mobs[0].hp==96,"pierce two distinct targets");
            inventory[0]=Item.StormRod;Equip(0);Attack();
            for(int n=0;n<6;n++)TickShots(.04f);
            Check(mobs[1].hp==91,"lightning");
            Debug.Log("[V4] Parry, return, cooldown, switching, piercing, lightning OK");
        }
        IEnumerator Exercise()
        {
            yield return null;
            Debug.Log("[V4] QA start");TestCut();
            NewRun(1998);
            Check(Equipped==Item.Sword && inventory[1]==Item.None && inventory[2]==Item.None,"initial inventory");
            Equip(2);Check(slot==0,"empty slot");
            yield return null;yield return new WaitForEndOfFrame();Capture("start4");
            previewMap=true;yield return null;yield return new WaitForEndOfFrame();Capture("map4");previewMap=false;
            Warp(floor.Rooms.Find(r=>r.Kind==RoomKind.Elite),3);
            grace=100;
            foreach(var entry in book)
            {
                inventory[0]=entry.Key;Equip(0);swing=supportDelay=beamTick=0;
                aim=Vector2.right;
                Check(blade.sprite && blade.sprite.rect.width>0,"icon");
                if(Hand.kind==Kind.Beam)
                {
                    int before=mobs[0].hp;
                    UseWeapon(true,true,.016f);
                    Check(beamLines[0,0].enabled && mobs[0].hp<before,"beam contact");
                    yield return new WaitForEndOfFrame(); Capture("beam4");
                    UseWeapon(false,false,.016f); Check(!beamLines[0,0].enabled,"release");
                    mobs[0].hp=999;
                }
                else
                {
                    int n=shots.Count;
                    Attack();
                    if(entry.Key==Item.Moon||Hand.kind==Kind.Volley)Check(shots.Count>n,"projectiles");
                    if(Hand.kind==Kind.Familiar){TickPet(.02f);Check(familiar && shots.Count>n,"pet");}
                    if(entry.Key==Item.Fury) Check(fury>0,"speed buff");
                    if(entry.Key==Item.Ward) Check(shields==2,"ward");
                }
                foreach(var m in mobs)m.hp=m.max=999;
            }
            Check(book.Count==15,"weapons");
            Debug.Log("[V4] 15 weapon actions OK");
            NewRun(20261216);
            int shops=0,ambushes=0,bossCount=0,choices=0;
            for(int i=0;i<9;i++)
            {
                Check(stage==i && here==floor.Start && !choosing && !complete,"advance");
                Warp(floor.Rooms.Find(r=>r.Kind==RoomKind.Battle),4);
                DefeatGroup();
                Check(!unlocked,"battle cannot exit");
                Warp(floor.Rooms.Find(r=>r.Kind==RoomKind.Elite),4);
                DefeatGroup();
                Warp(floor.Treasure);
                Interact();
                Check(panel==Panel.Chest && chestItems[0]!=chestItems[1],"chest");
                if(i==0){yield return new WaitForEndOfFrame();Capture("chest4");}
                SelectItem(0);
                if(pending>=0)
                {
                    if(i==1){yield return new WaitForEndOfFrame();Capture("swap4");}
                    ConfirmItem(1);
                }
                Check(looted&&inventory[1]!=Item.None,"loot");
                Interact();Check(panel==Panel.None,"one use");
                Warp(floor.Encounter);
                if(floor.IsShop)
                {
                    shops++;Interact();
                    Check(panel==Panel.Shop && mobs.Count==0,"shop");
                    if(shops==1){yield return new WaitForEndOfFrame();Capture("shop4");}
                    int saved=coins;coins=0;SelectItem(0);Check(pending==-1&&coins==0,"cannot overspend");
                    coins=saved;
                    int price=Price(0);
                    SelectItem(0);
                    if(pending>=0) {Check(coins==saved,"reserve");ConfirmItem(2);}
                    Check(coins==saved-price && stock[0]==Item.None,"payment");
                    health=3;Interact();SelectItem(2);Check(health==6&&boughtHeal,"potion");ClosePanel();
                }
                else
                {
                    ambushes++;Check(mobs.Count>0 && gates.Count>0,"ambush");
                    Interact();Check(panel==Panel.None,"locked");
                    DefeatGroup(); Interact();Check(panel==Panel.Spoils,"reward");
                    SelectItem(0);if(pending>=0)ConfirmItem(2);
                }
                Check(inventory[2]!=Item.None,"third slot");
                Warp(floor.EndRoom,7);
                Check(mobs[0].boss==(i%3==2),"boss cadence");
                if(floor.HasBoss)
                {
                    bossCount++;
                    Check(mobs[0].body.transform.localScale.x>=2.1f,"boss size");
                    grace=10; mobs[0].cast=.4f;
                    yield return new WaitForSeconds(.78f);
                    Check(shots.Exists(s=>s.enemy),"boss pattern");
                    yield return new WaitForEndOfFrame();Capture("boss4_"+i);
                }
                DefeatGroup();Check(unlocked && complete==(i==8),"end");
                if(i==8)break;
                player=Center(here);Interact();
                Check(choosing&&offers[0]!=offers[1]&&offers[1]!=offers[2]&&offers[0]!=offers[2],"unique choices");
                if(i==0){Check(System.Array.IndexOf(offers,Mirror)>=0,"mirror offer");yield return null;yield return new WaitForEndOfFrame();Capture("perk4");}
                else Check(System.Array.IndexOf(offers,Mirror)<0,"mirror not repeated");
                int pick=i==0?System.Array.IndexOf(offers,Mirror):0;
                int balance=coins,chosen=offers[pick],prev=perks[chosen];
                var gearBefore=(Item[])inventory.Clone();
                Pick(pick);choices++;
                Check(coins==balance && perks[chosen]==prev+1,"carry");
                for(int k=0;k<3;k++)Check(gearBefore[k]==inventory[k],"inventory persistence");
                yield return null;
            }
            Check(choices==8&&shops>=3&&ambushes>=3&&bossCount==3&&complete,"summary");
            yield return new WaitForEndOfFrame();Capture("won4");
            NewRun(20261216);
            Check(stage==0&&!complete&&health==6&&coins==0&&inventory[1]==Item.None&&inventory[2]==Item.None&&System.Array.TrueForAll(perks,v=>v==0),"reset");
            stage=2;LoadStage();Warp(floor.EndRoom,6);
            inventory[0]=Item.Reaper;Equip(0);perks[Mirror]=1;
            aim=Vector2.right;grace=10;
            for(int j=-3;j<=3;j++)Fire(player+new Vector2(2.15f+.12f*Mathf.Abs(j),j*.78f),new Vector2(-1,-j*.13f).normalized,true);
            for(int j=-2;j<=2;j++)Fire(player+new Vector2(5,j*1.5f),Vector2.left,true);
            Attack();yield return new WaitForSeconds(.095f);yield return new WaitForEndOfFrame();Capture("reflect4");
            Debug.Log($"[V4] QA PASS / 9 stages / {bossCount} bosses / {shops} shops / {ambushes} ambushes / {choices} perks");
            UnityEditor.EditorApplication.isPlaying=false;
        }
    }
}
#endif
