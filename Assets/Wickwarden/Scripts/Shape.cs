using UnityEngine;

/// What the code needs to know about a Hollow's body. Lives on its prefab.
public class Shape : MonoBehaviour
{
    public CapsuleCollider body;
    public SphereCollider head;
    public Renderer skin;
    public GameObject fire;
    [Tooltip("How bent it walks, in degrees")] public float hunch = 5f;
    [Tooltip("How far arms and legs swing, in degrees")] public float swing = 25f;
}
