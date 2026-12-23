using UdonSharp;

namespace com.osakishokai.osakigameengine.us
{
    // 盤のボタン(Canvas の Button.onClick → SendCustomEvent("_Push")。指した・外れたは EventTrigger から _Enter・_Exit)。
    // kind 0 = 駒の上の板(id は OgeBoard が入れる)、1 = 座る(id = 席)、2 = 立つ、3 = 配り直し、4 = 駒でない手(id = 手の番号)
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OgeBoardKey : UdonSharpBehaviour
    {
        public OgeBoard board;
        public int kind;
        public int id=-1;

        public void _Push(){board._Push(kind,id);}
        public void _Enter(){if(kind==0)board._Hover(id);}
        public void _Exit(){if(kind==0)board._Hover(-1);}
    }
}
