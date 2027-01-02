using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.osakigameengine.us
{
    // OGE 標準の記念撮影カードと直近結果のログ(最大10件・筐体ごと・全員同期・途中参加対応)の VR の出口。

    // ここは ①ログを持って同期する ②データの行 940〜1021 に書く(_WriteRow。ゲームの出口が毎回呼ぶ)
    // ③席から降ろす・画面に触れて閉じる・透明な当たり判定、という VR だけの仕事。
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class OgePhotoBoard : UdonSharpBehaviour
    {
        public const int MaxLogs = 10, MaxStats = 6, NameLen = 20, Base = OgePanel.RowPhoto;

        public OgeDeck deck;
        public GameObject dismissObj;
        public GameObject logPanelObj;
        public GameObject[] rowObjs;
        // OGE の字の札。ゲームの画面の素材の _OgeText に入れる
        public Texture textAtlas;

        // 直近結果のログ(0 が最新)
        private int logCount;
        private string[] logNames = new string[MaxLogs];
        // 得点は 10 桁を超えるので double(OgePhotoOs._Result が上の桁と下 6 桁に分けて渡す。行に書く時は _Pack が分ける)
        private double[] logScores = new double[MaxLogs];
        private double[] logBests = new double[MaxLogs];
        private int[] logMetas = new int[MaxLogs];
        private int[] logDays = new int[MaxLogs];
        private int[] logTimes = new int[MaxLogs];
        private int[] logStats = new int[MaxLogs * MaxStats];
        private int[] logStatCounts = new int[MaxLogs];
        private int[] logGlyphs = new int[MaxLogs * NameLen];

        // 記録の番号(人の番号と、その人の何回目か)と、並び順(大きいほど新しい。持ち主が決める)。どの順で何度届いても同じ並びになる
        private int[] logIds = new int[MaxLogs];
        private int[] logNos = new int[MaxLogs];
        private bool[] logWait = new bool[MaxLogs]; // 本人の記録で、まだ持ち主から返っていない
        private int results;

        private int activeIndex = -1;
        private int cardId; // 出すカードの記録の番号。0 = 出さない。記録がまだ届いていなければ、届いた時に出る
        // カードを出した本人だけ、降りた後もジャンプ・トリガーで閉じられる。
        private bool localCard;
        private bool listOpen;
        private int focusRow = -1;
        private int pressedRow = -1;
        private bool initialized;
        private int[] win; // 窓の今(中身は OgePhotoOs の口で聞く)
        private string glyphChars;

        private void InitOnce()
        {
            if (initialized) return;
            initialized = true;
            glyphChars = OgeTextMap.Chars();
            if (dismissObj != null) dismissObj.SetActive(false);
            if (logPanelObj != null) logPanelObj.SetActive(false);
            if (textAtlas != null && deck != null && deck.bus != null && deck.bus.screen != null)
                foreach (var m in deck.bus.screen.sharedMaterials) // submesh ごとの材質全部へ
                    if (m != null) m.SetTexture("_OgeText", textAtlas);
        }

        private void Start()
        {
            InitOnce();
        }

        public bool _IsShowing() { return activeIndex >= 0; }
        // 観戦の札とログ有無を1回の外部呼び出しで返す
        public int _MenuState() { return (logCount > 0 ? 1 : 0) | (activeIndex >= 0 ? 2 : 0) | (listOpen ? 4 : 0); }
        public bool _HasLogs() { return logCount > 0; }
        public int _LogCount() { return logCount; }

        // 窓の切り替えと指し先は OS が決める。欄を渡して頼み、TakeWin で指し行と押し行を受け取る
        private void LoadWin()
        {
            if (win == null) win = new int[OgePhotoOs._WinSize()];
            OgePhotoOs._WinSet(win, activeIndex >= 0, listOpen, activeIndex, focusRow, pressedRow);
        }
        private void TakeWin()
        {
            focusRow = OgePhotoOs._Focus(win);
            pressedRow = OgePhotoOs._Pressed(win);
        }

        // ゲームの出口が画面のデータを送る前に毎回呼ぶ。
        public void _WriteRow(Color[] row)
        {
            if (row == null || row.Length < OgePanel.RowPhoto + OgePanel.RowPhotoRows) return;
            InitOnce();
            int view = activeIndex >= 0 ? 2 : listOpen ? 1 : 0;
            int ray = listOpen && deck != null ? deck._PanelFocus() : -2;
            int focus = ray == -2 ? focusRow : ray;
            if (view == 0) { row[Base] = new Color(0f, logCount, focus, pressedRow); return; }
            // 並べ方は OgePhotoOs._Pack。変わった時だけ作り直し、毎回は写すだけ
            if (shotOld || shotView != view || shotCard != activeIndex || shotFocus != focus || shotPressed != pressedRow)
            {
                shotOld = false; shotView = view; shotCard = activeIndex; shotFocus = focus; shotPressed = pressedRow;
                OgePhotoOs._Pack(pack, view, logCount, focus, pressedRow, activeIndex, logScores, logBests, logMetas, logDays, logTimes, logStatCounts, logStats, logGlyphs);
                for (int i = 0; i < shot.Length; i++) { int k = i * 4; shot[i] = new Color(pack[k], pack[k + 1], pack[k + 2], pack[k + 3]); }
            }
            System.Array.Copy(shot, 0, row, Base, shot.Length);
        }
        private float[] pack = new float[OgePanel.RowPhotoFloats];
        private Color[] shot = new Color[OgePanel.RowPhotoRows];
        private bool shotOld = true;
        private int shotView, shotCard, shotFocus, shotPressed;


        public void _StoreResult(int[] result, int[] stats)
        {
            var lp = Networking.LocalPlayer;
            if (!Utilities.IsValid(lp)) return; // ワールドを出る途中
            InitOnce();
            string name = CleanName(lp.displayName);
            System.DateTime now = System.DateTime.Now;
            string extra = OgePhotoOs._Day(now.Year, now.Month, now.Day) + "," + OgePhotoOs._Clock(now.Hour, now.Minute);
            for (int k = 0; k < stats.Length && k < MaxStats; k++) extra += "," + stats[k];
            // 本人のログは通信を待たず先に確定。Owner の配信で同じ結果を二度積まない。
            double score = OgePhotoOs._PhotoScore(result), best = OgePhotoOs._PhotoBest(result);
            results = (results + 1) & 4095;
            int id = (lp.playerId << 12) | results;
            int no = OgePhotoOs._LogNo(logNos, logCount, 0);
            bool judge = Networking.IsOwner(gameObject);
            Put(id, no, name, score, best, OgePhotoOs._PhotoMark(result), extra, !judge);
            if (judge) SendEntry(Find(id));
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetRecord), id, no, name, score, best, OgePhotoOs._PhotoMark(result), extra);
            Repaint();
        }

        // 結果画面の「記念撮影」(index=0) またはログ一覧からカードを表示する。
        public void _ShowPhoto(int index)
        {
            InitOnce();
            LoadWin();
            if (!OgePhotoOs._AskShow(win, logCount, index)) return;
            listOpen = OgePhotoOs._InList(win);
            if (logPanelObj != null) logPanelObj.SetActive(false);
            localCard = true;
            cardId = logIds[index];
            activeIndex = index;
            if (dismissObj != null) dismissObj.SetActive(!OgeExit.IsLocalVr());
            Repaint();
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetShowCard), cardId);
        }

        // 画面に触れてタイトルへ戻す / 次の人が座った時にカードを閉じる。
        public void _DismissCard()
        {
            InitOnce();
            if (activeIndex < 0) return;
            // 自分の画面は、持ち主の返事を待たずに閉じる(持ち主の端末が黙っていると、カードが残って次に座れない)
            cardId = 0;
            activeIndex = -1;
            HideCard();
            Repaint();
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetShowCard), 0);
        }

        // ログ一覧の開閉(タイトルや空席の「記念撮影」札から呼ぶ)。
        public void _ToggleList()
        {
            InitOnce();
            LoadWin();
            bool turned = OgePhotoOs._AskTab(win, logCount);
            TakeWin();
            if (!turned) return;
            listOpen = OgePhotoOs._InList(win);
            if (logPanelObj != null) logPanelObj.SetActive(false);   // 古い uGUI の一覧の板は使わない(一覧は画面に描く。デスクトップの人にだけ灰色の板が浮いていた)
            Repaint();
        }

        public void _CloseList()
        {
            if (!listOpen) return;
            listOpen = false;
            if (logPanelObj != null) logPanelObj.SetActive(false);
            Repaint();
        }

        // 完全リセット時(カードを閉じて一覧も閉じる)
        public void _OnFullReset()
        {
            InitOnce();
            listOpen = false;
            if (logPanelObj != null) logPanelObj.SetActive(false);
            cardId = 0;
            if (activeIndex >= 0)
            {
                activeIndex = -1;
                HideCard();
            }
            Repaint();
        }

        // ログ一覧の行
        public void _Pick0() { PickLog(0); }
        public void _Pick1() { PickLog(1); }
        public void _Pick2() { PickLog(2); }
        public void _Pick3() { PickLog(3); }
        public void _Pick4() { PickLog(4); }
        public void _Pick5() { PickLog(5); }
        public void _Pick6() { PickLog(6); }
        public void _Pick7() { PickLog(7); }
        public void _Pick8() { PickLog(8); }
        public void _Pick9() { PickLog(9); }

        public int _FocusRow() { return focusRow; }
        public void _SetFocusRow(int row) { focusRow = row; Repaint(); }

        // 選んだ行が替わったか(音は OgeGame が鳴らす)
        public bool _ListPoint(int point)
        {
            LoadWin();
            if (!OgePhotoOs._Point(win, point, -1)) return false;
            TakeWin();
            Repaint();
            return OgePhotoOs._Moved(win);
        }

        private void PickLog(int idx)
        {
            if (deck != null && deck.game != null)
            {
                deck.game._PointPress(idx);
                return;
            }
            int act = OgePhotoOs._Pick(idx, logCount);
            if (OgePhotoOs._PickCloses(act)) { _CloseList(); return; }
            if (OgePhotoOs._PickOpens(act)) _ShowPhoto(idx);
        }

        // ---- ネットワーク同期 (Owner が正、全員へ配信、遅刻者には 2.5 秒後に再送) ----
        // 送り主は見ない(結果を送った直後に部屋を出た人は CallingPlayer が取れない)。誰の記録かは id に入っている
        [NetworkCallable(6)]
        public void NetRecord(int id, int no, string playerName, double score, double best, int meta, string extra)
        {
            if (!Networking.IsOwner(gameObject)) return;
            InitOnce();
            // 本人の方が新しい記録を知っている事がある(持ち主が入ったばかり)。大きい方の続きにする
            if (Find(id) < 0) Put(id, OgePhotoOs._LogNo(logNos, logCount, no), playerName, score, best, meta, extra, false);
            SendEntry(Find(id));
        }

        private void SendEntry(int i)
        {
            if (i < 0) return;
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(NetPushEntry), logIds[i], logNos[i], logNames[i] ?? "", logScores[i], logBests[i], logMetas[i], Extra(i));
        }

        // 新しい記録も、途中参加への送り直しも、これ 1 つ
        [NetworkCallable(6)]
        public void NetPushEntry(int id, int no, string playerName, double score, double best, int meta, string extra)
        {
            var from = NetworkCalling.CallingPlayer;
            if (!Utilities.IsValid(from) || !Networking.IsOwner(from, gameObject)) return;
            InitOnce();
            Put(id, no, playerName, score, best, meta, extra, false);
            Repaint();
        }

        [NetworkCallable(4)]
        public void NetShowCard(int id)
        {
            if (!Networking.IsOwner(gameObject)) return;
            InitOnce();
            if (Find(id) < 0) id = 0;
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(NetCardState), id);
        }

        [NetworkCallable(4)]
        public void NetCardState(int id)
        {
            var from = NetworkCalling.CallingPlayer;
            if (!Utilities.IsValid(from) || !Networking.IsOwner(from, gameObject)) return;
            InitOnce();
            cardId = id;
            activeIndex = Find(id);
            if (activeIndex >= 0) OpenCard();
            else HideCard();
            Repaint();
        }

        private void OpenCard()
        {
            LoadWin();
            OgePhotoOs._AskShow(win, logCount, activeIndex);
            listOpen = OgePhotoOs._InList(win);
            if (logPanelObj != null) logPanelObj.SetActive(false);
            if (dismissObj != null) dismissObj.SetActive(!OgeExit.IsLocalVr());
            SetOverlayUiHidden();
        }

        public override void OnPlayerJoined(VRCPlayerApi p)
        {
            if (!Utilities.IsValid(p) || p.isLocal) return;
            if (!Networking.IsOwner(gameObject)) return;
            if (logCount > 0 || activeIndex >= 0) SendCustomEventDelayedSeconds(nameof(_ResyncLateJoin), 2.5f);
        }

        // 持ち主が替わった: 前の持ち主から返ってこなかった自分の記録を、新しい持ち主へ送り直す(同じ番号なので二度は積まれない)
        public override void OnOwnershipTransferred(VRCPlayerApi p)
        {
            for (int i = logCount - 1; i >= 0; i--)
            {
                if (!logWait[i]) continue;
                SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetRecord), logIds[i], logNos[i], logNames[i] ?? "", logScores[i], logBests[i], logMetas[i], Extra(i));
            }
        }

        public void _ResyncLateJoin()
        {
            if (!Networking.IsOwner(gameObject)) return;
            for (int i = 0; i < logCount; i++) SendEntry(i);
            if (activeIndex >= 0) SendCustomNetworkEvent(NetworkEventTarget.All, nameof(NetCardState), cardId);
        }

        private string Extra(int i)
        {
            string s = logDays[i] + "," + logTimes[i];
            for (int k = 0; k < logStatCounts[i]; k++) s += "," + logStats[i * MaxStats + k];
            return s;
        }


        private void HideCard()
        {
            localCard = false;
            if (dismissObj != null) dismissObj.SetActive(false);
            LoadWin();
            SetOverlayUiHidden();
        }

        private void Repaint()
        {
            if (deck != null && deck.game != null) deck.game.SendCustomEvent("_RefreshUi");
        }

        private void SetOverlayUiHidden()
        {
            var sp = transform.parent != null ? transform.parent.Find("Speaker") : null;
            bool playable = deck != null && deck.game != null;
            if (sp != null) sp.gameObject.SetActive(OgePhotoOs._SpeakerShown(win, playable && deck.mine));
            if (!playable) return;
            var opts = deck.game._Options();
            if (opts == null) return;
            bool band = OgePhotoOs._BandHidden(win);
            if (opts.bar != null && band) opts.bar.SetActive(false);
            if (opts.guide != null && OgePhotoOs._GuideHidden(win)) opts.guide.SetActive(false);
            if (!band) opts._LayoutControls(); // 戻した帯の札の並べ直し
        }

        private int Find(int id) { return OgePhotoOs._LogFind(logIds, logCount, id); }

        private void CopyEntry(int from, int to)
        {
            logIds[to] = logIds[from];
            logNos[to] = logNos[from];
            logWait[to] = logWait[from];
            logNames[to] = logNames[from];
            logScores[to] = logScores[from];
            logBests[to] = logBests[from];
            logMetas[to] = logMetas[from];
            logDays[to] = logDays[from];
            logTimes[to] = logTimes[from];
            logStatCounts[to] = logStatCounts[from];
            for (int k = 0; k < MaxStats; k++) logStats[to * MaxStats + k] = logStats[from * MaxStats + k];
            for (int k = 0; k < NameLen; k++) logGlyphs[to * NameLen + k] = logGlyphs[from * NameLen + k];
        }

        // 記録を並び順の所へ入れる。同じ番号の記録は 1 つだけ。あふれた古い物は入れない
        private void Put(int id, int no, string playerName, double score, double best, int meta, string extra, bool wait)
        {
            int at = OgePhotoOs._LogPlace(logIds, logNos, logCount, id, no); // 古い記録を抜いた後の並びでの所。-1 は同じ番号・同じ順
            int old = Find(id);
            if (at < 0) { logWait[old] = wait; return; }
            shotOld = true;
            if (old >= 0)
            {
                for (int i = old; i < logCount - 1; i++) CopyEntry(i + 1, i);
                logCount--;
            }
            if (at < MaxLogs)
            {
                logCount = OgePhotoOs._LogKeep(logCount + 1);
                for (int i = logCount - 1; i > at; i--) CopyEntry(i - 1, i);
                logIds[at] = id;
                logNos[at] = no;
                logWait[at] = wait;
                StoreEntry(at, playerName, score, best, meta, extra);
            }
            // 出しているカードは、並びが変わっても同じ記録を指す
            bool shown = activeIndex >= 0;
            activeIndex = Find(cardId);
            if (OgePhotoOs._CardGone(shown, activeIndex)) { cardId = 0; HideCard(); }
            else if (OgePhotoOs._CardCame(shown, activeIndex)) OpenCard();
        }

        private void StoreEntry(int slot, string playerName, double score, double best, int meta, string extra)
        {
            shotOld = true;
            string name = CleanName(playerName);
            logNames[slot] = name;
            logScores[slot] = score;
            logBests[slot] = best;
            logMetas[slot] = meta;
            string[] parts = string.IsNullOrEmpty(extra) ? new string[0] : extra.Split(new char[] { ',' });
            int v;
            logDays[slot] = parts.Length > 0 && int.TryParse(parts[0], out v) ? v : 0;
            logTimes[slot] = parts.Length > 1 && int.TryParse(parts[1], out v) ? v : 0;
            int n = Mathf.Clamp(parts.Length - 2, 0, MaxStats);
            logStatCounts[slot] = n;
            for (int k = 0; k < MaxStats; k++) logStats[slot * MaxStats + k] = k < n && int.TryParse(parts[k + 2], out v) ? v : 0;
            // 名前を字の札の番号にする(+1。0 で終わり。無い字は ?)
            if (glyphChars == null) glyphChars = OgeTextMap.Chars();
            int unknown = glyphChars.IndexOf('?');
            for (int k = 0; k < NameLen; k++)
            {
                int g = 0;
                if (k < name.Length)
                {
                    int idx = glyphChars.IndexOf(name[k]);
                    g = (idx < 0 ? unknown : idx) + 1;
                }
                logGlyphs[slot * NameLen + k] = g;
            }
        }

        // 空の時の名前は OS が字の番号で返す
        private static string DefaultName()
        {
            string s = "";
            for (int i = 0; OgePhotoOs._NoName(i) != 0; i++) s += ((char)OgePhotoOs._NoName(i)).ToString();
            return s;
        }

        private static string CleanName(string s)
        {
            if (string.IsNullOrEmpty(s)) return DefaultName();
            int[] codes = new int[s.Length];
            for (int i = 0; i < codes.Length; i++) codes[i] = s[i];
            int n = OgePhotoOs._NameTidy(codes, codes.Length);
            if (n == 0) return DefaultName();
            string name = "";
            for (int i = 0; i < n; i++) name += ((char)codes[i]).ToString();
            return name;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
