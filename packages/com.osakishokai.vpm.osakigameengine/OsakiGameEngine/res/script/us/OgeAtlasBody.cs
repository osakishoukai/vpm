using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.Rendering;
using VRC.Udon.Common.Interfaces;
using com.osakishokai.osakigameengine.us;
namespace com.osakishokai.osakigameengine.us
{
    // キャラクターのアトラスを渡すと、当たりの形が返る。アトラスがどう作られたか(撮影・代役)は知らない。要る物は全部、引数で受け取る。
    // 絵から印を作る所は GPU なので、返りは何フレームか後に form と formFoot へ入る。直し方は OgeBodyOs
    public abstract class OgeAtlasBody : OgeGame
    {
        protected int[] form;     // 当たりの形(1 コマ = 64 行 × 2 語 + 縦の合計)。まだ無ければ null
        protected float formFoot; // 足の裏の高さ(0〜1)
        private int bodyCells,bodyRows,bodyAsked,bodyHeard,bodyAt=-1;
        private byte[] bodyBits;
        private int[] building;
        private float buildFoot;
        private RenderTexture bodyDots,bodyRow;

        // 絵の段の数。0 = 当たりを作れない絵(無い・小さすぎる)。その時は、前の形のまま遊ぶ
        protected int BodyRows(Texture atlas){return atlas==null||atlas.width<512?0:atlas.height*8/atlas.width;}
        // atlas = 横 8 マス・上から順の絵。cells = 使うコマの数。rows = 絵の段の数(BodyRows)。dots・pack = 画素を 64×64 の点にする材質と、点を数に詰める材質。
        // onDots・onPack = その材質で描く板(横 512・縦 段×64 と、横 64・縦 段×65)。使い終えたら、ここで手放す
        protected void BodyAsk(Texture atlas,int cells,int rows,Material dots,Material pack,RenderTexture onDots,RenderTexture onPack)
        {
            bodyBits=null;bodyAt=-1;
            BodyFree();
            bodyDots=onDots;bodyRow=onPack;bodyRows=rows;
            bodyCells=Mathf.Min(cells,Mathf.Min(64,rows*8));
            dots.SetVector("_StepUV",new Vector4(1f/atlas.width,1f/atlas.height,atlas.width/512,0f));
            VRCGraphics.Blit(atlas,bodyDots,dots,0);
            VRCGraphics.Blit(bodyDots,bodyRow,pack);
            bodyAsked++;
            VRCAsyncGPUReadback.Request(bodyRow,0,TextureFormat.RGBA32,(IUdonEventReceiver)this);
        }
        private void BodyFree()
        {
            if(bodyDots!=null){bodyDots.Release();bodyDots=null;}
            if(bodyRow!=null){bodyRow.Release();bodyRow=null;}
        }
        public override void OnAsyncGpuReadbackComplete(VRCAsyncGPUReadbackRequest request)
        {
            if(++bodyHeard!=bodyAsked)return; // もう次の絵を頼んでいる
            var bits=new byte[64*bodyRows*65*4];
            if(!request.hasError&&request.TryGetData(bits,0)){bodyBits=bits;bodyAt=0;building=new int[OgeBodyOs._Form()];}
            BodyFree();
        }
        // 1 コマ分進める。答えは、まだ仕事があるか
        protected bool BodyTurn()
        {
            if(bodyAt<0)return false;
            BodyRead(bodyBits,bodyRows,bodyAt,building);
            if(bodyAt==0)buildFoot=OgeBodyOs._FootOf(building);
            OgeBodyOs._Fit(building,bodyAt*130);
            if(++bodyAt<bodyCells)return true;
            bodyAt=-1;bodyBits=null;form=building;formFoot=buildFoot;
            return false;
        }
        // 読み戻した表から 1 コマ分を写す。表は下の段から並び、1 段は 64 行 + 縦の合計 1 行。1 画素の 4 バイト目に横 8 点
        private void BodyRead(byte[] bits,int rows,int cell,int[] to)
        {
            int start=((rows-1-(cell>>3))*65*8+(cell&7))*32+3,put=cell*130;
            for(int y=0;y<65;y++){
                int p=start+(y==64?64:63-y)*256;
                to[put++]=bits[p]|(bits[p+4]<<8)|(bits[p+8]<<16)|(bits[p+12]<<24);
                to[put++]=bits[p+16]|(bits[p+20]<<8)|(bits[p+24]<<16)|(bits[p+28]<<24);
            }
        }
        // いま使える形。まだ 1 度も読めていなければ、真ん中の芯だけの体(当たりの無い体では遊ばせない)
        protected int[] BodyNow(int cells)
        {
            while(BodyTurn()){}
            if(form==null){
                form=new int[OgeBodyOs._Form()];formFoot=OgeBodyOs._FootOf(form);
                for(int i=0;i<cells;i++)OgeBodyOs._Fit(form,i*130);
            }
            return form;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
