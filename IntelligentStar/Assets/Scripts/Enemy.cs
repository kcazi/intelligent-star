using UnityEngine;

public class Enemy : MonoBehaviour
{
    public float HP;
    public float speed;

    public Animator ZombieAnim;

    [Header("Attack Settings")]
    public GameObject attackHitbox;
    public float attackCooldown = 1.5f;

    private float nextAttackTime = 0f;
    private bool playerInRange = false;
    private bool isAttacking = false;

    public bool isDead = false;

    public GameObject drop;

    public WaveManager WM;

    AudioManager audiomanager;

    void Awake()
    {
        audiomanager = GameObject.FindGameObjectWithTag("Audio").GetComponent<AudioManager>();
    }

    void Start()
    {
        if (attackHitbox != null)
        {
            attackHitbox.SetActive(false);
        }
        WM = FindFirstObjectByType<WaveManager>(); 
    }

    void Update()
    {
        if (isDead) return;

        if (playerInRange && Time.time >= nextAttackTime)
        {
            Attack();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }

    void Attack()
    {
        if (isDead || isAttacking) return;

        isAttacking = true;

        nextAttackTime = Time.time + attackCooldown;

        ZombieAnim.SetTrigger("isAttack");

        audiomanager.PlaySFX(audiomanager.zombieSwipe);
    }

    // Called by Animation Event
    public void EnableAttackHitbox()
    {
        if (isDead) return;

        if (attackHitbox != null)
        {
            attackHitbox.SetActive(true);
        }
    }

    // Called by Animation Event
    public void DisableAttackHitbox()
    {
        if (attackHitbox != null)
        {
            attackHitbox.SetActive(false);
        }
    }

    // Called at the end of attack animation
    public void EndAttack()
    {
        DisableAttackHitbox();

        isAttacking = false;
    }

    public void TakeDamage(float dmg)
    {
        if (isDead) return;

        HP -= dmg;

        audiomanager.PlaySFX(audiomanager.zombieDamage);

        if (HP <= 0)
        {
            DespawnEnemy();
        }
    }

    public void DespawnEnemy()
    {
        if (isDead) return;

        isDead = true;
        playerInRange = false;
        isAttacking = false;

        RunStats.Kills++;

        DisableAttackHitbox();

        ZombieAnim.ResetTrigger("isAttack");
        ZombieAnim.SetBool("isDead", true);

        gameObject.layer = LayerMask.NameToLayer("DeadEnemy");

        if (Random.Range(1,15) == 1)
        {
            Debug.Log("item dropped");

            GameObject item = Instantiate(drop, this.transform.position, Quaternion.identity);
        }

        WM.RemoveZombie(gameObject);

        Destroy(gameObject, 2f);
    }

}