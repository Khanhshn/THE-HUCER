using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using static HucerSettings;

// Entry point for the second night in H1. Balance is handed off by the bedroom.
public sealed partial class Scene06Boundary : MonoBehaviour
{
    public static int Balance { get; internal set; }
    public Scene02Story night;
    public WorldInteractable[] finds,locks;
    public Transform[] lockHinges;
    public WorldInteractable tray;
    public GameObject held,shadow,offerings;
    float showTableUntil;
    public Material[] wrappers;
    public AudioClip[] sounds;
    public Light[] hallLights,roomLights;
    public int snackPrice=250000;
    public const int PencilPrice=1000000;
    public static readonly string[] Main={"drawing_01","drawing_02","drawing_03","drawing_04","drawing_05","drawing_06","student_card","pencil","eraser"};
    public static readonly int[] Locked={404,207,603};
    public static readonly string[] Bars={"bar30","bar50","bar100"};
    static readonly int[] Recovery={30,50,100};
    [Serializable] public class Progress
    {
        public int money,opened,events,ritual,stop=1,floor=1,direction=1;
        public bool climbing,paid;
        public Vector3 ghost;
        public string equipped,hint;
        public Progress Copy()=>(Progress)MemberwiseClone();
    }
    Progress data;
    MinhPlayerController Player=>night.player;
    bool Has(string id)=>Player.Inventory.Contains(id);
    public int Money=>data.money;
    public int Collected=>Main.Count(Has);
    public bool Complete=>Main.All(Has);
    public bool InRitual=>data!=null && data.ritual>0 && !Finished;
    public bool Finished=>data!=null && data.ritual==6;
    public bool PanelOpen=>shop!=0 || InRitual;
    public int Shop=>shop;
    int shop;
    float until;
    string toast;
    AudioSource fx;

