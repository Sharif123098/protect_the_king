using UnityEngine;

namespace ProtectTheKing
{
    public enum Noise
    {
        ThiefCall, ThiefAttack, ThiefHurt, ThiefDie, StalkerCall, StalkerAttack, StalkerHurt, StalkerDie,
        RootfiendCall, RootfiendAttack, RootfiendHurt, RootfiendDie, WraithCall, WraithAttack, WraithHurt, WraithDie,
        TwigSnap, Rustle, Whisper, LightsDie, Swing, SteelHit, FleshHit, ShieldBlock, ManHurt, ManFalls, CommanderHurt, HelpUp, Horn, Won, Lost,
        WoodHit, Parry, Step, Heartbeat, Breath, Owl, FarCall, Sting, Release,
        ZombieCall, ZombieAttack, ZombieHurt, ZombieDie, BowDraw, BowShot, ArrowHit, GunShot, GunLoad, HorseCall, Hoof, CartRoll, Thunder,
        Crunch, Slash, Gnaw, Snore, Scrape,
        Bell, Song, Sob, Choir, ChestOpen, TreeFall, HugeStep, Chime, FireUp, ManTalk, ManShout, Drum, Bark,
        Glass, Coins, Drink,
        Laugh, Claps,
        Chuff, Whistle, Steam
    }

    /// Plays every sound of the game. Anyone may call it at any time; it costs nothing when nobody could hear it.
    public static class Sounds
    {
        /// In the world, heard from its direction. A volume above 1, up to 3, carries it further instead of louder.
        public static void Play(Noise noise, Vector3 at, float volume = 1) { if (SoundPlayer.Instance != null) SoundPlayer.Instance.InWorld(noise, at, volume); }
        /// In the commander's own head.
        public static void Play(Noise noise, float volume = 1) { if (SoundPlayer.Instance != null) SoundPlayer.Instance.InHead(noise, volume); }
    }
}
