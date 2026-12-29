using System;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>場面ごとの音の素材。design/sounds/make.mjs で作る。</summary>
    public sealed class SoundSet : ScriptableObject
    {
        [SerializeField] private AudioClip lift;
        [SerializeField] private AudioClip placeWood;
        [SerializeField] private AudioClip placeCloth;
        [SerializeField] private AudioClip turn;
        [SerializeField] private AudioClip refuse;
        [SerializeField] private AudioClip wish;
        [SerializeField] private AudioClip handOver;
        [SerializeField] private AudioClip gift;
        [SerializeField] private AudioClip opened;
        [SerializeField] private AudioClip music;

        public AudioClip Music => music;

        public AudioClip Find(SoundKind kind) => kind switch
        {
            SoundKind.Lift => lift,
            SoundKind.PlaceWood => placeWood,
            SoundKind.PlaceCloth => placeCloth,
            SoundKind.Turn => turn,
            SoundKind.Refuse => refuse,
            SoundKind.Wish => wish,
            SoundKind.HandOver => handOver,
            SoundKind.Gift => gift,
            SoundKind.Opened => opened,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }
}
