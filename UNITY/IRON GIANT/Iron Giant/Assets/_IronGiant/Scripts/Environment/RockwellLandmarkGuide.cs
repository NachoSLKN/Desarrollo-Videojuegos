using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


[DefaultExecutionOrder(900)]
public sealed class RockwellLandmarkGuide : MonoBehaviour
{
    private const float HalfWidth = 141f;
    private const float IconWidth = 48f;
    private const float WorldRange = 46f;
    private readonly List<Marker> landmarks = new(3);
    private readonly List<Marker> compassOrder = new(3);
    private RectTransform strip;
    private RockwellPlayerRig rig;

    private sealed class Marker
    {
        public Transform Anchor;
        public SpriteRenderer World;
        public RawImage Pointer;
        public float BearingOffset;
        public float scale=1, pulse, rise;
        public bool aligned;
        public bool Workshop;
    }

    public void Build(Canvas overlay, RockwellPlayerRig player, Transform lighthouse,
        Texture2D lighthouseArt, Transform railBreak, Texture2D railArt,
        Transform scrapyard, Texture2D scrapyardArt)
    {
        rig = player;
        if (overlay)
        {
            strip = Plate("Rockwell landmark compass", overlay.transform, new Vector2(HalfWidth*2f,32f),
                new Color(.13f,.10f,.12f,.72f));
            strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(.5f,1f);
            strip.anchoredPosition = new Vector2(0f,-18f);
            RectTransform line = Plate("Compass center",strip,new Vector2(2f,22f),new Color(.97f,.88f,.72f,.68f));
            line.anchoredPosition = new Vector2(0,-16f);
        }
        Create("Lighthouse waypoint",lighthouse,lighthouseArt);
        Create("Rail break waypoint",railBreak,railArt);
        Create("Dean's scrapyard waypoint",scrapyard,scrapyardArt,true);
        Create("Annie's Diner waypoint",AnnieDiner.Entrance,Resources.Load<Texture2D>("AnniesDinerWaypoint"));
    }

    private void Create(string name, Transform anchor, Texture2D art,bool workshop=false)
    {
        if (!anchor || !art) return;
        var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform,false);
        renderer.transform.position = anchor.position+Vector3.up*3f;
        renderer.transform.localScale = Vector3.one*3.1f;
        renderer.sprite = Sprite.Create(art,new Rect(0,0,art.width,art.height),new Vector2(.5f,.5f),art.width);
        renderer.enabled=false;
        RawImage pointer = null;
        if (strip)
        {
            pointer = new GameObject(name).AddComponent<RawImage>();
            pointer.transform.SetParent(strip,false);
            pointer.rectTransform.anchorMin=pointer.rectTransform.anchorMax=new Vector2(.5f,1f);
            pointer.rectTransform.sizeDelta=new Vector2(IconWidth,29f);
            pointer.rectTransform.anchoredPosition = new Vector2(0f,-16f);
            pointer.texture=art;
            pointer.raycastTarget=false;
        }
        var marker = new Marker { Anchor=anchor, World=renderer, Pointer=pointer, Workshop=workshop };
        landmarks.Add(marker);
        if (pointer) compassOrder.Add(marker);
    }

    private static RectTransform Plate(string name, Transform parent, Vector2 size, Color tint)
    {
        var image = new GameObject(name).AddComponent<Image>();
        image.transform.SetParent(parent,false);
        image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,1f);
        image.rectTransform.sizeDelta=size;
        image.color=tint;
        image.raycastTarget=false;
        return image.rectTransform;
    }

    private void LateUpdate()
    {
        var camera=Camera.main;
        bool show=!AnnieDiner.Inside && camera && Time.timeScale>0f && (!rig || !rig.IsCinematic) && !SeaPrologue.Active && !ForestChapter.Active;
        if (strip && strip.gameObject.activeSelf!=show) strip.gameObject.SetActive(show);
        Vector3 forward=show ? Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up) : Vector3.forward;
        foreach (var marker in landmarks)
        {
            bool visible = marker.Anchor && marker.Anchor.gameObject.activeInHierarchy;
            if (marker.Pointer) marker.Pointer.enabled = visible;
            if (!show || !visible)
            {
                marker.World.enabled=false;
                continue;
            }
            Vector3 delta=marker.Anchor.position-camera.transform.position;
            float distance=delta.magnitude;
            float opacity=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(marker.Workshop ? 110f : WorldRange,28f,distance)) *
                Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2f,5f,distance));
            marker.World.enabled=opacity>.01f;
            marker.World.color=new Color(1f,1f,1f,opacity);
            marker.World.transform.SetPositionAndRotation(marker.Anchor.position+Vector3.up*(marker.Workshop?9f:3f),camera.transform.rotation);
            if (!marker.Pointer) continue;
            Vector3 flat=Vector3.ProjectOnPlane(delta,Vector3.up);
            float bearing=Vector3.SignedAngle(forward,flat,Vector3.up);
            float angle=Mathf.Abs(bearing);
            bool aligned=angle<(marker.aligned?10f:6f);
            if(aligned && !marker.aligned)marker.pulse=1;
            marker.aligned=aligned;
            marker.pulse=Mathf.Max(0,marker.pulse-Time.deltaTime*2.7f);
            float bounce=Mathf.Sin(marker.pulse*Mathf.PI);
            marker.rise=Mathf.MoveTowards(marker.rise,aligned?1:0,Time.deltaTime*7);
            marker.scale=1+.15f*marker.rise+.14f*bounce;
            marker.Pointer.rectTransform.localScale=Vector3.one*marker.scale;
            marker.World.transform.localScale=Vector3.one*(3.1f*marker.scale);
            marker.BearingOffset=Mathf.Clamp(bearing/76f,-1f,1f)*(HalfWidth-IconWidth*.5f-3f);
            marker.Pointer.color=new Color(1f,1f,1f,Mathf.Abs(bearing)<=76f?1f:.68f);
        }
        if (show) KeepIconsApart();
    }

    private void KeepIconsApart()
    {
        compassOrder.RemoveAll(m=>!m.Pointer);
        compassOrder.Sort((first,second)=>first.BearingOffset.CompareTo(second.BearingOffset));
        float current=-HalfWidth+1;
        foreach (var marker in compassOrder)
        {
            float half=IconWidth*marker.scale*.5f;
            current=Mathf.Max(current+half,marker.BearingOffset);
            marker.Pointer.rectTransform.anchoredPosition=new Vector2(current,-16f+5*marker.rise);
            current+=half+1;
        }
        float limit=HalfWidth-1;
        for (int i=compassOrder.Count-1;i>=0;i--)
        {
            RectTransform target=compassOrder[i].Pointer.rectTransform;
            float half=IconWidth*compassOrder[i].scale*.5f;
            float position=Mathf.Min(target.anchoredPosition.x,limit-half);
            target.anchoredPosition=new Vector2(position,target.anchoredPosition.y);
            limit=position-half-1;
        }
    }

    private void OnDestroy()
    {
        foreach (var marker in landmarks)
            if (marker?.World) Destroy(marker.World.sprite);
        if (strip) Destroy(strip.gameObject);
    }
}
