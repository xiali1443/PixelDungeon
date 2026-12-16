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
            testing=UnityEditor.SessionState.GetBool("EmberMineCheck",false);
            if(!testing)return;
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
            if(!condition)throw new System.InvalidOperationException("[V8] check failed "+Code(stage)+" / "+message);
        }
        void Warp(FloorPlan.Room room,int distance=0)
        {
            player=Center(room)+Vector2.left*distance;
            hero.transform.position=player;
            cameraFocus=Center(room);Enter(room);Follow();
        }
        void DefeatGroup()
        {
            Check(mobs.Count==WaveSize,"first wave size");
            while(mobs.Count>0)Hurt(0,1000,"Kitchen/hit_spark",0);
            if(here.Kind!=RoomKind.Boss){
                Check(wave==2 && gates.Count>0 && Fighting && !unlocked,"intermission stays locked");
                TickRoom(1.2f);
                Check(mobs.Count==WaveSize && wave==2,"second wave size");
                while(mobs.Count>0)Hurt(0,1000,"Kitchen/hit_spark",0);
            }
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
            Check(health==6&&armor==2,"recovery is vulnerable");
            NewRun(1998);aim=Vector2.right;Attack();inventory[1]=Item.Wand;Equip(1);
            Fire(player+Vector2.right*.59f,Vector2.left,true);TickShots(.04f);
            Check(health==6&&armor==2,"switch cancels parry");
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
            ArrangeTargets();
            inventory[0]=Item.Dusk;Equip(0);Attack();
            for(int n=0;n<10;n++)TickShots(.04f);
            Check(shots.Count==0 && mobs[1].hp==94 && mobs[0].hp==94,"pierce two distinct targets");
            inventory[0]=Item.StormRod;Equip(0);Attack();
            for(int n=0;n<6;n++)TickShots(.04f);
            Check(mobs[1].hp==87,"lightning");
            Debug.Log("[V8] Parry, return, cooldown, switching, piercing, lightning OK");
        }
        void ArrangeTargets()
        {
            for(int i=0;i<mobs.Count;i++){
                mobs[i].hp=mobs[i].max=100;
                mobs[i].body.transform.position=Center(here)+(i==0?Vector2.zero:i==1?Vector2.left*3:Vector2.up*3);
            }
        }
        void TestNewRules()
        {
            NewRun(1998);DamagePlayer();TickRoom(3.9f);
            Check(armor==2&&health==6,"armor delay");
            grace=0;DamagePlayer();TickRoom(.25f);Check(armor==1,"timer reset");
            TickRoom(3.8f);Check(armor==2,"first repair");TickRoom(1.26f);Check(armor==3,"full armor");
            for(int n=0;n<4;n++){grace=0;DamagePlayer();}
            Check(health==5&&armor==0,"armor before hp");
            TickRoom(4.1f);Check(health==5&&armor==1,"hp does not regenerate");
            NewRun(1998);var crate=nearby.Find(p=>!p.Wall);
            player=crate.point-Vector2.down*1.5f;aim=Vector2.down;
            Attack();int broken=nearby.FindAll(p=>!p.Wall && p.hp<=0).Count;
            Check(crate.hp<=0&&broken>=1&&coins==broken,"crate break");
            Attack();Check(coins==broken,"no duplicate");
            var wall=props.Find(p=>p.Wall && p.room.Kind==RoomKind.Battle);
            if(wall==null)wall=props.Find(p=>p.Wall);
            Warp(wall.room);player=wall.point-wall.normal*2;aim=wall.normal;
            bool locked=Fighting;int sealedBefore=gates.Count;
            Attack();Attack();Check(wall.hp==1&&!wall.room.Links.Contains(wall.other),"wall damage");
            Attack();Check(wall.room.Links.Contains(wall.other)&&wall.twin.hp<=0,"new corridor");
            Check(!locked||gates.Count==sealedBefore+3,"new exit locks");
            Check(Clear(wall.point,.32f,false)&&(!locked||!Clear(wall.point,.32f,true)),"updated collision");
            foreach(var w in new[]{Item.Frost,Item.Spear}){
                NewRun(1998);Warp(floor.Rooms.Find(r=>r.Kind==RoomKind.Elite),6);ArrangeTargets();
                var origin=player;aim=Vector2.right;inventory[0]=w;Equip(0);Attack();
                for(int j=0;j<10;j++)StepLunge(.02f);
                Check(Mathf.Abs((player-origin).magnitude-(w==Item.Frost?1.65f:3f))<.01f,"lunge displacement");
                Check(mobs[1].hp==100-Hand.damage,"once per thrust");
                player=Center(here)+Vector2.up*(here.Ry-.1f);aim=Vector2.up;Attack();
                for(int j=0;j<10;j++)StepLunge(.02f);
                Check(Inside(player,.32f),"lunge cannot cross seal");
            }
            Debug.Log("[V8] Armor, boxes, shortcuts, thrust travel and single hit OK");
        }
        void FindSite(RoomKind kind){
            if(!floor.Rooms.Exists(r=>r.Kind==kind)){
                int value=1;
                while(!new FloorPlan(value,0).Rooms.Exists(r=>r.Kind==kind))value++;
                stage=0;runSeed=value;LoadStage();
            }
            if(kind!=RoomKind.Secret)Warp(floor.Rooms.Find(r=>r.Kind==kind));
        }
        void TestBows(){
            foreach(var w in new[]{Item.IceBow,Item.Needle,Item.Triple}){
                NewRun(1998);inventory[1]=w;Equip(1);aim=Vector2.right;
                foreach(var direction in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down,new Vector2(1,1).normalized}){
                    aim=direction;
                    foreach(bool held in new[]{false,true}){
                        UseWeapon(held,held,.05f);
                        Vector2 axis=Vector2.right;
                        Vector2 forward=blade.transform.rotation*axis;
                        Check(Vector2.Dot(aim,forward)>.999f,"upright bow faces aim");
                        Check(nockedArrow.enabled==held,"nocked sprite");
                        if(nockedArrow.enabled)Check(Vector2.Dot(aim,nockedArrow.transform.up)>.999f,"arrow faces aim");
                        CancelBow();
                    }
                }
                aim=Vector2.right;
                UseWeapon(true,true,.05f);UseWeapon(false,false,.01f);
                int low=shots[0].damage;float speed=shots[0].velocity.magnitude;
                Check(low>0&&shots[0].passes==1&&shots.Count==Hand.hits,"tap pierces");
                NewRun(1998);inventory[1]=w;Equip(1);
                UseWeapon(true,true,.12f);Equip(0);UseWeapon(false,false,.02f);
                Check(!drawing&&shots.Count==0,"switch cancels draw");
                Equip(1);aim=Vector2.right;
                Warp(floor.Rooms.Find(r=>r.Kind==RoomKind.Elite),6);
                ArrangeTargets();
                UseWeapon(true,true,.1f);UseWeapon(true,false,1.1f);
                Check(bowCharge==1&&shots.Count==0,"full draw waits for release");
                UseWeapon(false,false,.01f);UseWeapon(false,false,.01f);
                Check(shots.Count==Hand.hits&&shots[0].damage>low&&shots[0].velocity.magnitude>speed&&shots[0].passes==(w==Item.Needle?4:w==Item.IceBow?3:2),"full draw");
                for(int i=0;i<9;i++)TickShots(.03f);
                Check(mobs[0].hp==100-Hand.hits*Hand.damage&&mobs[1].hp==mobs[0].hp,"arrows pierce two distinct enemies exactly once");
                if(w==Item.IceBow)Check(mobs[0].slow>0,"frost retained");
            }
            NewRun(1998);perks[4]=perks[11]=1;inventory[0]=Item.Needle;Equip(0);
            UseWeapon(true,true,1);UseWeapon(false,false,.01f);
            Check(shots.Count==3&&shots[0].passes==5,"split and pierce perks");
            Debug.Log("[V8] Bow direction, tap, full charge, release, switching, pierce and perks OK");
        }
        void TestExpansion(){
            NewRun(1998);
            for(int i=0;i<40;i++)Check(PerkIcon(i)!=null,"perk icons");
            coins=200;
            FindSite(RoomKind.Forge);Interact();ApplySite(0);
            Check(upgrade[0]==1&&coins==192&&Pow(4)==5,"forge");
            FindSite(RoomKind.Draw);Interact();ApplySite(0);ApplySite(1);
            Check(inventory[1]==prize&&coins==180&&!siteOpen,"draw");
            FindSite(RoomKind.Fusion);Interact();ApplySite(0);
            Check(inventory[0]==Item.Equinox&&inventory[1]==Item.None&&coins==156&&Earned(4),"fusion");
            FindSite(RoomKind.Shrine);Interact();ApplySite(0);
            Check(MaxLife==5&&health==5&&MaxArmor==4&&armor==4&&shields==0,"shrine");
            Interact();Check(!siteOpen&&offerings==1,"single sacrifice");
            FindSite(RoomKind.Camp);Interact();ApplySite(1);
            Check(health==6&&MaxLife==6,"camp");
            FindSite(RoomKind.Trial);DefeatGroup();Interact();ApplySite(2);
            Check(inventory[2]==trophy&&Earned(5),"trial");
            FindSite(RoomKind.Secret);
            var crack=props.Find(p=>p.other==floor.Secret);
            StrikeProp(crack,19);Check(floor.Secret.Links.Count>0,"annex unlocked");
            Warp(floor.Secret);Interact();ApplySite(1);Check(Equipped==hidden&&Earned(3),"secret");
            role=1;stage=4;upgrade[2]=2;perks[21]=1;perks[13]=1;
            int money=coins;Item found=Equipped;
            SaveEntry();role=0;NewRun(123);
            Check(Restore()&&stage==4&&MaxArmor==6&&MaxLife==6&&role==1&&Has(13)&&coins==money&&Equipped==found&&upgrade[2]==2&&hearts==1,"checkpoint");
            EndEntry();role=0;NewRun(1998);
            Check(offerings==0&&MaxArmor==3&&MaxLife==6,"new game resets offerings");
            SaveEntry();record=record.Substring(0,record.LastIndexOf(','));
            Check(Restore()&&MaxLife==6&&offerings==0,"old save compatibility");
            EndEntry();FindSite(RoomKind.Shrine);offerings=5;health=1;Interact();ApplySite(0);
            Check(offerings==5&&MaxLife==1&&health==1,"last heart protected");
            NewRun(1998);
            Warp(floor.Rooms.Find(r=>r.Kind==RoomKind.Elite),4);ArrangeTargets();
            perks[9]=perks[10]=perks[11]=perks[4]=1;inventory[0]=Item.Moon;Equip(0);aim=Vector2.right;Attack();
            Check(shots.Count==3&&shots[0].passes==1&&shots[0].bounce&&shots[0].seeking,"sword combo");
            perks[17]=perks[18]=1;inventory[0]=Item.Wisp;Equip(0);Attack();TickPet(.016f);
            Check(secondPet&&shots.Count==5&&petShot<Hand.delay,"twin familiars");
            perks[15]=perks[16]=1;inventory[0]=Item.Ray;Equip(0);swing=0;beamHeld=1.2f;
            int before=mobs[0].hp;UseWeapon(true,true,.016f);
            Check(beamLines[2,0].enabled&&mobs[0].hp<=before-Hand.damage-2,"beam combo");
            perks[8]=perks[13]=perks[20]=1;ready=1;kills=59;health=3;
            Hurt(0,9999,"Magic/spark",0);Check(health==4&&ready==0&&ghost,"kill chain");
            for(int id=1;id<=6;id++){
                var a=mobs[0];a.type=id;a.cooldown=0;
                a.body.transform.position=player+Vector2.right;
                a.sequence=0;ActionFor(a,0,.1f);
            }
            Check(warnings.Count>=3,"enemy actions");
            grace=20;TickThreats(2);
            for(int i=2;i<=8;i+=3){
                stage=i;LoadStage();Warp(floor.EndRoom,5);grace=10;
                var boss=mobs[0];
                for(int k=0;k<3;k++){
                    boss.hp=k==0?boss.max:k==1?boss.max/2:1;
                    Check(Phase(boss)==k+1,"boss phases");
                    BossMove(boss,boss.body.transform.position,Vector2.left);
                    Check(warnings.Count>0,"special telegraph");TickThreats(3);
                }
            }
            Debug.Log("[V8] 7 sites, load, 4 combos, enemy actions, boss phases OK");
        }
        IEnumerator Exercise()
        {
            yield return null;
            Debug.Log("[V8] QA start");TestCut();TestNewRules();TestBows();TestExpansion();
            NewRun(1998);FindSite(RoomKind.Shrine);Interact();
            yield return null;yield return new WaitForEndOfFrame();Capture("altar7");
            foreach(var w in new[]{Item.IceBow,Item.Needle,Item.Triple}){
                NewRun(1998);inventory[0]=w;Equip(0);yield return null;
                aim=w==Item.Needle?Vector2.left:Vector2.right;
                hero.flipX=aim.x<0;scarf.flipX=hero.flipX;
                scarf.transform.position=player+new Vector2(hero.flipX?.85f:-.85f,.14f);
                UseWeapon(true,true,.5f);
                yield return new WaitForEndOfFrame();Capture("bow8"+w);
            }
            NewRun(1998);hall=true;tab=0;yield return null;yield return new WaitForEndOfFrame();Capture("hall7");tab=2;page=4;yield return null;yield return new WaitForEndOfFrame();Capture("index7");hall=false;
            NewRun(1998);
            FindSite(RoomKind.Fusion);inventory[1]=Item.Triple;coins=35;Interact();
            yield return null;yield return new WaitForEndOfFrame();Capture("fusion7");
            NewRun(1998);
            Check(Equipped==Item.Sword && inventory[1]==Item.None && inventory[2]==Item.None,"initial inventory");
            Equip(2);Check(slot==0,"empty slot");
            yield return null;yield return new WaitForEndOfFrame();Capture("start7");
            previewMap=true;yield return null;yield return new WaitForEndOfFrame();Capture("map7");previewMap=false;
            Warp(floor.Rooms.Find(r=>r.Kind==RoomKind.Elite),3);
            grace=100;
            foreach(var entry in book)
            {
                player=Center(here)+Vector2.left*5;
                inventory[0]=entry.Key;Equip(0);swing=supportDelay=beamTick=0;
                aim=Vector2.right;
                Check(blade.sprite && blade.sprite.rect.width>0,"icon");
                if(Hand.kind==Kind.Beam)
                {
                    ArrangeTargets();
                    int before=mobs[0].hp;
                    UseWeapon(true,true,.016f);
                    Check(beamLines[0,0].enabled && mobs[0].hp<before,"beam contact");
                    yield return new WaitForEndOfFrame(); Capture("beam7");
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
            Check(book.Count==40,"weapons");
            Debug.Log("[V8] 40 weapon actions OK");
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
                if(i==0){yield return new WaitForEndOfFrame();Capture("chest7");}
                SelectItem(0);
                if(pending>=0)
                {
                    if(i==1){yield return new WaitForEndOfFrame();Capture("swap7");}
                    ConfirmItem(1);
                }
                Check(looted&&inventory[1]!=Item.None,"loot");
                Interact();Check(panel==Panel.None,"one use");
                Warp(floor.Encounter);
                if(floor.IsShop)
                {
                    shops++;Interact();
                    Check(panel==Panel.Shop && mobs.Count==0,"shop");
                    if(shops==1){yield return new WaitForEndOfFrame();Capture("shop7");}
                    coins+=35;int saved=coins;coins=0;SelectItem(0);Check(pending==-1&&coins==0,"cannot overspend");
                    coins=saved;
                    int price=Price(0);
                    SelectItem(0);
                    if(pending>=0) {Check(coins==saved,"reserve");ConfirmItem(2);}
                    Check(coins==saved-price && stock[0]==Item.None,"payment");
                    health=3;Interact();SelectItem(2);Check(health==Mathf.Min(6,MaxLife)&&boughtHeal,"potion");ClosePanel();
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
                    yield return new WaitForEndOfFrame();Capture("boss7_"+i);
                    if(Act==2){
                        var b=mobs[0];b.hp=63;hintTime=0;b.cooldown=.03f;
                        yield return new WaitForSeconds(.35f);
                        yield return new WaitForEndOfFrame();Capture("danger7");
                    }
                }
                DefeatGroup();Check(unlocked && complete==(i==8),"end");
                if(i==8)break;
                player=Center(here);Interact();
                Check(choosing&&offers[0]!=offers[1]&&offers[1]!=offers[2]&&offers[0]!=offers[2],"unique choices");
                if(i==0){Check(System.Array.IndexOf(offers,Mirror)>=0,"mirror offer");yield return null;yield return new WaitForEndOfFrame();Capture("perk7");}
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
            yield return new WaitForEndOfFrame();Capture("won7");
            NewRun(20261216);
            Check(stage==0&&!complete&&health==6&&coins==0&&inventory[1]==Item.None&&inventory[2]==Item.None&&System.Array.TrueForAll(perks,v=>v==0),"reset");
            Warp(floor.Rooms.Find(r=>r.Kind==RoomKind.Elite),5);
            grace=0;inventory[0]=Item.Jade;Equip(0);armor=2;restoreIn=3.5f;
            while(mobs.Count>0)Hurt(0,1000,"Kitchen/hit_spark",0);
            yield return new WaitForSeconds(.68f);
            yield return new WaitForEndOfFrame();Capture("warning7");
            yield return new WaitForSeconds(1.17f);
            hero.color=Color.white;
            aim=((Vector2)mobs[0].body.transform.position-player).normalized;UseWeapon(true,false,.016f);
            yield return new WaitForEndOfFrame();Capture("battle7");
            inventory[0]=Item.Spear;Equip(0);swing=0;aim=Vector2.right;
            UseWeapon(true,true,.012f);yield return new WaitForSeconds(.075f);
            yield return new WaitForEndOfFrame();Capture("lunge7");
            NewRun(1998);
            var gap=nearby.Find(p=>p.Wall);
            player=gap.point-3*gap.normal;
            cameraFocus=player;Follow();yield return null;yield return new WaitForEndOfFrame();Capture("before7");
            aim=gap.normal;Attack();Attack();Attack();
            Check(gap.hp<=0,"entrance shortcut");
            yield return new WaitForSeconds(.5f);yield return new WaitForEndOfFrame();Capture("after7");
            previewMap=true;yield return null;yield return new WaitForEndOfFrame();Capture("shortcut7");previewMap=false;
            stage=2;LoadStage();Warp(floor.EndRoom,6);
            inventory[0]=Item.Reaper;Equip(0);perks[Mirror]=1;
            aim=Vector2.right;grace=10;
            for(int j=-3;j<=3;j++)Fire(player+new Vector2(2.15f+.12f*Mathf.Abs(j),j*.78f),new Vector2(-1,-j*.13f).normalized,true);
            for(int j=-2;j<=2;j++)Fire(player+new Vector2(5,j*1.5f),Vector2.left,true);
            Attack();yield return new WaitForSeconds(.095f);yield return new WaitForEndOfFrame();Capture("reflect7");
            Debug.Log($"[V8] QA PASS / 9 stages / {bossCount} bosses / {shops} shops / {ambushes} ambushes / {choices} perks");
            UnityEditor.EditorApplication.isPlaying=false;
        }
    }
}
#endif
