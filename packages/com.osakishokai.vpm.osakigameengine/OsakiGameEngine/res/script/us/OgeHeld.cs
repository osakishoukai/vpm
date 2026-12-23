using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.osakigameengine.us
{
    // 手に持つ盤(出口。VR だけの物)。宣言 held のあるゲームの筐体にだけ、OgeUnitBuilder が付ける。
    // 握った人は、座らずに遊ぶ人になる。盤と床の実際の角度を、標準の傾きとして台(OgeDeck)へ渡すだけで、遊びの判断は書かない。
    // 掴み方・水平・放し方は BiriBiriSparkRail の最後の形と同じ:
    //   掴んだ点が手に付く。掴んだ瞬間の盤は床と平行で、持つ人に正対する。その後は手に固定。
    //   放すと休み。0.25 秒はその場に残し(持ち替えはその姿勢から続く)、その後に台へ戻る。
    // 根(この物)の姿勢は VRCObjectSync。手とのずれ(offset・twist)だけをイベントで送る。
    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class OgeHeld : UdonSharpBehaviour
    {
        [HideInInspector] public OgeDeck deck;
        [HideInInspector] public VRCPickup grip;
        [HideInInspector] public VRCObjectSync motion;
        [HideInInspector] public BoxCollider box;
        [HideInInspector] public Transform slide; // 見える盤。根は手の中の VRCPickup の姿勢、これが盤の姿勢
        [HideInInspector] public MeshRenderer source,panel;
        [HideInInspector] public MeshFilter feed,face;

        private bool held,vr,ready,anchored,following,remote,keepPicture,joined;
        private Vector3 home,restPosition,grabPoint,handPosition,offset,deckPosition;
        private Quaternion homeRotation,restRotation,deckRotation,keepRotation=Quaternion.identity,twist=Quaternion.identity;
        private bool leaving; // 放した直後。盤をその場に残している間
        private float free,picked,used,heard=99f,sent=99f; // それぞれの時からの秒
        private Vector3 sentOffset;
        private Quaternion sentTwist=Quaternion.identity;
        private bool sentHeld;
        private float said; // 前にログへ書いてからの秒
        private Quaternion handWas=Quaternion.identity;

        private void Start()
        {
            home=transform.position;homeRotation=transform.rotation;
            restPosition=home;restRotation=homeRotation;
            vr=OgeExit.IsLocalVr();
            var flag=new MaterialPropertyBlock();
            flag.SetFloat("_OgeHeld",1f);
            panel.SetPropertyBlock(flag);
            ready=true;
            _Bind();
        }
        // 画面の mesh と材質は、遊びの出口が実行中に差し替える。写すだけ(絵は台の画面と同じ 1 つの状態から描かれる)
        public void _Bind()
        {
            SendCustomEventDelayedSeconds(nameof(_Bind),1f);
            if(face.sharedMesh!=feed.sharedMesh)face.sharedMesh=feed.sharedMesh;
            if(panel.sharedMaterial!=source.sharedMaterial)panel.sharedMaterials=source.sharedMaterials;
            if(!vr)vr=OgeExit.IsLocalVr();
            // 台に座って遊ぶ人がいる間は取れない(盤は台に置いたまま)
            grip.pickupable=vr&&!deck._AtSeat();
        }
        public bool _Held(){return held;}
        // 台へ渡す傾き。盤の面の座標で見た重力なので、位置と、上から見た向きには左右されない
        public int _TiltBits()
        {
            if(!held)return 0;
            Vector3 d=Quaternion.Inverse(following?deckRotation:transform.rotation)*Vector3.down;
            return OgePlay._TiltBits(OgePlay._TiltLean(OgePlay._TiltAngle(d.x,-d.y,d.z)),OgePlay._TiltLean(OgePlay._TiltAngle(-d.z,-d.y,d.x)));
        }

        public override void OnPickup()
        {
            if(!vr)vr=OgeExit.IsLocalVr();
            keepPicture=false;
            if(leaving&&following){restPosition=deckPosition;restRotation=deckRotation;keepRotation=deckRotation;keepPicture=true;}
            leaving=false;
            held=true;remote=false;joined=false;
            LetGo();
            Follow();
            picked=0f;sent=99f;
            deck._HeldGrip(true);
            _Join();
        }
        public override void OnPickupUseDown()
        {
            if(!held||!OgePlay._HeldUse(picked,used))return;
            used=0f;
            if(deck.mine)deck._HeldUse();
            else if(joined){joined=false;_Join();} // 「やめる」の後も持っていた人は、Use でもう一度遊ぶ人になる
        }
        public override void OnDrop()
        {
            held=false;
            deck._HeldGrip(false);
            if(!Networking.IsOwner(gameObject)){LetGo();return;}
            deck._HeldDrop();
            anchored=false;offset=Vector3.zero;
            leaving=true;free=0f;
            Tell(true);
        }
        // リスポーン・完全リセット: 手から放し、順番待ちもやめる(持ったまま、また遊ぶ人にならない)
        public void _PutDown(){joined=true;if(held)grip.Drop();}
        private void LetGo()
        {
            following=false;anchored=false;offset=Vector3.zero;twist=Quaternion.identity;
            slide.localPosition=Vector3.zero;slide.localRotation=Quaternion.identity;
        }
        private void GoHome()
        {
            if(!Networking.IsOwner(gameObject)||held||grip.IsHeld)return;
            restPosition=home;restRotation=homeRotation;
            motion.FlagDiscontinuity();motion.Respawn();
        }
        // ほかの人が盤を取った: 前の人の番は終わり
        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            if(!ready)return;
            remote=false;leaving=false;
            if(!Networking.IsOwner(gameObject)){
                if(held)deck._HeldGrip(false);
                held=false;LetGo();
                if(deck._Standing())deck._LeaveSeat();
            }else if(!held){LetGo();GoHome();}
        }
        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            if(ready)GoHome();
        }

        private bool PointAt(Bounds volume,Vector3 origin,Vector3 direction)
        {
            var ray=new Ray(origin,direction);
            float distance;
            if(!volume.IntersectRay(ray,out distance)||distance<0f||distance>grip.proximity)return false;
            grabPoint=ray.GetPoint(distance);
            return true;
        }
        private Quaternion Level()
        {
            var eye=Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 f=eye.rotation*Vector3.forward;f.y=0f;
            if(f.sqrMagnitude<.09f){f=eye.rotation*Vector3.up;f.y=0f;} // 真下を見ている時
            if(f.sqrMagnitude<.0001f)return Quaternion.identity;
            return Quaternion.LookRotation(f.normalized,Vector3.up);
        }
        private void Follow()
        {
            var me=Networking.LocalPlayer;
            if(!held||!vr||!Utilities.IsValid(me)||grip.currentHand==VRC_Pickup.PickupHand.None)return;
            bool left=grip.currentHand==VRC_Pickup.PickupHand.Left;
            var hand=me.GetTrackingData(left?VRCPlayerApi.TrackingDataType.LeftHand:VRCPlayerApi.TrackingDataType.RightHand);
            handPosition=hand.position;
            if(!anchored){
                var volume=new Bounds(box.center,box.size);
                Quaternion inv=Quaternion.Inverse(restRotation);
                Vector3 local=inv*(handPosition-restPosition);
                grabPoint=volume.ClosestPoint(local);
                // 離れた所から掴んだ時は、手の先が盤に当たる点。外れたら指の向き、目の向き、一番近い点の順
                if((local-grabPoint).sqrMagnitude>.0016f){
                    Quaternion wrist=inv*hand.rotation;
                    if(!PointAt(volume,local,wrist*Vector3.forward)
                        &&!PointAt(volume,local,wrist*(Quaternion.AngleAxis(left?-35f:35f,Vector3.up)*Vector3.forward))){
                        var eye=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
                        PointAt(volume,inv*(eye.position-restPosition),inv*(eye.rotation*Vector3.forward));
                    }
                }
                anchored=true;following=true;
                Quaternion shown=keepPicture?keepRotation:Level();
                twist=Quaternion.Inverse(transform.rotation)*shown;
                deckRotation=shown;
                keepPicture=false;
                deckPosition=handPosition-deckRotation*grabPoint;
            }
            offset=transform.InverseTransformPoint(handPosition)-twist*grabPoint;
        }
        public override void PostLateUpdate()
        {
            if(!ready)return;
            bool watching=remote&&OgePlay._HeldHeard(heard)&&!Networking.IsOwner(gameObject);
            if(!held&&!watching){
                if(leaving){
                    if(OgePlay._TiltKeep(free)){slide.SetPositionAndRotation(deckPosition,deckRotation);return;}
                    leaving=false;LetGo();GoHome();
                }
                if(following)LetGo();
                if(!grip.IsHeld){restPosition=transform.position;restRotation=transform.rotation;}
                return;
            }
            if(held)Follow();
            Vector3 target=transform.TransformPoint(offset);
            Quaternion rotation=transform.rotation*twist;
            if(!following||(target-deckPosition).sqrMagnitude>.36f){
                deckPosition=target;deckRotation=rotation;following=true;
            }else{
                float weight=(float)OgePlay._HeldEase(watching,Time.deltaTime);
                deckPosition=Vector3.Lerp(deckPosition,target,weight);
                deckRotation=Quaternion.Slerp(deckRotation,rotation,weight);
            }
            if(held&&anchored)deckPosition=handPosition-deckRotation*grabPoint; // 掴んだ点は手から離れない
            slide.SetPositionAndRotation(deckPosition,deckRotation);
        }
        private void Update()
        {
            if(!ready)return;
            float dt=Time.deltaTime;
            free+=dt;picked+=dt;used+=dt;heard+=dt;sent+=dt;
            if(held){Tell(false);Say(dt);}
            else if(deck._Standing()&&!leaving&&OgePlay._HeldAway(Vector3.Distance(Networking.LocalPlayer.GetPosition(),home)))deck._LeaveSeat(); // 置いて離れた
        }
        // 持って遊ぶ人である間、1 秒に 1 行だけ: 手の角度(右,手前の度)・見える盤の角度・ゲームへ渡る標準の傾き(120 = いっぱい)・手からの遅れ。OGE_DEBUG の時だけ出る
        private void Say(float dt)
        {
            Quaternion hand=transform.rotation*twist;
            float speed=Quaternion.Angle(handWas,hand)/Mathf.Max(dt,.001f);
            handWas=hand;said+=dt;
            if(!OgePlay._HeldSay(said)||!following||!deck._Standing())return;
            said=0f;
            int bits=_TiltBits();
            float behind=Quaternion.Angle(deckRotation,hand);
            OsakiGameEngineLogger.Warn("盤 手="+Lean(hand)+" 盤="+Lean(deckRotation)+" 標準="+((bits<<16)>>24)+","+((bits<<8)>>24)
                +" 離れ="+behind.ToString("F1")+"度 速さ="+speed.ToString("F0")+"度/秒 遅れ="+(speed>10f?(behind/speed*1000f).ToString("F0")+"ms":"-")+" コマ="+(dt*1000f).ToString("F1")+"ms");
        }
        private string Lean(Quaternion r)
        {
            Vector3 d=Quaternion.Inverse(r)*Vector3.down;
            return OgePlay._TiltAngle(d.x,-d.y,d.z).ToString("F1")+","+OgePlay._TiltAngle(-d.z,-d.y,d.x).ToString("F1");
        }
        // 持っている間、番が取れるまで頼む(前の人が残っていれば、その人の端末が番を返してから入れる)
        private bool joining;
        public void _Join()
        {
            if(joining)return;
            if(!held||joined)return;
            if(deck._Standing()&&deck.sitting){joined=true;return;}
            deck._HeldEnter();
            joining=true;
            SendCustomEventDelayedSeconds(nameof(_JoinAgain),.3f);
        }
        public void _JoinAgain(){joining=false;_Join();}
        // 手とのずれは、掴んだ直後のほかはほとんど変わらない。変わった時と、途中から来た人のため 1 秒ごとに送る
        private void Tell(bool now)
        {
            if(VRCPlayerApi.GetPlayerCount()<2||!Networking.IsOwner(gameObject))return;
            bool moved=sentHeld!=held||(offset-sentOffset).sqrMagnitude>.000004f||Quaternion.Angle(twist,sentTwist)>1f;
            if(!now&&!OgePlay._HeldTell(sent,moved))return;
            if(!now&&Networking.IsClogged)return;
            sent=0f;sentHeld=held;sentOffset=offset;sentTwist=twist;
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetHand),held,offset,twist);
        }
        [NetworkCallable(12)]
        public void NetHand(bool on,Vector3 at,Quaternion turn)
        {
            var from=NetworkCalling.CallingPlayer;
            if(!ready||!Utilities.IsValid(from)||!Networking.IsOwner(from,gameObject)||from.isLocal)return;
            heard=0f;remote=on;
            if(!on)return;
            offset=Vector3.ClampMagnitude(at,3f);
            twist=turn;
        }
    }
}
