using TMPro;
using UnityEngine;

public class LevelUI : MonoBehaviour
{
    public TMP_Text waveText;
    public WaveManager WM;

    void Update()
    {
        updateWaveCountUI();
    }

    public void updateWaveCountUI(){
        waveText.text = "Wave: " + WM.waveNumber;
    }
}
