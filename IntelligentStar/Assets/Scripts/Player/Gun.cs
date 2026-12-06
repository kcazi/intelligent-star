using System;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class Gun : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [SerializeField] private GameObject player;

    private SpriteRenderer playerRenderer;
    private SpriteRenderer gunRenderer;

    public GameObject bullet;

    [Header("Bullet Shell Settings")]
    public GameObject shellPrefab;
    public Transform shellEjectPoint;

    public float shellEjectForce = 1f;
    public float shellUpwardForce = 1f;
    public float shellSpin = 300f;
    public float shellLifetime = 2f;

    public bool canFire;
    public float timer;
    public float shotTime;
    public float baseDamage = 1;

    [Header("Ammo Settings")]
    public int magazineSize = 25;
    public int currentAmmo;
    public float reloadTime = 1.5f;
    public bool autoReload = true;

    public TMP_Text ammoText;
    public Slider reloadBar;

    private bool isReloading = false;

    AudioManager audiomanager;

    private void Awake()
    {
        audiomanager = GameObject.FindGameObjectWithTag("Audio").GetComponent<AudioManager>();
        playerRenderer = player.GetComponent<SpriteRenderer>();
        gunRenderer = GetComponent<SpriteRenderer>();

        currentAmmo = magazineSize;

        if (reloadBar != null)
            reloadBar.gameObject.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        //Determines where the mouse is on screen
        Vector3 mousePos = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        Vector3 rotation = mousePos - transform.position;

        Vector3 pos = transform.position;

        float rotZ = MathF.Atan2(rotation.y, rotation.x) * Mathf.Rad2Deg;

        //if mousePos is on left of player look left otherwise flip right
        if (mousePos.x < player.transform.position.x)
        {
            playerRenderer.flipX = true;
            gunRenderer.flipX = true;

            rotZ = rotZ - 180;
            pos.x = player.transform.position.x + .1f;
            transform.position = pos;
        } else
        {
            playerRenderer.flipX = false;
            gunRenderer.flipX = false;
            pos.x = player.transform.position.x + -.1f;
            transform.position = pos;
    
        }

        transform.rotation = Quaternion.Euler(0, 0, rotZ);

        if (!canFire)
        {
            timer += Time.deltaTime;
            if(timer > shotTime)
            {
                canFire = true;
                timer = 0;
            }
        }
        
        // Manual reload when pressing R
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            if (!isReloading && currentAmmo < magazineSize)
            {
                StartCoroutine(Reload());
            }
        }

        // Prevent shooting while reloading
        if (isReloading)
            return;

        // Fire the gun
        if (Mouse.current.leftButton.isPressed && canFire)
        {
            if (currentAmmo > 0)
            {
                canFire = false;

                // Use one bullet from the magazine
                currentAmmo--;

                // Fire bullet
                Instantiate(bullet, transform.position, Quaternion.identity);
                audiomanager.PlaySFX(audiomanager.gunShoot);

                // Eject bullet shell
                EjectShell();

                // Automatically reload when empty
                if (currentAmmo == 0 && autoReload)
                {
                    StartCoroutine(Reload());
                }
            }
        }

    }

    private void EjectShell()
    {
        if (shellPrefab == null || shellEjectPoint == null)
            return;

        GameObject shell = Instantiate(shellPrefab, shellEjectPoint.position, Quaternion.identity);

        Rigidbody2D shellRb = shell.GetComponent<Rigidbody2D>();

        if (shellRb != null)
        {
            // Determine which direction the player is facing
            float direction = playerRenderer.flipX ? 1f : -1f;

            // Add random variation to shell movement
            float randomHorizontal = UnityEngine.Random.Range(-1.5f, 1.5f);
            float randomVertical = UnityEngine.Random.Range(-1f, 1f);
            float randomSpin = UnityEngine.Random.Range(150f, 450f);

            // Launch shell backward and upward
            shellRb.linearVelocity = new Vector2(direction * shellEjectForce + randomHorizontal, shellUpwardForce + randomVertical);

            // Give each shell a slightly different spin
            shellRb.angularVelocity = direction * randomSpin;
        }

        Destroy(shell, shellLifetime);
    }

    private IEnumerator Reload()
    {
        if (isReloading || currentAmmo >= magazineSize)
            yield break;

        isReloading = true;
        audiomanager.PlaySFX(audiomanager.reload);

        float elapsedTime = 0f;

        if (reloadBar != null)
        {
            reloadBar.value = 0f;
            reloadBar.gameObject.SetActive(true);
        }

        while (elapsedTime < reloadTime)
        {
            elapsedTime += Time.deltaTime;

            if (reloadBar != null)
            {
                reloadBar.value = Mathf.Clamp01(elapsedTime / reloadTime);
            }

            yield return null;
        }

        currentAmmo = magazineSize;
        isReloading = false;

        if (reloadBar != null)
        {
            reloadBar.gameObject.SetActive(false);
        }
    }

    public IEnumerator instaKill(float duration)
    {
        baseDamage += 10f;

        yield return new WaitForSeconds(duration);

        baseDamage -= 10f;
    }

    private void LateUpdate()
    {
        if (ammoText != null)
        {
            ammoText.text = currentAmmo + " / " + magazineSize;
        }
    }
    
    private void OnDisable()
    {
        if (reloadBar != null)
            reloadBar.gameObject.SetActive(false);
    }
    

}
