using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class VolumeManager : MonoBehaviour
{
    public Slider musicSlider;
    public AudioSource musicSource;
    void Start()
    {
        musicSlider.value = 0.8f;
        musicSource.volume = musicSlider.value;
        musicSlider.onValueChanged.AddListener(SetMusicVolume);

    }

   public void SetMusicVolume(float value)
    {
        musicSource.volume = value;
        Debug.Log("volumen:" + value);
    }
    
}
