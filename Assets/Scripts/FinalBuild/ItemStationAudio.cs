using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemStationAudio : MonoBehaviour
{
    private enum Station { Packing, Shipping }

    [SerializeField] private Station station;

    private sealed class Voice
    {
        public AudioSource source;
        public ItemDefinition.StationSound settings;
        public float timeUntilPlay;
    }

    private readonly List<Voice> voices = new List<Voice>();
    private bool wasPaused;

    private void OnEnable()
    {
        wasPaused = false;

        OrderSession session = OrderSession.Instance;
        ItemDefinition[] items = session?.CurrentOrder?.items;

        if (items == null)
            return;

        bool atShipping = station == Station.Shipping;

        for (int i = 0; i < items.Length; i++)
        {
            if (atShipping && Array.IndexOf(session.PackedItemIndices, i) < 0)
                continue;

            ItemDefinition item = items[i];
            if (item == null)
                continue;

            ItemDefinition.StationSound sound = atShipping
                ? item.shippingRoomSound
                : item.packingRoomSound;

            if (sound == null || sound.clip == null)
                continue;

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.clip = sound.clip;
            source.loop = sound.repeatInterval <= 0f;

            voices.Add(new Voice
            {
                source = source,
                settings = sound,
                timeUntilPlay = sound.firstDelay
            });
        }
    }

    private void Update()
    {
        bool paused = PauseMenu.IsPaused;
        float sfxVolume = GameSFX.Instance != null
            ? GameSFX.Instance.Volume
            : PlayerPrefs.GetFloat("Settings.SFXVolume", 0.2f);

        foreach (Voice voice in voices)
        {
            voice.source.volume = sfxVolume * voice.settings.volume;

            if (paused != wasPaused)
            {
                if (paused)
                    voice.source.Pause();
                else
                    voice.source.UnPause();
            }

            if (paused)
                continue;

            voice.timeUntilPlay -= Time.deltaTime;

            if (voice.timeUntilPlay > 0f || voice.source.isPlaying)
                continue;

            voice.source.Play();
            voice.timeUntilPlay = voice.source.loop
                ? float.PositiveInfinity
                : voice.settings.repeatInterval;
        }

        wasPaused = paused;
    }

    private void OnDisable()
    {
        foreach (Voice voice in voices)
        {
            voice.source.Stop();
            Destroy(voice.source);
        }

        voices.Clear();
    }
}
