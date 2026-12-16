using System.Collections.Generic;
using UnityEngine;

namespace EmberMine
{
    public sealed partial class MineRun
    {
        class Number{
            public Vector2 at;
            public bool critical;
            public string value;public int amount;
            public float remaining;
        }
        readonly List<Number> numbers=new List<Number>();
        readonly List<SpriteRenderer> torches=new List<SpriteRenderer>();
        readonly HashSet<Mob> shadowHits=new HashSet<Mob>();
        SpriteRenderer shimmer;
        float freeze,trail,dust;
        void ResetLights(){
            numbers.Clear();shadowHits.Clear();torches.Clear();freeze=trail=dust=chill=0;
            foreach(var r in floor.Rooms)for(int side=-1;side<=1;side+=2){
                var pos=Center(r)+new Vector2(side*(r.Rx-1),r.Ry-.42f);
                if(!floor.Open((int)pos.x,Mathf.FloorToInt(pos.y)))continue;
                var lamp=Draw("Torch",glow,pos,3,3);
                lamp.color=Act==1?new Color(.16f,.78f,1,.34f):new Color(1,.46f,.08f,.4f);
                Child(lamp,glow,Vector2.zero,.24f,new Color(1,.85f,.51f),4);torches.Add(lamp);
            }
            Child(cache,glow,Vector2.up,1,new Color(1,.7f,.17f,.35f),2);
            cache.transform.GetChild(1).localScale=new Vector3(.97f,4.3f,1);
            shimmer=Draw("Aura",glow,player,4);
        }
        void FloatText(Vector2 at,int damage,bool crit){
            for(int i=numbers.Count-1;i>=0;i--){
                var prior=numbers[i];
                if(prior.remaining>.34f&&(prior.at-at-Vector2.up*1.55f).sqrMagnitude<.45f){
                    prior.amount+=damage;prior.critical|=crit;prior.value=prior.amount+(prior.critical?"!":"");return;
                }
            }
            if(numbers.Count>=32)numbers.RemoveAt(0);
            numbers.Add(new Number{amount=damage,at=at+new Vector2((numbers.Count%3-1)*.26f,1.4f),critical=crit,value=damage+(crit?"!":""),remaining=.53f});
            if(crit)Fx("Mira/steel_crit_burst",at,2.7f);
        }
        void DrawFloats(float width){
            foreach(var n in numbers){
                var v=cam.WorldToViewportPoint(n.at);
                float x=v.x*width-38,y=(1-v.y)*540-13;
                int size=n.critical?21:15;
                Label(x+1,y+2,76,28,n.value,ink,size);
                Label(x,y,76,28,n.value,n.critical?gold:Color.white,size);
            }
        }
        void TickFeedback(float dt){
            for(int i=numbers.Count-1;i>=0;i--){
                var n=numbers[i];n.at.y+=dt*2;
                if((n.remaining-=dt)<0)numbers.RemoveAt(i);
            }
            for(int i=0;i<torches.Count;i++){
                var t=torches[i];t.transform.localScale=Vector3.one*(3.8f+.45f*Mathf.Sin(clock*9+i));
            }
            if(!looted)cache.transform.GetChild(1).gameObject.SetActive(true);
            else cache.transform.GetChild(1).gameObject.SetActive(false);
            var hue=Rarity[Hand.grade];hue.a=.18f+Hand.grade*.06f;
            shimmer.transform.position=blade.transform.position;shimmer.color=hue;shimmer.transform.localScale=Vector3.one*(1.3f+.18f*Hand.grade);
            if((trail-=dt)<=0&&(dash>0||lungeTime>0||elapsed<.135f&&Hand.kind==Kind.Melee)){
                trail=.034f;var src=dash>0||lungeTime>0?hero:blade;
                var echo=Draw("Trail",src.sprite,src.transform.position,4);
                echo.transform.rotation=src.transform.rotation;echo.flipX=src.flipX;
                echo.color=new Color(.34f,.85f,1,.34f);Destroy(echo.gameObject,.105f);
            }
            if((dust-=dt)<=0){
                dust=.34f;
                Vector2 pos=player+new Vector2(Mathf.Cos(clock*13)*6,Mathf.Sin(clock*7)*4);
                if(Clear(pos,.04f,false)){
                    var mote=Draw("Cinder",glow,pos,3,.22f);
                    mote.color=new Color(1,.76f,.38f,.72f);Destroy(mote.gameObject,.85f);
                }
            }
        }
        AudioSource sound,music;
        bool mutedAudio;
        readonly AudioClip[] samples=new AudioClip[6];
        void ToggleAudio(){
            mutedAudio=!mutedAudio;
            sound.mute=music.mute=mutedAudio;
        }
        void Sound(int id,float volume=1){
            if(Training){owner.Sound(id,volume);return;}
            if(!testing&&sound&&!mutedAudio)sound.PlayOneShot(samples[id],volume*.27f);
        }
        void InitAudio(){
            if(!Object.FindFirstObjectByType<AudioListener>())cam.gameObject.AddComponent<AudioListener>();
            sound=gameObject.AddComponent<AudioSource>();music=gameObject.AddComponent<AudioSource>();
            int[] tune={0,7,12,3,10,7,12,15,-5,2,7,10,14,10,7,2,-2,5,10,14,17,14,10,5,-4,3,8,15,12,8,7,3};
            int[] pitch={760,520,270,640,150};
            const int hz=22050,beat=5500;
            for(int id=0;id<6;id++){
                int length=id==5?tune.Length*beat:id==3?9900:3700;
                var buffer=new float[length];
                for(int i=0;i<length;i++){
                    float t=(float)i/hz,r=(float)i/length;
                    if(id==5){
                        int note=i/beat;
                        float phase=(float)(i%beat)/hz;
                        float f=164.814f*Mathf.Pow(2,tune[note]/12f);
                        float bass=82.407f*Mathf.Pow(2,tune[note/8*8]/12f);
                        float pad=(float)(i%(beat*8))/hz;
                        buffer[i]=.31f*Mathf.Sin(6.2832f*phase*f)*Mathf.Exp(-phase*12)*Mathf.Min(1,phase*270)
                            +.23f*Mathf.Sin(6.2832f*pad*bass)*Mathf.Exp(-pad*1.7f)*Mathf.Min(1,pad*55);
                    }else{
                        float phase=6.2832f*pitch[id]*t*(1+r*(id==3?.45f:-.48f));
                        buffer[i]=Mathf.Sin(phase)*(1-r)*(1-r)*Mathf.Min(1,t*600)*.65f;
                    }
                }
                var clip=AudioClip.Create("Ember "+id,length,1,hz,false);
                clip.SetData(buffer,0);samples[id]=clip;
            }
            music.volume=.16f;music.loop=true;music.clip=samples[5];
            if(!testing)music.Play();
        }
        void FreeAudio(){foreach(var clip in samples)if(clip)Destroy(clip);}
    }
}
