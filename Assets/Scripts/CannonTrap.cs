using UnityEngine;

/// <summary>
/// Düzenli aralıklarla yatay gülle atan top. Atıştan önce şişerek haber verir.
/// Topun kendisi zararsızdır; yalnızca gülle hasar verir.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CannonTrap : MonoBehaviour
{
    [Tooltip("İşaretliyse sağa, değilse sola ateş eder")]
    public bool shootsRight = false;
    [Tooltip("Belirdikten sonra ilk atışa hazırlanana kadar geçen süre")]
    public float firstShotDelay = 1.5f;
    [Tooltip("İki atış arasındaki bekleme")]
    public float fireInterval = 2f;
    [Tooltip("Atıştan ne kadar önce kızarmaya başlar")]
    public float telegraphTime = 0.6f;
    public Color telegraphColor = new Color(1f, 0.25f, 0.25f);

    [Header("Gülle")]
    public EnemyProjectile projectilePrefab;
    [Tooltip("Namlunun yeri (sola bakarken)")]
    public Vector2 muzzleOffset = new Vector2(-0.5f, -0.03f);

    [Header("Animasyon")]
    public Sprite idleSprite;
    public Sprite[] fireSprites;
    [Tooltip("Güllenin çıktığı kare; öncekiler hazırlık kareleridir")]
    public int shotFrame = 3;
    public Sprite[] muzzleSprites;
    public float frameTime = 0.12f;

    SpriteRenderer sr;
    SpriteRenderer muzzle;
    Color normalColor;
    float waitTimer;
    float fireTime;
    float muzzleTime;
    bool firing;
    bool shot;
    bool dropping;
    float landingY;
    float fallSpeed;

    float Direction => shootsRight ? 1f : -1f;
    Vector3 MuzzlePosition => transform.position + new Vector3(-muzzleOffset.x * Direction, muzzleOffset.y, 0f);

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.flipX = shootsRight;
        normalColor = sr.color;
        waitTimer = firstShotDelay;

        muzzle = new GameObject("Muzzle Effect").AddComponent<SpriteRenderer>();
        muzzle.transform.SetParent(transform);
        muzzle.sharedMaterial = sr.sharedMaterial;
        muzzle.sortingLayerID = sr.sortingLayerID;
        muzzle.sortingOrder = sr.sortingOrder + 2;
        muzzle.enabled = false;
    }

    /// <summary>Topu bulunduğu yerin üstünden düşürür; ateş etmeye yere indikten sonra başlar.</summary>
    public void Drop(float height, bool faceRight)
    {
        shootsRight = faceRight;
        sr.flipX = faceRight;
        landingY = transform.position.y;
        transform.position += Vector3.up * height;
        dropping = true;
    }

    void Fall()
    {
        fallSpeed += 25f * Time.deltaTime;
        var p = transform.position;
        p.y = Mathf.Max(landingY, p.y - fallSpeed * Time.deltaTime);
        transform.position = p;
        if (p.y > landingY) return;

        dropping = false;
        GameSounds.Play(GameSounds.Library?.cannonLand);
        EffectBurst.Play(p + Vector3.down * 0.35f, new Color(0.9f, 0.85f, 0.7f), 30, 5f, 0.16f, 0.6f, 0.5f);
    }

    void Start() => EffectBurst.Play(transform.position, Color.white, 16, 3f, gravity: 0f);

    // Inspector'da yön değişince görüntü hemen güncellensin.
    void OnValidate()
    {
        if (TryGetComponent(out SpriteRenderer spriteRenderer)) spriteRenderer.flipX = shootsRight;
    }

    void Update()
    {
        if (dropping) { Fall(); return; }
        UpdateMuzzle();
        UpdateColor();

        if (!firing)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer > 0f) return;
            firing = true;
            shot = false;
            fireTime = 0f;
        }

        int frame = (int)(fireTime / frameTime);
        fireTime += Time.deltaTime;
        if (!shot && frame >= shotFrame) Shoot();
        if (frame < fireSprites.Length) { sr.sprite = fireSprites[frame]; return; }

        sr.sprite = idleSprite;
        firing = false;
        waitTimer = fireInterval;
    }

    // Düşmanlar gibi atışa yaklaştıkça kızarır, ateş edince normale döner.
    void UpdateColor()
    {
        float untilShot = shotFrame * frameTime + (firing ? -fireTime : waitTimer);
        bool warning = !(firing && shot) && untilShot < telegraphTime;
        sr.color = warning ? Color.Lerp(telegraphColor, normalColor, untilShot / telegraphTime) : normalColor;
    }

    void Shoot()
    {
        shot = true;
        GameSounds.Play(GameSounds.Library?.cannonShoot);
        muzzleTime = 0f;
        muzzle.enabled = muzzleSprites.Length > 0;
        muzzle.flipX = shootsRight;
        muzzle.transform.position = MuzzlePosition + Vector3.right * (0.3f * Direction);
        EffectBurst.Play(MuzzlePosition, new Color(1f, 0.85f, 0.4f), 8, 2.5f, gravity: 0f);

        if (projectilePrefab == null)
        {
            Debug.LogWarning("CannonTrap: Projectile Prefab atanmamış.", this);
            return;
        }
        Instantiate(projectilePrefab, MuzzlePosition, Quaternion.identity).Launch(Direction);
    }

    void UpdateMuzzle()
    {
        if (!muzzle.enabled) return;
        int frame = (int)(muzzleTime / 0.06f);
        muzzleTime += Time.deltaTime;
        if (frame >= muzzleSprites.Length) { muzzle.enabled = false; return; }
        muzzle.sprite = muzzleSprites[frame];
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(MuzzlePosition, MuzzlePosition + Vector3.right * (Direction * 5f));
    }
}
