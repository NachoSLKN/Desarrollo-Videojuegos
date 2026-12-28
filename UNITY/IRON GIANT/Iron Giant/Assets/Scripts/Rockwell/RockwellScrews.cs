using UnityEngine;
using System.Collections.Generic;

// A jittered grid gives each region a chance to spawn pickups, even far from town.
[DefaultExecutionOrder(120)]
public sealed class RockwellScrews : MonoBehaviour
{
    [SerializeField] GameObject screwPrefab;
    [SerializeField] RockwellPlayerRig rig;
    [SerializeField] Terrain ground;
    List<Transform> screws=new();
    readonly HashSet<Vector2Int> trunks=new();
    readonly System.Random random=new();
    Transform batch;
    Vector3 origin;
    float next;
    float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());

#if UNITY_EDITOR
    void OnEnable()
    {
        if(!batch || screws.Count>0)return;
        foreach(Transform pickup in batch)screws.Add(pickup);
        foreach(var placed in FindObjectsByType<RooftopLift>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            screws.Add(placed.transform);
        if(StoryArchive.Replay==null && !screws.Exists(s=>s.name=="Blue shop rooftop screw"))
            PlaceShopScrew();
    }
#endif

    void Start()
    {
        if(!screwPrefab || !ground || !rig || (StoryArchive.Replay!=null && StoryArchive.Replay!="rooftop"))return;
        var coast=FindFirstObjectByType<RockwellCoastalScenery>();
        if(!coast)return;
        origin=coast.TownCenter;
        // Include hand-placed instances before creating the scattered population.
        var modelMesh = screwPrefab.GetComponent<MeshFilter>().sharedMesh;
        foreach (var mesh in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (mesh.sharedMesh != modelMesh || !mesh.name.StartsWith("Screw") ||
                mesh.name.Contains("Workshop") || mesh.GetComponent<ScrapPickup>()) continue;
            var holder = new GameObject("Placed screw").transform;
            holder.SetParent(mesh.transform.parent, false);
            holder.position = mesh.GetComponent<Renderer>().bounds.center;
            mesh.transform.SetParent(holder,true);
            holder.gameObject.AddComponent<RooftopLift>();
            screws.Add(holder);
        }
        if(PlaceShopScrew())return;
        if(StoryArchive.Replay=="rooftop"){StoryArchive.ExitReplay();return;}
        batch=new GameObject("Scattered screws").transform;
        batch.SetParent(transform,false);
        foreach(var grove in FindObjectsByType<RockwellForest>(FindObjectsSortMode.None))
            foreach(var tree in grove.trees)trunks.Add(Vector2Int.RoundToInt(new Vector2(tree.x,tree.z)));
        var size=ground.terrainData.size;
        Vector3 min=ground.transform.position-origin;
        Physics.SyncTransforms();
        for(int x=0;x<11;x++)
        for(int z=0;z<14;z++)
            Scatter(min.x+size.x*x/11,min.z+size.z*z/14,size.x/11,size.z/14);
        for(int x=0;x<6;x++)
        for(int z=0;z<5;z++)Scatter(-175+35*x,-54+28*z,35,28);
        trunks.Clear();
    }

    bool PlaceShopScrew()
    {
        var shop=GameObject.Find("Rockwell Heights 30");
        if(shop && shop.TryGetComponent<Collider>(out var cap))
        {
            Vector3 point=cap.bounds.center;
            point.y=cap.bounds.max.y+.77f;
            if(!screws.Exists(s=>Vector3.Distance(s.position,point)<4))
            {
                var rooftop=SpawnScrew(point,transform);
                rooftop.name="Blue shop rooftop screw";
                var lift=rooftop.gameObject.AddComponent<RooftopLift>();
                if(StoryArchive.Replay=="rooftop")
                {
                    StartCoroutine(lift.Replay(rig));
                    return true;
                }
            }
        }
        return false;
    }

    void Scatter(float left,float bottom,float width,float depth)
    {
        for(int attempt=0;attempt<24;attempt++)
        {
            float x=left+Range(2,width-2), z=bottom+Range(2,depth-2);
            if(x>RockwellCoastalScenery.Shore(z)-3 || RockwellCoastalScenery.LakeRadius(x,z)<1.17f)continue;
            var cell=Vector2Int.RoundToInt(new Vector2(x,z));
            bool blocked=false;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)blocked|=trunks.Contains(cell+new Vector2Int(i,j));
            if(blocked)continue;
            var point=origin+new Vector3(x,0,z);
            var col=ground.GetComponent<TerrainCollider>();
            if(!col.Raycast(new Ray(point+Vector3.up*125,Vector3.down),out var hit,180) || hit.normal.y<.89f || hit.point.y<origin.y-.5f)continue;
            point=hit.point+Vector3.up*(RockwellCoastalScenery.SnowDepth(x,z)>0?1.12f:.86f);
            if(Physics.CheckSphere(point,.55f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            if(screws.Exists(s=>(s.position-point).sqrMagnitude<64))continue;
            SpawnScrew(point,batch).gameObject.SetActive(false);
            return;
        }
    }

    Transform SpawnScrew(Vector3 point,Transform parent)
    {
            var holder=new GameObject("Screw pickup").transform;
            holder.SetParent(parent,false);holder.position=point;
            var model=Instantiate(screwPrefab,holder,false);
            var renderer=model.GetComponentInChildren<Renderer>();
            model.transform.localPosition=Vector3.zero;
            model.transform.localScale*=1.24f/Mathf.Max(.001f,renderer.bounds.size.magnitude);
            model.transform.position+=point-renderer.bounds.center;

            screws.Add(holder);
            return holder;
    }

    [SerializeField] Texture2D screwIcon;
    TownResponse response;
    readonly List<Transform> nearby=new();

    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || !screwIcon || !batch || !batch.gameObject.activeInHierarchy ||
            !rig || rig.IsCinematic || Time.timeScale<=0 || AnnieDiner.Busy || ForestChapter.Active ||
            SeaPrologue.Active || StoryArchive.Replay!=null)return;
        var cam=Camera.main;
        if(!cam)return;
        var tint=GUI.color;
        float size=Mathf.Clamp(Screen.height*.046f,24,64);
        foreach(var screw in nearby)
        {
            if(!screw || !screw.gameObject.activeInHierarchy)continue;
            var point=cam.WorldToScreenPoint(screw.position+Vector3.up*1.04f);
            if(point.z<cam.nearClipPlane || point.x<0 || point.x>Screen.width || point.y<0 || point.y>Screen.height)continue;
            float w=size*Mathf.Lerp(1,.63f,Mathf.InverseLerp(6,42,point.z));
            var rect=new Rect(point.x-w*.5f,Screen.height-point.y-w*.5f-3*Mathf.Sin(Time.time*3),w,w);
            GUI.color=new Color(.05f,.025f,.02f,.84f);
            GUI.DrawTexture(new Rect(rect.x+2,rect.y+2,w,w),screwIcon,ScaleMode.ScaleToFit);
            GUI.color=Color.white;
            GUI.DrawTexture(rect,screwIcon,ScaleMode.ScaleToFit);
        }
        GUI.color=tint;
    }

    void Update()
    {
        if(!batch || !rig || !rig.Giant || !CurrencyManager.Instance)return;
        bool playing=!rig.IsCinematic && !ForestChapter.Active && !SeaPrologue.Active;
        if(batch.gameObject.activeSelf!=playing)batch.gameObject.SetActive(playing);
        if(!playing || Time.time<next)return;
        nearby.Clear();
        next=Time.time+.07f;
        var actor=rig.IsHogarth?rig.Hogarth:rig.Giant;
        if(!actor.activeInHierarchy || !actor.TryGetComponent<CharacterController>(out var controller) || !controller.enabled)return;
        var bounds=controller.bounds;
        for(int i=screws.Count-1;i>=0;i--)
        {
            var screw=screws[i];
            if (!screw) { screws.RemoveAt(i); continue; }
            if (!rig.IsHogarth && screw.TryGetComponent<RooftopLift>(out _)) continue;
            float distance=(screw.position-actor.transform.position).sqrMagnitude;
            if(screw.gameObject.activeSelf!=(distance<90*90))screw.gameObject.SetActive(distance<90*90);
            if(distance>90*90)continue;
            screw.localRotation=Quaternion.Euler(0,Time.time*95+i*28,0);
            if(bounds.SqrDistance(screw.position)>.55f)
            {
                if(bounds.SqrDistance(screw.position)<=16f){
                    var eye=bounds.center+Vector3.up*(bounds.extents.y*.55f);
                    if(!Physics.Linecast(eye,screw.position+Vector3.up*.25f,out var obstruction,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                       || obstruction.transform.IsChildOf(screw))nearby.Add(screw);
                }
                continue;
            }
            screws.RemoveAt(i);
            CurrencyManager.Instance.AddScrap(10);
            if(!response)response=FindFirstObjectByType<TownResponse>();
            if(response)response.ScrewCollected();
            if(rig.IsHogarth)actor.GetComponent<HogarthMovement>().PlayPickup();
            RockwellComicEffects.Scrap(screw.position);
            if(!screw.TryGetComponent<RooftopLift>(out var lift) || !lift.Collect())
                Destroy(screw.gameObject);
        }
    }
}
