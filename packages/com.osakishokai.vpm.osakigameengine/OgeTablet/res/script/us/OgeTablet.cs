using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDK3.Rendering;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.ogetablet.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class OgeTablet : UdonSharpBehaviour
    {
        [Tooltip("筐体の画面本体。OGE なら bus.screen の MeshRenderer")]
        public MeshRenderer source;

        [HideInInspector] public Transform body;
        [HideInInspector] public Transform home;
        [HideInInspector] public MeshRenderer panel;
        [HideInInspector] public MeshFilter face;
        [HideInInspector] public Mesh flat;
        [HideInInspector] public MeshRenderer rim;
        [HideInInspector] public Material enamel;
        [HideInInspector] public Material flashCoat;
        [HideInInspector] public VRCPickup pickup;
        [HideInInspector] public BoxCollider hit;
        [HideInInspector] public VRCObjectSync motion;
        [HideInInspector] public Vector3 envelope;

        private MeshFilter feed;
        private MeshRenderer bound;
        private bool held, left, pulling, returning, vr;
        private Vector3 anchor, startOffset, gripPoint;
        private float scale = 1f, startScale, startDistance;
        private float heldAt, sampleTime, releaseTime;
        private Vector3 previous, velocity, fly;
        private float swapUntil=-1f, hintUntil;
        private bool previousLeft, pendingThrow, secondLeft;
        private bool wall, homeWall, pendingSnap;
        private float sentScale = -1f, sentAt = -10f;
        // 壁に付ける判定に使う層: Default・Environment・Walkthrough(Pickup=13 などは除く)
        private const int WallMask = (1 << 0) | (1 << 11) | (1 << 17);
        // 枠の裏面の位置(body の原点から)。枠の中心 -.00089 + 厚みの半分 .00831
        private float backZ = .00742f;
        private MaterialPropertyBlock hint;
        private void Hint(float device)
        {
            if (hint==null) hint=new MaterialPropertyBlock();
            panel.GetPropertyBlock(hint);
            // 共有マテリアルには書かず、手持ちの板だけに視界ジャック(近くから撮った画面)を効かせる。カメラ印は無い。
            hint.SetFloat("_OgeTablet", 1f);
            hint.SetFloat("_OgePull", device);
            panel.SetPropertyBlock(hint);
            hintUntil=device>0?Time.time+2.4f:0f;
        }

        private void Start()
        {
            // 壁掛け(OgeTablet_Wall)は置き場所(home)の向きが壁に直角。卓上は傾いている
            wall = Quaternion.Angle(home.localRotation, Quaternion.identity) > 45f;
            homeWall = wall;
            Resize(scale, body.localPosition);
            _BindScreen();
            Hint(0f);
            SendCustomEventDelayedFrames(nameof(_CheckScreen), 3);
        }

        public void _BindScreen()
        {
            if (!Utilities.IsValid(source))
            {
                panel.enabled = false;
                return;
            }
            if (bound != source || !Utilities.IsValid(feed))
            {
                bound = source;
                feed = source.GetComponent<MeshFilter>();
            }
            if (!Utilities.IsValid(feed) || source.sharedMaterial == null)
            {
                panel.enabled = false;
                return;
            }

            Mesh target = feed.sharedMesh;
            if (target == null) target = flat;
            if (face.sharedMesh != target) face.sharedMesh = target;
            // 逆向きのレンズでも板を描画対象に残す拡張は、持っている時と壁掛けの時だけ。
            // 放置中は通常の大きさに戻し、視錐台カリングを効かせる(観る側の重さ)。
            if (held || wall || homeWall)
            {
                Vector3 unit = transform.lossyScale * .65f;
                panel.localBounds = new Bounds(Vector3.zero, new Vector3(
                    1f + .5f / Mathf.Abs(unit.x * .32f),
                    1.1f + .5f / Mathf.Abs(unit.y * .18f),
                    .01f + .5f / Mathf.Abs(unit.z)));
            }
            else panel.localBounds = new Bounds(Vector3.zero, new Vector3(1f, 1.1f, .01f));
            // 画面は submesh ごとの材質の並びのことがある。並びごと写す。
            // MaterialPropertyBlock は index なしで全 submesh に効く(Unity 実測)。
            var srcMats = source.sharedMaterials;
            if (panel.sharedMaterials.Length != srcMats.Length || panel.sharedMaterial != source.sharedMaterial)
                panel.sharedMaterials = srcMats;
            if (!panel.enabled) panel.enabled = true;
        }

        public void _CheckScreen()
        {
            _BindScreen();
            SendCustomEventDelayedSeconds(nameof(_CheckScreen), 1f);
        }

        private Vector3 Hand(bool isLeft)
        {
            return Networking.LocalPlayer.GetTrackingData(isLeft ?
                VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand).position;
        }

        public override void OnPickup()
        {
            if (returning||seated) return;
            _BindScreen();
            bool oldLeft=held?left:previousLeft;
            bool transferring=held||Time.time<=swapUntil;
            held = true;
            _BindScreen();
            sentScale = -1f;
            pendingThrow=false;pendingSnap=false;swapUntil=-1f;
            // 壁に付けた物をもう一度持ったら壁から外れる(置き場所の壁掛けは外れない)
            if (wall && !homeWall) { wall = false; Resize(scale, new Vector3(body.localPosition.x, body.localPosition.y, 0f)); }
            left = pickup.currentHand == VRC_Pickup.PickupHand.Left;
            vr = Networking.LocalPlayer.IsUserInVR();
            pulling = false;
            heldAt = Time.time;
            sampleTime = heldAt;
            previous = transform.position - Networking.LocalPlayer.GetPosition();
            velocity = Vector3.zero;
            Hint(vr?2f:1f);

            if(vr&&transferring&&oldLeft!=left) BeginPull(Hand(left),Hand(oldLeft),left);
        }

        public override void InputGrab(bool value, UdonInputEventArgs args)
        {
            if (!held || !vr) return;
            bool pressedLeft=args.handType==HandType.LEFT;
            if (!value) { if(pulling&&pressedLeft==secondLeft)pulling=false;return; }
            if (pressedLeft==left) return;
            if (Networking.LocalPlayer.GetPickupInHand(left ? VRC_Pickup.PickupHand.Right :
                VRC_Pickup.PickupHand.Left) != null) return;
            BeginPull(Hand(left), Hand(!left), !left);
        }

        private void BeginPull(Vector3 first, Vector3 second, bool pressedLeft)
        {
            Vector3 h = body.InverseTransformPoint(second);

            Vector3 unit=body.lossyScale;
            if ((Mathf.Abs(h.x)-envelope.x*.5f)*Mathf.Abs(unit.x)>.18f ||
                (Mathf.Abs(h.y)-envelope.y*.5f)*Mathf.Abs(unit.y)>.18f || Mathf.Abs(h.z*unit.z)>.22f)return;
            secondLeft=pressedLeft;
            startDistance = Vector3.Distance(first, second);
            if (startDistance < .055f) return;

            gripPoint = body.InverseTransformPoint(first);
            gripPoint.x = Mathf.Clamp(gripPoint.x, -.5f * envelope.x, .5f * envelope.x);
            gripPoint.y = Mathf.Clamp(gripPoint.y, -.5f * envelope.y, .5f * envelope.y);
            gripPoint.z = 0f;
            startOffset = body.localPosition;
            startScale = scale;
            anchor = startOffset + gripPoint * startScale;
            pulling = true;
        }

        public float _Ratio(float initial, float from, float to)
        {
            if (from < .055f || to < 0f) return initial;
            return Mathf.Clamp(initial * to / from, .65f, 6.4f);
        }

        private void Resize(float size, Vector3 center)
        {
            // 壁掛けは裏面を壁の面(root の z=0)に付けたまま拡縮する。厚みの分だけ浮く・めり込むを無くす
            if (wall) center.z = -backZ * size;
            scale = size;
            body.localScale = Vector3.one * size;
            body.localPosition = center;

            hit.size = (envelope - new Vector3(0,.002f,.00178f)) * size;
            hit.center = center + new Vector3(0,.001f,-.00089f) * size;
        }

        private void Sample()
        {
            float t = Time.time;
            float dt = t - sampleTime;
            if (dt <= .0001f) return;
            Vector3 relative = transform.position - Networking.LocalPlayer.GetPosition();
            Vector3 delta = relative - previous;
            previous = relative;
            sampleTime = t;

            if (dt > .18f || delta.sqrMagnitude > .36f || t - heldAt < .14f)
                velocity = Vector3.zero;
            else
                velocity = Vector3.Lerp(velocity, delta / dt, 1f - Mathf.Exp(-dt * 28f));
        }

        // 拡縮は全員の端末で同じにする。持ち主が大きさと中心を送り、
        // 後から来た人には参加の知らせで今の大きさを送り直す。家の同期は NetworkCallable 一本
        private void Broadcast(bool force)
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (!force && Mathf.Abs(scale - sentScale) < .004f) return;
            if (!force && Time.time - sentAt < .08f) return;
            sentScale = scale;
            sentAt = Time.time;
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(NetScale), scale, body.localPosition, wall);
        }

        [NetworkCallable(10)]
        public void NetScale(float size, Vector3 center, bool onWall)
        {
            if (held) return;
            wall = onWall;
            Resize(Mathf.Clamp(size, .65f, 6.4f), center);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player.isLocal) return;
            Broadcast(true);
        }

        public bool _Throw(float speed, float duration)
        {
            return duration >= .2f && speed >= 1.65f;
        }

        public override void OnDrop()
        {
            if (!held) return;
            held = false;
            _BindScreen();
            pulling = false;
            if (!Networking.IsOwner(gameObject)) return;
            Sample();
            previousLeft=left;
            swapUntil=Time.time+.12f;
            Hint(0f);

            Broadcast(true);
            pendingThrow=_Throw(velocity.magnitude, Time.time - heldAt);
            // 投げなかった時だけ、近くの壁に付く(投げた物は戻る)。手の持ち替えの間(swapUntil)は待つ
            pendingSnap=!pendingThrow;
        }

        // 手の傾きのままでは、遠い角が射程外、近い角が壁の中になってしまう。
        // 裏の中心から候補面を探し、壁に掛けた向きで四隅とも同じ面に収まるか調べる。
        private bool Snap()
        {
            if (held || returning || !Networking.IsOwner(gameObject)) return false;
            Vector3 back = body.TransformPoint(Vector3.forward * backZ);
            Vector3 horizontal = Vector3.ProjectOnPlane(body.forward, Vector3.up);
            if (horizontal.sqrMagnitude < .04f) horizontal = Vector3.forward;
            horizontal = horizontal.normalized;
            Vector3 half = Vector3.Scale(envelope, body.lossyScale) * .5f;
            float best = .60f;   // 壁から 60cm 以内で付く
            Vector3 destination = Vector3.zero;
            Quaternion target = Quaternion.identity;
            bool found = false;
            for (int c = 0; c <= 8; c++)
            {
                Vector3 dir = c == 0 ? body.forward : Quaternion.AngleAxis(45f * (c - 1), Vector3.up) * horizontal;
                // 少し押し込んだ時にも壁の手前から撃つ。手前側の射程は 30cm のまま。
                RaycastHit hitWall;
                // 壁にめり込んでいても見つかるよう、40cm 手前から撃つ
                if (!Physics.Raycast(back - dir * .40f, dir, out hitWall, 1.00f, WallMask)) continue;
                Vector3 n = hitWall.normal;
                if (Mathf.Abs(n.y) > .25882f || Vector3.Dot(n, dir) >= 0f) continue;
                float gap = Vector3.Dot(back - hitWall.point, n);
                if (Mathf.Abs(gap) > best) continue;
                Quaternion facing = Quaternion.LookRotation(-n, Vector3.up);
                Vector3 center = back - n * gap;
                float reach = Mathf.Max(.04f, gap);
                bool ok = true;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 corner = center + facing * new Vector3(k % 2 == 0 ? -half.x : half.x,
                        k < 2 ? -half.y : half.y, 0f);
                    RaycastHit ray;
                    if (!Physics.Raycast(corner + n * reach, -n, out ray, reach + .01f, WallMask)
                        || ray.distance > .62f || Mathf.Abs(ray.normal.y) > .25882f
                        || Vector3.Dot(ray.normal, n) < .9848f || Mathf.Abs(ray.distance - reach) > .03f)
                    {
                        ok = false;
                        break;
                    }
                }
                if (!ok) continue;
                found = true;
                best = Mathf.Abs(gap);
                destination = center;
                target = facing;
            }
            if (!found) return false;

            motion.FlagDiscontinuity();
            wall = true;
            Resize(scale, body.localPosition);
            // 拡縮でつかみ位置が中心からずれていても、裏の中心を取付位置に合わせる。
            transform.rotation = target;
            transform.position += destination - body.TransformPoint(Vector3.forward * backZ);
            return true;
        }

        private void Launch()
        {
            pendingThrow=false;
            if(held||!Networking.IsOwner(gameObject))return;
            returning = true;
            pickup.pickupable = false;
            hit.enabled = false;
            releaseTime = Time.time;
            fly = Vector3.ClampMagnitude(velocity, 4f) * .105f;
            startOffset = body.localPosition;
            startScale = scale;
            rim.sharedMaterial = flashCoat;
        }

        public void _Wheel(float wheel)
        {
            if(!held||vr||Mathf.Abs(wheel)<.001f)return;
            Resize(Mathf.Clamp(scale*Mathf.Pow(1.16f,Mathf.Clamp(wheel*10f,-3f,3f)),.65f,6.4f),Vector3.zero);
            Broadcast(false);
        }

        private bool seated;
        private void Occupancy()
        {
            bool now=Utilities.IsValid(Networking.LocalPlayer)&&Networking.LocalPlayer.GetPlayerTag("Ozaq.OGE.Seated.1")=="held";
            if(now!=seated)
            {
                seated=now;
                if(now&&held&&Networking.IsOwner(gameObject))pickup.Drop();
                if(!returning){pickup.pickupable=!now;hit.enabled=!now;}
            }
            Unseen();
        }

        // 席に居る本人の目が画面の裏側にある間だけ、この端末で画面を描かない(枠に隠れて 1 画素も見えないのに頂点は全部流れる)。
        // panel.enabled は _BindScreen が 1 秒ごとに戻すので使わない。余り 10cm は両目の幅の分。撮影カメラを出している間は描く
        private bool unseen;
        private void Unseen()
        {
            VRCCameraSettings photo=VRCCameraSettings.PhotoCamera; // ClientSim では null
            bool off=seated&&!held&&(photo==null||!photo.Active)&&
                Vector3.Dot(VRCCameraSettings.ScreenCamera.Position-panel.transform.position,panel.transform.forward)>.1f;
            if(off==unseen)return;
            unseen=off;
            panel.forceRenderingOff=off;
        }
        private void OnDisable()
        {
            unseen=false;
            if(Utilities.IsValid(panel))panel.forceRenderingOff=false;
        }

        public override void PostLateUpdate()
        {
            Occupancy();
            if(pendingThrow&&Time.time>swapUntil)Launch();
            if(pendingSnap&&Time.time>swapUntil){pendingSnap=false;if(Snap())Broadcast(true);}
            if(hintUntil>0&&Time.time>=hintUntil)Hint(0f);
            if (returning)
            {
                float t = Time.time - releaseTime;
                if (t >= .46f) { Restore(); return; }
                if (t >= .36f) { if (body.gameObject.activeSelf) body.gameObject.SetActive(false); return; }
                float k = Mathf.Clamp01((t - .055f) / .305f);
                body.localScale = Vector3.one * (startScale * Mathf.Max(.002f, 1f - k*k*(3f-2f*k)));
                float s = t / .36f;
                body.localPosition = startOffset + transform.InverseTransformVector(fly * (s*(2f-s)));
                return;
            }
            if (!held) return;
            Sample();
            if(!vr){_Wheel(Input.GetAxisRaw("Mouse ScrollWheel"));return;}
            if (!pulling) return;
            if (Networking.LocalPlayer.GetPickupInHand(left ? VRC_Pickup.PickupHand.Right :
                VRC_Pickup.PickupHand.Left) != null) { pulling = false; return; }
            float d = Vector3.Distance(Hand(left), Hand(!left));
            float target = _Ratio(startScale, startDistance, d);
            float next = Mathf.Lerp(scale, target, 1f - Mathf.Exp(-Time.deltaTime * 22f));
            Resize(next, anchor - gripPoint * next);
            Broadcast(false);
        }

        private void ResetVisuals()
        {
            held = false;
            pulling = false;
            returning = false;
            pendingThrow=false;pendingSnap=false;swapUntil=-1f;Hint(0f);
            wall = homeWall;
            Resize(1f, Vector3.zero);
            rim.sharedMaterial = enamel;
            body.gameObject.SetActive(true);
            hit.enabled = !seated;
            pickup.pickupable = !seated;
        }

        private void Restore()
        {
            if (Networking.IsOwner(gameObject))
            {
                motion.FlagDiscontinuity();
                transform.SetPositionAndRotation(home.position, home.rotation);
            }
            ResetVisuals();
            Broadcast(true);
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            // 持ち主が替わっても大きさは戻さない(全員同じ大きさのまま。戻すのは片づけの時だけ)
            if (Utilities.IsValid(player) && player.isLocal) return;
            held = false;
            pulling = false;
        }

        public void _ToRest()
        {
            if (held && Networking.IsOwner(gameObject)) pickup.Drop();
            Restore();
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.12
