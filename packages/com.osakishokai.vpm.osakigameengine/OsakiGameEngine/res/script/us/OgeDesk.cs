
using UdonSharp;
namespace com.osakishokai.osakigameengine.us
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OgeDesk : UdonSharpBehaviour
    {
        public int seats = 2;
        public int[] who = new int[8];
        public int version = 0;
        public int due = -1;
        public int from = 0;
        public int seenVer = -1;
        public int asked = -1;
        public int askWait = 0;
        public int mend = 0;
        public int mendNeed = 0;
        public int mendHave = 0;
        public int quiz = -1;
        public int quizAge = 0;
        public int quizLeast = 0;
        public int quizMost = 0;
        public int[] quizMight = new int[8];
        public int[] quizWorth = new int[8];
        public int[] quizKey = new int[8];
        public int quizAt = -1;
        public int turnAge = 0;
        public int turnSeq = -1;
        public void _Open(int seats) {
            this.seats = seats;
            for (int s = 0; s < 8; s++) this.who[s] = 0;
        }
        public void _OpenDesk(int seats, int id) {
            this._Open(seats);
            this.who[0] = id;
            this.quiz = -1;
        }
        public int _SeatOf(int id) {
            for (int s = 0; s < this.seats; s++) if (id > 0 && this.who[s] == id) return s;
            return -1;
        }
        public bool _Sit(int id, int seat) {
            if (id <= 0 || seat < 0 || seat >= this.seats || this.who[seat] != 0) return false;
            this._Leave(id);
            this.who[seat] = id;
            return true;
        }
        public bool _Leave(int id) {
            int seat = this._SeatOf(id);
            if (seat < 0) return false;
            this.who[seat] = 0;
            return true;
        }
        public int awayAge = 0;
        public bool _Away(int id, double far) {
            if (this._SeatOf(id) < 0 || far <= 2) {
                this.awayAge = 0;
                return false;
            }
            if (++this.awayAge < 180) return false;
            this.awayAge = 0;
            return true;
        }
        public bool _Accept(int id, int seq, int nowSeq, int turn) {
            return this.mend == 0 && seq == nowSeq && turn >= 0 && this._SeatOf(id) == turn;
        }
        public bool _CpuTurn(int turn) {
            return turn >= 0 && turn < this.seats && this.who[turn] == 0;
        }
        public bool _Ask(int seq) {
            if (this.asked == seq && this.askWait > 0) return false;
            this.asked = seq;
            this.askWait = 60;
            return true;
        }
        public void _Need(int frames) {
            if (this.due < 0 || frames < this.due) this.due = frames;
        }
        public bool _Clock(bool clogged) {
            if (this.askWait > 0) this.askWait--;
            if (this.mend > 1) this.mend--;
            if (this.due > 0) this.due--;
            if (this.due != 0 || clogged || this.mend > 0) return false;
            this.due = -1;
            this.version++;
            return true;
        }
        public bool _Fresh(int owner, int sender, int version) {
            if (sender != owner) return false;
            if (sender == this.from && version <= this.seenVer) return false;
            this.from = sender;
            this.seenVer = version;
            return true;
        }
        public void _Take(int id) {
            this.version = this.seenVer < this.version ? this.version : this.seenVer;
            this.from = id;
            this.quiz = -1;
            this.mend = 120;
            this.mendNeed = 0;
            this.mendHave = 0;
            for (int s = 0; s < this.seats; s++) if (this.who[s] > 0 && this.who[s] != id) this.mendNeed |= 1 << s;
            this._Need(0);
        }
        public void _Hand(int seat) {
            this.mendHave |= 1 << seat;
        }
        public bool _Mended() {
            return this.mend > 0 && ((this.mendNeed & this.mendHave) == this.mendNeed || this.mend == 1);
        }
        public int _JudgeStep(bool asking, int seq, int least, int most, int turn, int late, bool held) {
            this.quizAt = -1;
            if (!asking) {
                if (this.turnSeq != seq) {
                    this.turnSeq = seq;
                    this.turnAge = 0;
                } else if (turn >= 0 && late > 0 && this.turnAge <= late) this.turnAge++;
                return this._CpuTurn(turn) || late > 0 && this.turnAge > late && !held ? 4 : 3;
            }
            if (this.quiz != seq) this._Quiz(seq, least, most);
            this.quizAt = this._QuizNext();
            if (this.quizAt >= 0) return 1;
            this.quizAt = this._QuizCpu();
            return this.quizAt >= 0 ? 2 : 0;
        }
        public void _Quiz(int no, int least, int most) {
            this.quiz = no;
            this.quizAge = 0;
            this.quizLeast = least;
            this.quizMost = most;
            for (int s = 0; s < 8; s++) {
                this.quizMight[s] = s < this.seats ? -1 : 0;
                this.quizWorth[s] = -1;
                this.quizKey[s] = -1;
            }
        }
        public int _QuizNext() {
            for (int s = 0; s < this.seats; s++) if (this.quiz >= 0 && this.quizMight[s] < 0) return s;
            return -1;
        }
        public void _QuizMight(int seat, int might) {
            this.quizMight[seat] = might;
        }
        public int _QuizCpu() {
            for (int s = 0; s < this.seats; s++) if (this.quiz >= 0 && this.who[s] == 0 && this.quizMight[s] > 0 && this.quizWorth[s] < 0) return s;
            return -1;
        }
        public bool _QuizSay(int seat, int key, int worth) {
            if (this.quiz < 0 || seat < 0 || seat >= this.seats || worth < 0 || this.quizWorth[seat] >= 0) return false;
            this.quizWorth[seat] = worth;
            this.quizKey[seat] = key;
            return true;
        }
        public bool _QuizWait(int seat, int no) {
            return this.quiz >= 0 && this.quiz == no && seat >= 0 && seat < this.seats && this.quizMight[seat] > 0 && this.quizWorth[seat] < 0;
        }
        public int _QuizSeat(int id, int no) {
            if (this.mend != 0 || this.quiz < 0 || no != this.quiz) return -1;
            int seat = this._SeatOf(id);
            return seat >= 0 && this.quizWorth[seat] < 0 ? seat : -1;
        }
        public bool _QuizDone() {
            if (this.quiz < 0 || this.mend != 0) return false;
            this.quizAge++;
            if (this.quizAge < this.quizLeast || this._QuizNext() >= 0) return false;
            int top = 1;
            for (int s = 0; s < this.seats; s++) if (this.quizWorth[s] > top) top = this.quizWorth[s];
            if (this.quizAge < this.quizMost) for (int s = 0; s < this.seats; s++) if (this.quizWorth[s] < 0 && this.quizMight[s] >= top) return false;
            this.quiz = -1;
            return true;
        }
    }
}
