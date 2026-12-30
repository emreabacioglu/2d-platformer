using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 offset = new Vector2(0f, 1f);
    public float smoothTime = 0.15f;

    [Header("Sınırlar (opsiyonel)")]
    public bool useBounds = false;
    public Vector2 minBounds;
    public Vector2 maxBounds;

    [Header("Tek yönlü takip (koridor)")]
    [Tooltip("İşaretliyse kamera, hedef Start Follow X'i geçene kadar yerinde durur; sonra sadece sağa doğru, yatayda takip eder (Y sabit kalır). Use Bounds açıksa sağ sınır olarak Max Bounds X kullanılır.")]
    public bool oneWay = false;
    [Tooltip("Hedef bu X'i geçince takip başlar (örneğin odanın sağ duvarı)")]
    public float startFollowX;
    [Tooltip("Takip başlayınca kameranın sol kenarına oyuncuyu durduran görünmez bir duvar koyar")]
    public bool blockLeftEdge = true;

    Vector3 velocity;
    Camera cam;
    GameObject leftWall;
    BoxCollider2D leftWallBox;
    bool following;

    static CameraFollow current;
    Vector3 shakeOffset;
    float shakeAmount, shakeDuration, shakeTimer;

    const float LeftWallWidth = 1f;

    /// <summary>Sahnedeki kamerayı kısa süre sarsar; sarsıntı giderek azalır.</summary>
    public static void Shake(float amount, float duration)
    {
        if (current == null || amount <= 0f || duration <= 0f) return;
        current.shakeAmount = amount;
        current.shakeDuration = current.shakeTimer = duration;
    }

    void OnEnable() => current = this;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (oneWay && blockLeftEdge && cam != null) CreateLeftWall();
    }

    void LateUpdate()
    {
        // Takip, sarsıntısız konumdan hesaplanır; sarsıntı en son eklenir.
        transform.position -= shakeOffset;
        shakeOffset = Vector3.zero;
        // Oyun donmuşken SmoothDamp sıfıra bölüp kamerayı bozabilir.
        if (Time.deltaTime > 0f) Follow();
        ApplyShake();
        if (following && leftWall != null) PlaceLeftWall();
    }

    // Vuruş anındaki kısa donma sırasında da sarsılması için gerçek zamanı kullanır.
    void ApplyShake()
    {
        if (shakeTimer <= 0f) return;
        shakeOffset = Random.insideUnitCircle * (shakeAmount * shakeTimer / shakeDuration);
        transform.position += shakeOffset;
        shakeTimer -= Time.unscaledDeltaTime;
    }

    void Follow()
    {
        if (target == null) return;
        if (oneWay)
        {
            FollowOneWay();
            return;
        }

        Vector3 desired = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
        if (useBounds)
        {
            desired.x = Mathf.Clamp(desired.x, minBounds.x, maxBounds.x);
            desired.y = Mathf.Clamp(desired.y, minBounds.y, maxBounds.y);
        }
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }

    // Oda içinde sabit; hedef çizgiyi geçince sadece sağa doğru takip eder.
    void FollowOneWay()
    {
        if (!following)
        {
            if (target.position.x < startFollowX) return;
            following = true;
            if (leftWall != null) leftWall.SetActive(true);
        }

        float x = target.position.x + offset.x;
        if (useBounds) x = Mathf.Min(x, maxBounds.x);
        float newX = Mathf.SmoothDamp(transform.position.x, x, ref velocity.x, smoothTime);
        // Kamera asla sola dönmez.
        transform.position = new Vector3(Mathf.Max(newX, transform.position.x), transform.position.y, transform.position.z);
    }

    // Duvar kameranın çocuğu; takip başlayana kadar kapalı durur.
    void CreateLeftWall()
    {
        leftWall = new GameObject("Camera Left Wall");
        leftWall.transform.SetParent(transform, false);
        leftWallBox = leftWall.AddComponent<BoxCollider2D>();
        var body = leftWall.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        leftWall.SetActive(false);
        PlaceLeftWall();
    }

    // Ekran oranı değişebileceği için her karede kameranın sol kenarına hizalanır.
    void PlaceLeftWall()
    {
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        leftWallBox.size = new Vector2(LeftWallWidth, halfHeight * 2f + 4f);
        // Duvarın sağ kenarı ekranın sol kenarında; z, 2D dünyanın düzleminde. Sarsıntı duvarı oynatmaz.
        leftWall.transform.localPosition = new Vector3(-halfWidth - LeftWallWidth / 2f, 0f, -transform.position.z) - shakeOffset;
    }
}