    internal static bool Valid(Scene02Story.State state,string[] items)
    {
        var p=state.search;
        return p!=null && items!=null && p.money>=0 && p.money<=3000000 && p.opened>=0 && p.opened<8 &&
            p.ritual>=0 && p.ritual<=6 && p.floor>=1 && p.floor<=6 && p.stop>=0 && p.stop<=3 &&
            (p.direction==1 || p.direction==-1) && p.ghost.sqrMagnitude<15000 &&
            (p.ritual==0 || Main.All(items.Contains)) && (string.IsNullOrEmpty(p.equipped) || items.Contains(p.equipped)) &&
            (state.phase==Scene02Story.Phase.Waking || state.phase==Scene02Story.Phase.Explore || state.phase==Scene02Story.Phase.Caught);
    }
    internal Progress Capture()
    {
        var p=data.Copy();
        p.equipped=Player.HeldItem;
        p.ghost=night.spirit.position;
        if(Archiving)
        {
            p.floor=1;p.stop=1;p.direction=1;p.climbing=false;p.ghost=Origin;
            if(Sees(p.ghost,transform.position))p.ghost=new Vector3(-6.4f,-14.38f,-35.1f);
        }
        return p;
    }
    internal void Resume(Scene02Story.State state)
    {
        StopAllCoroutines();
        ResetRelease();
        data=state?.search.Copy()??new Progress{money=Balance,ghost=Origin,hint="start"};
        if(state==null)Player.Collect("flashlight");
        shop=0;until=0;
        fx=GetComponent<AudioSource>();
        fx.Stop();
        shadow.SetActive(false);
        foreach(var l in hallLights.Concat(roomLights))l.enabled=true;
        SetDoors();
        StartPatrol();
        Player.Equip(state==null || (string.IsNullOrEmpty(data.equipped) && Player.flashlight && Player.flashlight.enabled) ? "flashlight" : data.equipped);
        if(InRitual) PanelControl(true);
        if(data.ritual==5)StartCoroutine(Release());
        showTableUntil=0;
        offerings.SetActive(data.ritual>0);
        SetDeparture(Finished);
    }
    internal bool Unlocked(int index)=>(data.opened & (1<<index))!=0;
    void SetDoors()
    {
        for(int i=0;i<lockHinges.Length;i++)
            lockHinges[i].rotation=Quaternion.Euler(0,Unlocked(i/4)?(i%2==0?-87:87):0,0);
        for(int i=0;i<locks.Length;i++)
        {
            bool closed=!Unlocked(i/2);
            locks[i].available=closed;
            locks[i].GetComponent<BoxCollider>().enabled=closed;
        }
    }
    internal bool Interact(WorldInteractable item)
    {
        if(PanelOpen || night.CurrentPhase!=Scene02Story.Phase.Explore)return false;
        int index=Array.IndexOf(locks,item);
        if(index>=0)
        {
            int door=index/2;
            if(Unlocked(door))return false;
            string key="key_"+Locked[door];
            if(Has(key) && Player.HeldItem!=key)
            {
                Say(Text("Nhấn Tab và chọn chìa ","Press Tab and equip key ")+Locked[door]+Text(" trước khi mở cửa."," before unlocking."));
                return false;
            }
            if(Player.HeldItem!=key || !Player.Consume(key))
            {
                Say(Text("Cần chìa khóa ","Requires key ")+Locked[door]+Text(" · Phòng nghỉ giáo viên tầng "," · Staff room, floor ")+(5-door));
                return false;
            }
            data.opened|=1<<door;
            SetDoors();Sound(6);
            Say(Text("Đã mở phòng ","Unlocked room ")+Locked[door]);
            return true;
        }
        switch(item.itemId)
        {
            case "c6_vm3":case "c6_vm5":
                shop=item.itemId=="c6_vm3"?3:5;until=0;PanelControl(true);return true;
            case "c6_ritual":
                if(Finished)return false;
                if(!Complete){Say(Text("Còn thiếu  ·  ","Missing  ·  ")+string.Join(", ",Main.Where(id=>!Has(id)).Select(Name)));return false;}
                data.ritual=1;PanelControl(true);
                offerings.SetActive(true);showTableUntil=Time.time+1.25f;
                Sound(5);return true;
            case "c6_clue": data.hint="start";Say(Hint("start"));return true;
            default:return false;
        }
    }
    internal bool CanTake(string id)
    {
        if(Has(id))return false;
        if(Player.Inventory.Count>=RadialInventoryHUD.SlotCount){Say(Text("Ba lô đầy. Dùng một thanh đồ ăn trước.","Backpack full. Eat a snack first."));return false;}
        return id!="pencil" || data.paid;
    }
    internal void Taken(string id)
    {
        data.hint=id;
        Say(Text("Đã nhặt  ·  ","Collected  ·  ")+Name(id));
        switch(id)
        {
            case "drawing_01": Once(0);break;
            case "drawing_02": Once(1);break;
            case "student_card": Once(2);break;
            case "drawing_03": Once(3);break;
            case "drawing_04": Once(5);break;
            case "drawing_05": Once(6);break;
            case "drawing_06": Once(7);break;
            case "eraser": Once(8);break;
            default:Sound(6);break;
        }
    }
    internal static int Roll(int number)=>number<60?0:number<90?1:2;
    bool Fail(string message){Say(message);return false;}
    internal bool Buy(bool pencil,bool coin=false)
    {
        if(shop==0 || Player.IsPaused || HucerMainMenu.BlocksInput)return false;
        if(pencil && (shop!=3 || data.paid || Has("pencil")))return false;
        if(Player.Inventory.Count>=RadialInventoryHUD.SlotCount)return Fail(Text("Ba lô đầy","Backpack full"));
        int price=pencil?PencilPrice:snackPrice;
        if(coin && (!pencil || !Has("coin")))return Fail(Text("Thiếu đồng vàng","No gold coin"));
        if(!coin && Money<price)return Fail(Text("Không đủ tiền","Not enough money"));
        if(pencil)
        {
            if(coin && !Player.Consume("coin"))return false;
            data.paid=true;tray.available=true;tray.gameObject.SetActive(true);
            data.hint="tray";
            Say(Text("Bút chì đã rơi xuống khay. Nhìn xuống và nhấn E.","Look down and press E at the tray."));
        }
        else
        {
            int k=Roll(UnityEngine.Random.Range(0,100));
            if(!Player.Collect(Bars[k]))return false;
            Equip(Bars[k]);
            Say(Name(Bars[k])+Text("  ·  Chuột trái để ăn","  ·  Click to eat"));
        }
        if(!coin)data.money-=price;
        if(shop==3)Once(4);else Sound(6);
        ClosePanel();
        return true;
    }
    internal bool Equip(string id)
    {
        return id!=null && Player.Equip(id);
    }
    internal void UpdateHand()
    {
        int k=Array.IndexOf(Bars,Player.HeldItem);
        held.SetActive(k>=0);
        if(k>=0)held.GetComponentInChildren<MeshRenderer>().sharedMaterial=wrappers[k];
    }
    internal bool Eat()
    {
        int k=Array.IndexOf(Bars,Player.HeldItem);
        if(k<0 || !Player.Consume(Player.HeldItem))return false;
        var stamina=Player.Stamina;
        stamina.Restore(stamina.Remaining+SprintStamina.Capacity*Recovery[k]/100f,false,0);
        Player.ShowRecovery();
        Sound(8);Say(Text("Hồi thể lực  +","Stamina  +")+Recovery[k]+"%");
        return true;
    }
    void PanelControl(bool active)
    {
        Player.GameplayInputEnabled=!active;
        Cursor.lockState=active?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=active;
        if(active)held.SetActive(false);else UpdateHand();
    }
    internal bool ClosePanel()
    {
        if(shop==0)return false;
        shop=0;PanelControl(false);return true;
    }
    void Say(string words){toast=words;until=Time.time+3.4f;}
    void Sound(int i){if(fx && sounds[i])fx.PlayOneShot(sounds[i],.78f);}
    void Once(int bit)
    {
        int mask=1<<bit;
        if((data.events & mask)!=0)return;
        data.events|=mask;
        if(bit==0 || bit==6)StartCoroutine(Flicker(bit==0?hallLights:roomLights));
        if(bit==5)StartCoroutine(Flash());
        int[] cue={6,0,1,2,3,7,6,4,5};
        Sound(cue[bit]);
    }
    IEnumerator Flicker(Light[] lamps)
    {
        for(int i=0;i<6;i++)
        {
            foreach(var l in lamps) l.enabled=i%2==1;
            yield return new WaitForSeconds(i==2?.43f:.09f);
        }
    }
    IEnumerator Flash()
    {
        var cam=Player.view.transform;
        var ahead=Vector3.ProjectOnPlane(cam.forward,Vector3.up).normalized;
        var at=cam.position+ahead*2.35f;
        at.y=transform.position.y;
        shadow.gameObject.SetActive(true);
        for(float t=0;t<.62f;t+=Time.deltaTime)
        {
            shadow.transform.position=at+cam.right*Mathf.Lerp(-1,1,t/.62f);
            yield return null;
        }
        shadow.SetActive(false);
    }
}
