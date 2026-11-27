namespace AngryKoala.Audio
{
    public readonly struct AudioHandle
    {
        public static AudioHandle None => default;

        internal AudioVoice Voice { get; }
        internal int PlayId { get; }

        internal bool RefersToCurrentPlay => Voice != null && Voice.IsInUse && Voice.PlayId == PlayId;

        internal AudioHandle(AudioVoice voice, int playId)
        {
            Voice = voice;
            PlayId = playId;
        }
    }
}
