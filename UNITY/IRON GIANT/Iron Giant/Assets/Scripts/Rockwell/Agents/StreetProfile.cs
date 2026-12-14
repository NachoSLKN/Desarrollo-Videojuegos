using UnityEngine;

[CreateAssetMenu(menuName="Iron Giant/Street profile")]
public sealed class StreetProfile : ScriptableObject
{
    [Min(.1f)] public float speed=1.45f;
    [Min(.08f)] public float interval=.25f;
    [Min(1)] public float sight=22, hearing=26;
    [Range(30,360)] public float field=155;
    public LayerMask layers=Physics.DefaultRaycastLayers;
    [Range(0,1)] public float fear=.5f, curiosity=.5f;
    [Min(0)] public float delay=.4f;
    public float[] stops={-20,-9.9f,.2f,10.3f};
    public float[] shelters={-25,18};
    [Header("Patrol")]
    public float range=13, memory=7, cooldown=2.6f, impact=4, durability=100;
    [Range(0,1)] public float retreatAt=.25f;
    [Range(0,1)] public float preferredRange=.65f;
}
