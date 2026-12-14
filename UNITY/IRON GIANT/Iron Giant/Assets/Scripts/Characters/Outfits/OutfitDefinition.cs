using UnityEngine;

[CreateAssetMenu(menuName="Iron Giant/Outfit")]
public sealed class OutfitDefinition : ScriptableObject
{
    [System.Serializable]
    public struct Attachment
    {
        public string bone;
        public GameObject visual;
    }

    public Material bodyMaterial;
    public Attachment[] attachments;
}
