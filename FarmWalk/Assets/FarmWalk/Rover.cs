using UnityEngine;

namespace FarmWalk
{
 [RequireComponent(typeof(CharacterController))]
 public sealed class Rover : MonoBehaviour
 {
    public Campus campus;
    public Camera view;
    public Material suit;
    public CharacterController body;
    public bool ThirdPerson {get;private set;}
    public bool Modal {get;private set;}
    public int OpenStation {get;private set;} = -1;
    public int NearStation {get;private set;}=-1;
    public bool[] Visits {get;private set;}
    public bool MapVisible {get;private set;}=true;
    public bool TestMode {get;private set;}
    public float FrameMs {get;private set;}
    public float Yaw {get;private set;}
    public float Pitch {get;private set;}=0;
    public Vector3 Checkpoint {get;private set;}
    Transform avatar, leftLeg,rightLeg,leftArm,rightArm;
    Renderer[] costume;
    float vy, anim; Vector3 lastOnGround;
    static readonly float DefaultYaw=-17f;

    public void Begin(Campus root, Vector3 spawn)
    {
       body=GetComponent<CharacterController>();
       body.height=1.72f; body.radius=.29f; body.center=new Vector3(0,.86f,0);
       body.stepOffset=.30f;body.slopeLimit=51f;body.skinWidth=.035f;body.minMoveDistance=0;
       Visits=new bool[root.stops.Length];
       TestMode=System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-campus-self-test");
       Checkpoint=spawn;lastOnGround=spawn;
       Teleport(spawn,DefaultYaw);
       ConstructAvatar();
       SetThird(false);
       SetLock(!TestMode);
    }
    void SetLock(bool value)
    {
        if(TestMode)return;
        Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!value;
    }
    public void Teleport(Vector3 point,float yaw)
    {
        body.enabled=false;transform.position=point+Vector3.up*.08f;body.enabled=true;
        Physics.SyncTransforms();
        Yaw=yaw;Pitch=0;vy=0;lastOnGround=point;
    }
    public void SetThird(bool third){ThirdPerson=third;if(avatar)avatar.gameObject.SetActive(third);}
    public bool Interact(int i)
    {
        if(i<0||i>=campus.stops.Length||Vector3.Distance(campus.stops[i],transform.position)>2.75f)return false;
        OpenStation=i;Modal=true;Visits[i]=true;Checkpoint=campus.stops[i];SetLock(false);return true;
    }
    public void CloseStation(){Modal=false;OpenStation=-1;SetLock(true);}
    void Update()
    {
        if(!campus.ready)return;
        FrameMs=Mathf.Lerp(FrameMs,Time.unscaledDeltaTime*1000,.06f);
        if(TestMode)return;
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(Modal){CloseStation();return;}
            SetLock(Cursor.lockState==CursorLockMode.None);return;
        }
        if(Modal)return;
        if(Cursor.lockState!=CursorLockMode.Locked)
        {
            if(Input.GetMouseButtonDown(0))SetLock(true);
            return;
        }
        if(Input.GetKeyDown(KeyCode.V))SetThird(!ThirdPerson);
        if(Input.GetKeyDown(KeyCode.Tab)) MapVisible=!MapVisible;
        if(Input.GetKeyDown(KeyCode.R)) Teleport(Checkpoint,DefaultYaw);
        Yaw+=Input.GetAxisRaw("Mouse X")*2.4f;
        Pitch=Mathf.Clamp(Pitch-Input.GetAxisRaw("Mouse Y")*2.2f,-73f,76f);
        int nearest=-1; float dist=2.65f;
        for(int i=0;i<campus.stops.Length;i++)
        {
           float d=Vector3.Distance(campus.stops[i],transform.position);
           if(d<dist){nearest=i;dist=d;}
        }
        NearStation=nearest;
        if(Input.GetKeyDown(KeyCode.E)&&Interact(NearStation))return;
        Vector2 input=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
        Step(input,Input.GetKey(KeyCode.LeftShift),Input.GetKeyDown(KeyCode.Space),Time.deltaTime);
    }
    public CollisionFlags Step(Vector2 input,bool fast,bool jump,float dt)
    {
        dt=Mathf.Min(dt,.035f);
        transform.rotation=Quaternion.Euler(0,Yaw,0);
        var dir=transform.rotation*new Vector3(input.x,0,input.y);
        if(dir.sqrMagnitude>1f)dir.Normalize();
        if(body.isGrounded){vy=jump?4.85f:-2.6f;lastOnGround=transform.position;}
        vy=Mathf.Max(-30f,vy-15f*dt);
        var flags=body.Move((dir*(fast?5.7f:3.35f)+Vector3.up*vy)*dt);
        if((flags&CollisionFlags.Above)!=0&&vy>0)vy=0;
        if(transform.position.y<-4.5f)Teleport(Checkpoint,DefaultYaw);
        if(avatar&&avatar.gameObject.activeSelf)
        {
            anim+=dt*(fast?12:8);
            float lift=dir.magnitude*Mathf.Sin(anim)*(fast?43:28);
            leftLeg.localRotation=Quaternion.Euler(lift,0,0);rightLeg.localRotation=Quaternion.Euler(-lift,0,0);
            leftArm.localRotation=Quaternion.Euler(-lift*.65f,0,0);rightArm.localRotation=Quaternion.Euler(lift*.65f,0,0);
        }
        return flags;
    }
    void LateUpdate()
    {
        if(!campus.ready)return;
        PoseView();
    }
    public void PoseView()
    {
        var turn=Quaternion.Euler(Pitch,Yaw,0);
        Vector3 eye=transform.position+Vector3.up*1.58f;
        if (!ThirdPerson)
        {
            campus.splats.NearViewFadeDistance = 0;
            view.transform.SetPositionAndRotation(eye, turn);
            return;
        }
        Vector3 delta = turn * new Vector3(.58f, .62f, -2.85f);
        float dst=delta.magnitude;
        if(Physics.SphereCast(eye,.16f,delta/dst,out var hit,dst,Campus.GroundMask|Campus.BarrierMask,QueryTriggerInteraction.Ignore))
            delta=delta.normalized*Mathf.Max(.25f,hit.distance-.10f);
        // Scanned foliage has no collider and can otherwise fill the view at very short range.
        campus.splats.NearViewFadeDistance = Mathf.Min(2.15f, delta.magnitude * .8f);
        var thirdPersonLook = Quaternion.Euler(Mathf.Min(Pitch + 10f, 82f), Yaw, 0);
        view.transform.SetPositionAndRotation(eye + delta, thirdPersonLook);
    }
    static Transform Joint(Transform p,string name,Vector3 at)
    {
        var t=new GameObject(name).transform;t.SetParent(p,false);t.localPosition=at;return t;
    }
    void Piece(Transform p,PrimitiveType shape,Vector3 at,Vector3 scale,Color color)
    {
        var g=GameObject.CreatePrimitive(shape);g.transform.SetParent(p,false);
        g.transform.localPosition=at;g.transform.localScale=scale;
        var c=g.GetComponent<Collider>();c.enabled=false; Destroy(c);
        var r=g.GetComponent<Renderer>(); r.sharedMaterial=suit;
        var mp=new MaterialPropertyBlock();mp.SetColor("_Color",color);r.SetPropertyBlock(mp);
    }
    void ConstructAvatar()
    {
        avatar=Joint(transform,"Campus guide avatar",Vector3.zero);
        Color jacket=new Color(.16f,.28f,.22f),dark=new Color(.13f,.16f,.16f), khaki=new Color(.23f,.27f,.25f), pale=new Color(.67f,.48f,.35f);
        Piece(avatar,PrimitiveType.Capsule,new Vector3(0,1.11f,0),new Vector3(.43f,.30f,.30f),jacket);
        Piece(avatar,PrimitiveType.Sphere,new Vector3(0,1.59f,0.015f),new Vector3(.23f,.25f,.22f),pale);
        Piece(avatar,PrimitiveType.Sphere,new Vector3(0,1.67f,-.035f),new Vector3(.241f,.13f,.23f),dark);
        Piece(avatar,PrimitiveType.Cube,new Vector3(0,1.16f,-.18f),new Vector3(.29f,.34f,.12f),new Color(.73f,.54f,.24f));
        leftLeg=Joint(avatar,"Left leg",new Vector3(-.127f,.82f,0));
        rightLeg=Joint(avatar,"Right leg",new Vector3(.127f,.82f,0));
        leftArm=Joint(avatar,"Left arm",new Vector3(-.277f,1.37f,0));
        rightArm=Joint(avatar,"Right arm",new Vector3(.277f,1.37f,0));
        foreach(var node in new[]{leftLeg,rightLeg})
        {
            Piece(node,PrimitiveType.Capsule,new Vector3(0,-.355f,0),new Vector3(.16f,.38f,.17f),khaki);
            Piece(node,PrimitiveType.Cube,new Vector3(0,-.75f,.04f),new Vector3(.18f,.11f,.28f),dark);
        }
        foreach(var node in new[]{leftArm,rightArm})
        {
            Piece(node,PrimitiveType.Capsule,new Vector3(0,-.235f,0),new Vector3(.135f,.255f,.135f),jacket);
            Piece(node,PrimitiveType.Sphere,new Vector3(0,-.48f,0),new Vector3(.105f,.12f,.10f),pale);
        }
    }
 }
}
