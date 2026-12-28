using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class ChapterPresentation
{
    TextMeshProUGUI speechLabel;
    RawImage balloon;
    float talkUntil;
    bool speaker;

    bool CanCommand => rockwell && rockwell.CanCommandPartner && !Paused &&
        (!dayNight || !dayNight.IsTransitioning) && Time.timeScale>0;

    static RectTransform PanelAt(Transform parent,string name,float x,float y,float width,float height)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(x,-y);
        rect.sizeDelta=new Vector2(width,height);
        return rect;
    }

    static TextMeshProUGUI CaptionAt(RectTransform parent,float x,float y,float w,float h,float size)
    {
        var text=PanelAt(parent,"Comic lettering",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize=size;
        ComicType.Apply(text);
        text.alignment=TextAlignmentOptions.Center;
        text.color=new Color(.095f,.055f,.065f);
        text.raycastTarget=false;
        text.textWrappingMode=TextWrappingModes.NoWrap;
        return text;
    }

    void BuildPartnerUI()
    {
        balloon=PanelAt(Overlay.transform,"Partner speech",123,8,198,145).gameObject.AddComponent<RawImage>();
        balloon.texture=Resources.Load<Texture2D>("HUD/Comics/Elementos/01_Dialogo");
        balloon.raycastTarget=false;
        speechLabel=CaptionAt(balloon.rectTransform,21,17,156,78,24);
        var lettering=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if(lettering) speechLabel.font=lettering;
        speechLabel.fontStyle=FontStyles.Bold | FontStyles.UpperCase;
        balloon.gameObject.SetActive(false);
    }

    public void TogglePartner()
    {
        if(!CanCommand)return;
        if(!balloon)BuildPartnerUI();
        rockwell.TogglePartner();
        speaker=rockwell.IsHogarth;
        bool stay=rockwell.PartnerStays;
        speechLabel.text=speaker ? (stay?"DO NOT\nFOLLOW ME!":"FOLLOW ME!") :
                                    (stay?"STAY HERE.":"COME WITH ME!");
        talkUntil=Time.time+2.7f;
        balloon.gameObject.SetActive(true);
    }

    void PartnerUI()
    {
        if(!rockwell || !Overlay)return;
        if(balloon && (!CanCommand || Time.time>=talkUntil || speaker!=rockwell.IsHogarth))
            balloon.gameObject.SetActive(false);
    }
}
