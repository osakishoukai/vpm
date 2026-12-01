using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class DrinkTap : UdonSharpBehaviour
    {
        [Tooltip("注ぐ滴(DrinkPourer が付いている)")]
        public ParticleSystem stream;
        [Tooltip("注ぎ口の先")]
        public Transform spout;
        [Tooltip("レバー(原点が回る軸)")]
        public Transform lever;
        [Tooltip("ビール(手前に倒す)の時のレバーの回り(ローカルの X 軸の角度)")]
        public float leverOpenAngle = -35f;
        [Tooltip("レバーを回す軸(lever のローカル。ビールサーバーは X 軸で倒す、蛇口のノブは Y 軸で回す)")]
        public Vector3 leverAxis = Vector3.right;
        [Tooltip("泡(奥へ倒す)の時のレバーの回り")]
        public float leverFoamAngle = 25f;
        [Tooltip("押しボタン(ドリンクバー)は、開けた時にこの分だけ動く(lever の親の空間。回さない時は leverOpenAngle = 0)")]
        public Vector3 leverSlide = Vector3.zero;
        public AudioSource pourSource;
        [Tooltip("開けっぱなしを自動で閉める秒数")]
        public float autoClose = 15f;

        private bool open;
        private bool foamMode;
        private float openedAt;
        private Quaternion leverClosed;
        private Vector3 leverClosedPos;
        private float leverT;

        [HideInInspector] public Color beerColor = new Color(0.98f, 0.78f, 0.3f, 1f);

        private void Start()
        {
            if (lever != null) { leverClosed = lever.localRotation; leverClosedPos = lever.localPosition; }
            if (stream != null) { var em = stream.emission; em.enabled = false; }
        }

        public override void Interact() { Press(false); }

        public void Press(bool foam)
        {

            string ev = open ? nameof(Net_Close) : nameof(Net_Beer);
            SendCustomNetworkEvent(NetworkEventTarget.All, ev);
        }

        public void Net_Beer() { foamMode = false; SetOpen(true); }
        public void Net_Foam() { foamMode = true; SetOpen(true); }
        public void Net_Close() { SetOpen(false); }

        private void SetOpen(bool on)
        {
            var pr = stream != null ? stream.GetComponent<DrinkPourer>() : null;
            if (pr != null) { pr.topOnly = foamMode; pr.Paint(pr.drinkId); }
            if (on == open) { openedAt = Time.time; return; }
            open = on;
            openedAt = Time.time;
            if (stream == null) return;
            var em = stream.emission; em.enabled = on;
            var r = stream.GetComponent<ParticleSystemRenderer>();
            if (on && r != null && !r.enabled) r.enabled = true;
            if (on) stream.Play(); else stream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Update()
        {

            if (!open && leverT <= 0f && (pourSource == null || (!pourSource.isPlaying && pourSource.volume <= 0.001f))) return;
            if (open && Time.time - openedAt > autoClose) SetOpen(false);
            leverT = Mathf.MoveTowards(leverT, open ? 1f : 0f, Time.deltaTime * 5f);
            if (lever != null)
            {
                lever.localRotation = leverClosed * Quaternion.AngleAxis((foamMode ? leverFoamAngle : leverOpenAngle) * leverT, leverAxis);
                lever.localPosition = leverClosedPos + leverSlide * leverT;
            }
            if (stream != null && spout != null) stream.transform.SetPositionAndRotation(spout.position, Quaternion.LookRotation(Vector3.down, spout.forward));
            if (pourSource != null)
            {
                pourSource.volume = Mathf.MoveTowards(pourSource.volume, open ? 0.6f : 0f, Time.deltaTime * 3f);
                if (pourSource.volume > 0.001f && !pourSource.isPlaying) pourSource.Play();
                else if (pourSource.volume <= 0.001f && pourSource.isPlaying) pourSource.Stop();
            }
        }
    }
}
