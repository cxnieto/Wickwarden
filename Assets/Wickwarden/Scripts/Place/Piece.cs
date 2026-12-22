using UnityEngine;
using Wick.Core;

/// Something standing in a place. The horde finds its way around it and traps keep their distance.
[SelectionBase]
public class Piece : MonoBehaviour
{
    public enum Kind { Block, Tree, Post, Backdrop }

    [Tooltip("Block: can be climbed. Tree: never. Post: the horde walks past it. Backdrop: nobody touches it.")]
    public Kind kind;
    public float radius = 0.8f;

    public Prop Prop => new(name, transform.position.x, transform.position.z, radius * transform.localScale.x, kind != Kind.Backdrop);

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.7f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, radius * transform.localScale.x);
    }
}
