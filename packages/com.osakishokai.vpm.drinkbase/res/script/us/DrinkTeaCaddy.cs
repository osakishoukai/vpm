using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.drinkbase.us
{
    // 茶缶: 持って傾けると蓋が外れて茶葉が出る。takesLeaves の器(急須)の上で出すと、その器から出るお茶が drinkId に変わる。
    // 葉と蓋は各自の手元で(同期で動く缶の傾きから)、お茶が変わるのは缶の持ち主が決めて全員へ送る。遅れて来た人には器が中身を送る
    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class DrinkTeaCaddy : UdonSharpBehaviour
    {
        [Tooltip("DrinkTable の飲み物の番号(この缶のお茶)")]
        public int drinkId;
        [Tooltip("茶葉の出る口(缶の口の中心)")]
        public Transform mouth;
        [Tooltip("缶の蓋(茶葉を出している間は外す)")]
        public GameObject lid;
        [Tooltip("茶葉の粒")]
        public ParticleSystem leaves;
        [Tooltip("茶葉の音(繰り返し)")]
        public AudioSource audioSource;
        [Tooltip("この角度(度。立てた所から)を超えて傾けると茶葉が出る")]
        public float startAngle = 80f;
        [Tooltip("口の真下のこの深さ(m)までの器に入る")]
        public float reach = 0.4f;
        [Tooltip("口の真下からこの半径(m)の内の器に入る")]
        public float radius = 0.05f;
        [Tooltip("器の上でこの秒数出すと、お茶が変わる")]
        public float seconds = 0.4f;
        [Tooltip("器の口の層")]
        public int mouthLayer = 17;

        private VRCPickup pickup;
        private bool on;
        private DrinkVessel pot;
        private float over;

        private void Start()
        {
            pickup = (VRCPickup)GetComponent(typeof(VRCPickup));
            if (leaves != null) { var em = leaves.emission; em.enabled = false; }
            if (audioSource != null) { audioSource.loop = true; audioSource.volume = 0f; }
        }

        private void Update()
        {
            bool want = pickup != null && pickup.IsHeld && Vector3.Angle(transform.up, Vector3.up) > startAngle - (on ? 8f : 0f);
            if (want != on) SetOn(want);
            if (audioSource != null && (on || audioSource.isPlaying))
            {
                audioSource.volume = Mathf.MoveTowards(audioSource.volume, on ? 0.6f : 0f, Time.deltaTime * 5f);
                if (audioSource.volume > 0.001f && !audioSource.isPlaying) audioSource.Play();
                else if (audioSource.volume <= 0.001f && audioSource.isPlaying) audioSource.Stop();
            }
            if (!on) return;
            if (leaves != null && mouth != null) leaves.transform.SetPositionAndRotation(mouth.position, mouth.rotation);

            DrinkVessel v = FindPot();
            if (v != pot) { LeavePot(); pot = v; if (pot != null) pot.OpenForLeaves(this); }
            if (pot == null) return;
            over += Time.deltaTime;
            if (over < seconds || !Networking.IsOwner(gameObject)) return;
            over = -1f;
            _Brew(pot);
        }

        /// <summary>この缶のお茶にする(全員)。振りかけた時に呼ばれる</summary>
        public void _Brew(DrinkVessel v)
        {
            if (v != null && v.takesLeaves && !v.IsOnly(drinkId)) v.SendCustomNetworkEvent(NetworkEventTarget.All, nameof(DrinkVessel.Net_Leaves), drinkId);
        }

        private void SetOn(bool b)
        {
            on = b;
            if (lid != null) lid.SetActive(!b);
            if (leaves != null)
            {
                var em = leaves.emission; em.enabled = b;
                ParticleSystemRenderer r = leaves.GetComponent<ParticleSystemRenderer>();
                if (b && r != null && !r.enabled) r.enabled = true;
                if (b) leaves.Play(); else leaves.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (!b) LeavePot();
        }

        private void LeavePot()
        {
            over = 0f;
            if (pot != null) pot.CloseForLeaves(this);
            pot = null;
        }

        private void OnDisable() { if (on) SetOn(false); }

        private DrinkVessel FindPot()
        {
            if (mouth == null) return null;
            Vector3 p = mouth.position;
            Collider[] hits = Physics.OverlapCapsule(p, p + Vector3.down * reach, radius, 1 << mouthLayer, QueryTriggerInteraction.Collide);
            DrinkVessel best = null;
            float bd = 1e9f;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                DrinkMouth m = hits[i].GetComponent<DrinkMouth>();
                if (m == null || m.vessel == null || !m.vessel.takesLeaves) continue;
                Vector3 d = hits[i].transform.position - p;
                if (d.y > 0f) continue;
                d.y = 0f;
                if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = m.vessel; }
            }
            return best;
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。vpm.reset から)</summary>
        public void _ToRest()
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (pickup != null && pickup.IsHeld) pickup.Drop();
            VRCObjectSync os = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));
            if (os != null) os.Respawn();
        }

        public void RequestRespawn() { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Respawn)); }
        public void Net_Respawn() { _ToRest(); }
    }
}
