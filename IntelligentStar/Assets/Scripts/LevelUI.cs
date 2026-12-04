using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;

public class LevelUI : MonoBehaviour
{
    public TMP_Text waveText;
    public WaveManager WM;
    public GameObject powUIPanel;
    public GameObject PowUIPrefab;

    void Update()
    {
        updateWaveCountUI();
    }

    public void updateWaveCountUI(){
        waveText.text = "Wave: " + (WM.waveNumber + 1);
    }

    public void addPowerUpIcon(PickUp p, float duration)
    {
        GameObject PUI = Instantiate(PowUIPrefab, powUIPanel.transform);

        PUI.GetComponent<UnityEngine.UI.Image>().sprite = p.spriteRenderer.sprite;

        StartCoroutine(removeIconAfter(PUI, duration));
    }

    IEnumerator removeIconAfter(GameObject icon, float duration)
    {
        Image img = icon.GetComponent<Image>();

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float progress = timer / duration;

            float flashSpeed = Mathf.Lerp(0.5f, 3f, progress * progress);

            float wave = (Mathf.Sin(timer * flashSpeed * Mathf.PI) + 1f) / 1.5f;

            float alpha = Mathf.Lerp(0.25f, 1f, wave);

            img.color = new Color(1f, 1f, 1f, alpha);

            yield return null;
        }

        Destroy(icon);
    }
}
