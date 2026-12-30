using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Yürünebilir bir yüzeyi temsil eder. Obje, yüzeyin üst kenarının ortasında durmalıdır.
/// Düşmanlar hedefe ulaşmak için düğümler arasında zıplar.
/// </summary>
public class PlatformNode : MonoBehaviour
{
    public float halfWidth = 2f;
    [Tooltip("Bu platformdan doğrudan ulaşılabilen platformlar")]
    public List<PlatformNode> links = new List<PlatformNode>();

    static readonly List<PlatformNode> All = new List<PlatformNode>();
    public static IReadOnlyList<PlatformNode> Nodes => All;

    public float Left => transform.position.x - halfWidth;
    public float Right => transform.position.x + halfWidth;
    public float SurfaceY => transform.position.y;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    /// <summary>Ayakları bu noktada olan bir karakterin üzerinde durduğu düğüm (yoksa null).</summary>
    public static PlatformNode StandingOn(Vector2 feet)
    {
        foreach (var node in All)
            if (Mathf.Abs(feet.y - node.SurfaceY) < 0.2f &&
                feet.x > node.Left - 0.4f && feet.x < node.Right + 0.4f)
                return node;
        return null;
    }

    /// <summary>Hedefe giden en kısa yoldaki bir sonraki düğüm (yol yoksa null).</summary>
    public PlatformNode NextTowards(PlatformNode goal)
    {
        // Hedeften geriye doğru arama: bize ilk ulaşan düğüm, atılacak ilk adımdır.
        var visited = new HashSet<PlatformNode> { goal };
        var queue = new Queue<PlatformNode>();
        queue.Enqueue(goal);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (links.Contains(node)) return node;
            foreach (var other in All)
                if (other.links.Contains(node) && visited.Add(other)) queue.Enqueue(other);
        }
        return null;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector3(Left, SurfaceY), new Vector3(Right, SurfaceY));
        Gizmos.DrawWireSphere(transform.position, 0.12f);
        foreach (var link in links)
            if (link != null) Gizmos.DrawLine(transform.position, link.transform.position);
    }
}
