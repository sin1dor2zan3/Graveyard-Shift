using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GameSFX : MonoBehaviour
{
    public static GameSFX Instance { get; private set; }

    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip upgradePurchase;
    [SerializeField] private AudioClip orderSuccess;
    [SerializeField] private AudioClip orderFailure;

    [Header("Shipping Sounds")]
    [SerializeField] private AudioClip computerOpen;
    [SerializeField] private AudioClip computerClick;
    [SerializeField] private AudioClip magicalProtection;
    [SerializeField] private AudioClip scaleBeep;
    [SerializeField] private AudioClip labelPrint;

    [Header("Packing and Shipping Foley")]
    [SerializeField] private AudioClip tapePull;
    [SerializeField] private AudioClip tapeGunSetDown;
    [SerializeField] private AudioClip labelPaper;
    [SerializeField] private AudioClip placeLabel;
    [SerializeField] private AudioClip scoopHandle;
    [SerializeField] private AudioClip tapeGunPickup;
    [SerializeField] private AudioClip scoopFill;
    [SerializeField] private AudioClip peanutsIntoBox;
    [SerializeField] private AudioClip itemBreak;
    [SerializeField] private AudioClip receiptHandOff;
    [SerializeField] private AudioClip receiptRustle;
    [SerializeField] private AudioClip smallBoxSetDown;
    [UnityEngine.Serialization.FormerlySerializedAs("boxSetDown")]
    [SerializeField] private AudioClip mediumBoxSetDown;
    [SerializeField] private AudioClip largeBoxSetDown;

    public void ReceiptRustle() { Play(receiptRustle); }
    public void ReceiptHandOff() { Play(receiptHandOff); }
    public void TapePull() { Play(tapePull); }
    public void LabelPaper() { Play(labelPaper); }
    public void PlaceLabel() { Play(placeLabel); }
    public void ScoopPickup() { Play(scoopHandle); }
    public void ScoopDrop() { Play(scoopHandle); }
    public void TapeGunPickup() { Play(tapeGunPickup); }
    public void TapeGunSetDown() { Play(tapeGunSetDown); }
    public void ScoopFill() { Play(scoopFill); }
    public void PeanutsIntoBox() { Play(peanutsIntoBox); }
    public void ItemBreak() { Play(itemBreak); }

    private AudioSource source;
    public void BoxSetDown(int size)
    {
        Play(size switch
        {
            3 => smallBoxSetDown,
            4 => mediumBoxSetDown,
            6 => largeBoxSetDown,
            _ => null
        });
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = Mathf.Clamp01(
            PlayerPrefs.GetFloat("Settings.SFXVolume", 0.2f)
        );
    }

    public void SetVolume(float value)
    {
        value = Mathf.Clamp01(value);
        source.volume = value;

        PlayerPrefs.SetFloat("Settings.SFXVolume", value);
        PlayerPrefs.Save();
        if (muffledItemSource != null)
            muffledItemSource.volume = value;
    }
    private void Play(AudioClip clip)
    {
        if (clip != null)
            source.PlayOneShot(clip);
    }

    public void Click() { Play(buttonClick); }
    public void Purchase() { Play(upgradePurchase); }
    public void ComputerOpen() { Play(computerOpen); }
    public void ComputerClick() { Play(computerClick); }
    public void MagicalProtection() { Play(magicalProtection); }
    public void ScaleBeep() { Play(scaleBeep); }
    public void LabelPrint() { Play(labelPrint); }
    public float Volume => source != null ? source.volume : 0f;
    private AudioSource muffledItemSource;

    public void ItemPlaced(AudioClip clip, float gain, bool cushioned)
    {
        PlayItemSound(clip, gain, cushioned);
    }

    public void ItemPickedUp(AudioClip clip, bool cushioned)
    {
        PlayItemSound(clip, 1f, cushioned);
    }

    private void PlayItemSound(AudioClip clip, float gain, bool cushioned)
    {
        if (clip == null)
            return;

        if (!cushioned)
        {
            source.PlayOneShot(clip, gain);
            return;
        }

        if (muffledItemSource == null)
        {
            var audioObject = new GameObject("Cushioned Item Audio");
            audioObject.transform.SetParent(transform, false);

            muffledItemSource = audioObject.AddComponent<AudioSource>();
            muffledItemSource.playOnAwake = false;
            muffledItemSource.spatialBlend = 0f;

            var filter = audioObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 1400f;
        }

        muffledItemSource.volume = Volume;
        muffledItemSource.PlayOneShot(clip, gain * 0.75f);
    }

    public void Result(bool success)
    {
        Play(success ? orderSuccess : orderFailure);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}