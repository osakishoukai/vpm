using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class DrinkLadle : UdonSharpBehaviour
    {
        [Tooltip("椀の中心")]
        public Transform bowl;
        [Tooltip("汲んだスープの面")]
        public Renderer soup;
        public DrinkTable table;
        [Tooltip("液面の絵のある飲み物の番号と、その時の面の材質(鍋のスープの面と同じ物)。無い飲み物は plainMat を液の色に塗る")]
        public int[] surfIds;
        public Material[] surfMats;
        public Material plainMat;
        [Tooltip("椀のまわりのこの半径で鍋・器を探す(m)")]
        public float radius = 0.04f;
        [Tooltip("器の口は椀のこの高さ下まで探す(m)。傾けた時は tiltReach まで")]
        public float reachDown = 0.14f;
        public float tiltReach = 0.35f;
        [Tooltip("椀の口の向きがこれより寝たら、傾けたと見る(口の向きの上向き成分)")]
        public float tiltUp = 0.45f;
        [Tooltip("1 回でよそう量(器いっぱい = 1)")]
        public float amount = 1f;
        [Tooltip("鍋のスープの面・器の口の層")]
        public int mouthLayer = 17;
        [Tooltip("放してからこの秒数で元の場所へ戻る")]
        public float returnSeconds = 30f;
        public AudioSource audioSource;
        [Tooltip("汲む・よそう時の音(注ぐ音の頭だけ鳴らす)")]
        public AudioClip pourClip;
        public float pourSeconds = 1.2f;
        [Tooltip("椀を鍋のスープに入れた時の音(チャポン)")]
        public AudioClip dipClip;

        private int holdId = -1;
        private VRCPickup pickup;
        private VRCObjectSync objectSync;
        private MaterialPropertyBlock mpb;
        private float lastTry = -10f;
        private int dropSerial, pendingSerial, soundSerial;
        private bool inPot;
        private float lastDip = -10f;

        private void Start()
        {
            pickup = (VRCPickup)GetComponent(typeof(VRCPickup));
            objectSync = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));
            Show();
        }

        private void Show()
        {
            if (soup == null) return;
            bool on = holdId >= 0;
            if (soup.gameObject.activeSelf != on) soup.gameObject.SetActive(on);
            if (!on) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            Material m = null;
            if (surfIds != null && surfMats != null)
                for (int i = 0; i < surfIds.Length && i < surfMats.Length; i++) if (surfIds[i] == holdId) m = surfMats[i];
            if (m != null)
            {
                soup.sharedMaterial = m;
                mpb.Clear();
                soup.SetPropertyBlock(mpb);
                return;
            }
            if (plainMat != null) soup.sharedMaterial = plainMat;
            if (table == null || !table.Has(holdId)) return;
            Vector3 sg = table.sigma[holdId];
            Color c = Color.Lerp(new Color(Mathf.Exp(-sg.x), Mathf.Exp(-sg.y), Mathf.Exp(-sg.z), 1f), Color.white, Mathf.Min(table.scat[holdId] * 0.5f, 0.3f));
            soup.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            soup.SetPropertyBlock(mpb);
        }

        private void Sound()
        {
            if (audioSource == null || pourClip == null) return;
            audioSource.clip = pourClip;
            audioSource.time = 0f;
            audioSource.Play();
            soundSerial++;
            SendCustomEventDelayedSeconds(nameof(_StopSound), pourSeconds);
        }

        public void _StopSound()
        {
            soundSerial--;
            if (soundSerial <= 0 && audioSource != null) { soundSerial = 0; audioSource.Stop(); }
        }

        private void Update()
        {
            if (pickup == null || !pickup.IsHeld || pickup.currentPlayer == null || !pickup.currentPlayer.isLocal) return;
            if (bowl == null || Time.time - lastTry < 0.15f) return;
            lastTry = Time.time;
            Vector3 p = bowl.position;

            DrinkSoupPot potIn = null;
            Collider[] cs = Physics.OverlapSphere(p, radius, 1 << mouthLayer, QueryTriggerInteraction.Collide);
            for (int i = 0; i < cs.Length; i++)
            {
                if (cs[i] == null) continue;
                DrinkSoupPot pot = cs[i].GetComponent<DrinkSoupPot>();
                if (pot == null || !pot.IsOpen()) continue;
                potIn = pot;
                break;
            }
            bool entered = potIn != null && !inPot;
            inPot = potIn != null;
            if (holdId < 0)
            {
                if (potIn == null) return;
                lastTry = Time.time + 0.6f;
                SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Scoop), potIn.drinkId);
                return;
            }
            if (entered) { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Dip)); return; }
            bool tilted = bowl.up.y < tiltUp;
            Collider[] ms = Physics.OverlapCapsule(p, p + Vector3.down * (tilted ? tiltReach : reachDown), tilted ? radius * 1.5f : radius, 1 << mouthLayer, QueryTriggerInteraction.Collide);
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i] == null) continue;
                DrinkMouth m = ms[i].GetComponent<DrinkMouth>();
                if (m == null || m.vessel == null || m.vessel.GetVolume() >= 0.98f) continue;
                lastTry = Time.time + 0.6f;
                SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Pour), ms[i].transform.position);
                return;
            }

            if (tilted)
            {
                lastTry = Time.time + 0.6f;
                SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Dump));
            }
        }

        [NetworkCallable]
        public void Net_Scoop(int id)
        {
            holdId = id;
            Show();
            Dip();
        }

        public void Net_Dip() { Dip(); }

        private void Dip()
        {
            if (audioSource == null || Time.time - lastDip < 0.3f) return;
            lastDip = Time.time;
            if (dipClip != null) audioSource.PlayOneShot(dipClip, 0.9f); else Sound();
        }

        public void Net_Dump()
        {
            if (holdId < 0) return;
            holdId = -1;
            Show();
            Sound();
        }

        [NetworkCallable]
        public void Net_Pour(Vector3 at)
        {
            int id = holdId;
            holdId = -1;
            Show();
            if (id < 0) return;
            Sound();
            Collider[] ms = Physics.OverlapSphere(at, 0.1f, 1 << mouthLayer, QueryTriggerInteraction.Collide);
            DrinkVessel best = null;
            float bd = 1e9f;
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i] == null) continue;
                DrinkMouth m = ms[i].GetComponent<DrinkMouth>();
                if (m == null || m.vessel == null) continue;
                float d = (ms[i].transform.position - at).sqrMagnitude;
                if (d < bd) { bd = d; best = m.vessel; }
            }
            if (best != null) best.ReceivePour(id, amount, false);
        }

        public override void OnPickup() { dropSerial++; }

        public override void OnDrop()
        {
            dropSerial++;
            pendingSerial = dropSerial;
            SendCustomEventDelayedSeconds(nameof(_ReturnCheck), returnSeconds);
        }

        public void _ReturnCheck()
        {
            if (pendingSerial != dropSerial || pickup == null || pickup.IsHeld) return;
            if (Networking.IsOwner(gameObject) && objectSync != null) objectSync.Respawn();
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。vpm.reset から)</summary>
        public void _ToRest() { Net_Respawn(); }

        public void Net_Respawn()
        {
            holdId = -1;
            Show();
            if (pickup != null && pickup.IsHeld) pickup.Drop();
            if (Networking.IsOwner(gameObject) && objectSync != null) objectSync.Respawn();
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player == null || player.isLocal || holdId < 0 || !Networking.IsOwner(gameObject)) return;
            SendCustomEventDelayedSeconds(nameof(_Resend), 3f + Random.Range(0f, 2f));
        }

        public void _Resend()
        {
            if (Networking.IsOwner(gameObject) && holdId >= 0) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Net_Scoop), holdId);
        }
    }
}