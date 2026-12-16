using UnityEngine;

// Basit yumuşak kamera takibi. Main Camera'ya ekle, Target'a oyuncuyu sürükle.
// (Cinemachine kullanıyorsanız bu scripte gerek yok.)
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 offset = new Vector2(0f, 1f);
    public float smoothTime = 0.15f;

    [Header("Sınırlar (opsiyonel)")]
    public bool useBounds = false;
    public Vector2 minBounds;
    public Vector2 maxBounds;

    Vector3 velocity;

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 desired = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
        if (useBounds)
        {
            desired.x = Mathf.Clamp(desired.x, minBounds.x, maxBounds.x);
            desired.y = Mathf.Clamp(desired.y, minBounds.y, maxBounds.y);
        }
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }
}
