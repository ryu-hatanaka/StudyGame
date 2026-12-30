using System;
using StudyRPG.Domain;
using UnityEngine;

namespace StudyRPG.Infrastructure
{
    /// <summary>曲と効果音の種類に、音源を対応付けます。</summary>
    [CreateAssetMenu(fileName = "SoundCatalog", menuName = "Study RPG/Sound Catalog")]
    public sealed class SoundCatalogAsset : ScriptableObject
    {
        [Serializable]
        private struct MusicEntry
        {
            public MusicId id;
            public AudioClip clip;
        }

        [Serializable]
        private struct SoundEntry
        {
            public SoundId id;
            public AudioClip clip;
        }

        [SerializeField] private MusicEntry[] _music = new MusicEntry[0];
        [SerializeField] private SoundEntry[] _sounds = new SoundEntry[0];

        /// <summary>曲の音源を返します。登録がなければnullです。</summary>
        public AudioClip GetMusic(MusicId musicId)
        {
            return Array.Find(_music, entry => entry.id == musicId).clip;
        }

        /// <summary>効果音の音源を返します。登録がなければnullです。</summary>
        public AudioClip GetSound(SoundId soundId)
        {
            return Array.Find(_sounds, entry => entry.id == soundId).clip;
        }
    }
}
