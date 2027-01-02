using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
namespace com.osakishokai.osakigameengine.us
{
    // 出口(VRChat)。頼まれた画像 1 枚・音 9(効果音 8 と曲 1)・振動を、そのまま Unity と VRChat の口へ届ける。何を・いつ出すかは決めない(OGE の芯 5)。

    // 台(OgeDeck)が継ぐ。U# では親の本文が子のプログラムに入るので、部品(コンポーネント)は増えない
    public abstract class OgeOut : UdonSharpBehaviour
    {
        public AudioSource music;
        public AudioSource voice;
        [HideInInspector] public AudioSource[] extraVoices;
        protected const int EffectLimit=8;
        protected AudioSource[] effects=new AudioSource[EffectLimit];
        protected AudioClip[] sounds=new AudioClip[512]; // 音の番号 → 素材。番号の無い頼みは後ろの空きに覚える
        protected AudioClip[] songs;
        private float[] songTimes;
        protected int songAt;
        // 口をそろえる。from = 音の出る所
        public void _Mouths(Vector3 from)
        {
            effects[0]=voice;
            if(music){music.transform.position=from;music.loop=true;}
            if(voice)voice.transform.position=from;
            for(int i=1;i<EffectLimit;i++){
                if(extraVoices!=null&&extraVoices.Length>=i)effects[i]=extraVoices[i-1];
                else if(voice){ // prefab に無い分は voice を写して足す
                    var more=Instantiate(voice.gameObject);
                    more.transform.SetParent(voice.transform.parent,false);
                    more.transform.localPosition=voice.transform.localPosition;
                    effects[i]=more.GetComponent<AudioSource>();
                }
                if(effects[i])effects[i].transform.position=from;
            }
        }
        // 曲が何本もある時の、曲の列
        public void _SongList(AudioClip[] list){songs=list;songAt=0;songTimes=new float[list==null?0:list.Length];if(music&&list!=null&&list.Length>0)music.clip=list[0];}
        // 効果音。ask[口] = 1 止める + 2 鳴らす、ask[8+口] = 音の番号、how[口] = 大きさ、how[8+口] = 速さ
        public void _Do(int[] ask,float[] how)
        {
            for(int i=0;i<EffectLimit;i++){
                var s=effects[i];
                if(!s)continue;
                if((ask[i]&1)!=0)s.Stop();
                s.volume=how[i];
                if((ask[i]&2)!=0){s.clip=sounds[ask[8+i]];s.pitch=how[8+i];s.Play();}
            }
        }
        // 効果音の番号と素材
        public void _Clip(int id,AudioClip clip){sounds[id]=clip;}
        // 曲。go = 1 鳴らす + 2 続ける + 4 休む + 8 止める + 16 頭から。at = 合わせる秒(負 = そのまま)。曲を替えて「頭から」でなければ、前に止めた所から
        public void _SongDo(int id,int go,float at,float volume)
        {
            if(!music)return;
            if((go&4)!=0)music.Pause();
            if((go&8)!=0)music.Stop();
            bool turn=songs!=null&&id!=songAt;
            if(turn){songTimes[songAt]=music.time;songAt=id;music.clip=songs[id];}
            if((go&1)!=0)music.Play();
            if((go&2)!=0){music.UnPause();if(!music.isPlaying)music.Play();}
            if((go&16)!=0)music.time=0f;else if(turn)music.time=songTimes[id];
            if(at>=0f)music.time=at;
            music.volume=volume;
        }
        // 曲の速さ(1 = そのまま)。高さも一緒に変わる
        public void _SongRate(float rate){if(music)music.pitch=rate;}
        // 効果音を全部止める
        public void _Hush(){for(int i=0;i<EffectLimit;i++)if(effects[i])effects[i].Stop();}

        // 振動。side = -1 左・0 両方・1 右、force・fine = 0〜100。本人の端末だけで揺れる(同期しない)。返り値は揺らす口を呼んだ回数(記録用)
        // スマホの本体が揺れるかは VRChat の文書に無い(実機待ち)ので、タッチの時も同じ口を通す
        public int _Shake(int side,int ms,int force,int fine)
        {
            var me=Networking.LocalPlayer;
            if(!Utilities.IsValid(me))return 0;
            int calls=0;
            float amplitude=Mathf.Clamp01(force*.01f),hz=40f+fine*2.8f;
            if(side<=0){me.PlayHapticEventInHand(VRC_Pickup.PickupHand.Left,ms*.001f,amplitude,hz);calls++;}
            if(side>=0){me.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right,ms*.001f,amplitude,hz);calls++;}
            return calls;
        }

        // 画像 1 枚。頼みは数の行(D-1)だけで、絵の形は板・材質・四角の列が持つ
        private Texture2D data;
        // 画面をつなぐ。width = 行の数。返り = この画面だけの材質(絵を足す所)
        public Material _Screen(Renderer screen,Mesh cards,Material face,int width)
        {
            screen.GetComponent<MeshFilter>().sharedMesh=cards;
            // 画面は 1 mesh・1 材質のまま分けない(分けると深度の後 Pass で絵が消える)
            screen.sharedMaterials=new Material[]{face};
            var mat=screen.materials[0];
            data=new Texture2D(width,1,TextureFormat.RGBAFloat,false,true);data.filterMode=FilterMode.Point;
            mat.SetTexture("_Data",data);
            return mat;
        }
        public void _Show(Color[] row){data.SetPixels(row);data.Apply(false,false);}
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
