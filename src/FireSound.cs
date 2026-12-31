using System;
using System.Runtime.InteropServices;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>One fire that can be heard. Follows the game's sound effects volume, and is only heard close by.</summary>
    internal sealed class FireSound
    {
        public const float Near = 1.2f, Far = 12f, Volume = 0.35f;
        private static Sound _sound;
        private static Bus _effects;
        private static bool _failed;

        private Channel _channel;
        private bool _on;
        private float _nextTry;

        /// <summary>Call every frame. loud goes from 0, silent, to 1.</summary>
        public void Play(GameObject source, float loud)
        {
            if (loud <= 0f) { Stop(); return; }
            if (_failed) return;
            if (!_on || _channel.isPlaying(out bool playing) != RESULT.OK || !playing)
            {
                _on = false;
                if (Time.time < _nextTry) return;
                _nextTry = Time.time + 0.5f;
                try { if (!Start()) return; }
                catch (Exception e)
                {
                    _failed = true;
                    Plugin.Log.Warning("The fire sound cannot be played: " + e.Message);
                    return;
                }
                _on = true;
            }
            ATTRIBUTES_3D place = RuntimeUtils.To3DAttributes(source);
            VECTOR still = default(VECTOR);
            _channel.set3DAttributes(ref place.position, ref still);
            _channel.setVolume(Volume * loud);
            _channel.setPaused(false);
        }

        public void Stop()
        {
            if (_on) _channel.stop();
            _on = false;
        }

        /// <summary>False when the game's sound is not ready yet.</summary>
        private bool Start()
        {
            if (!RuntimeManager.IsInitialized) return false;
            if (!_effects.isValid())
            {
                if (RuntimeManager.StudioSystem.getBus("bus:/SFX", out _effects) != RESULT.OK) return false;
                // Keeps the effects channel there while nothing else is playing. It is ready a moment later.
                _effects.lockChannelGroup();
            }
            if (_effects.getChannelGroup(out ChannelGroup group) != RESULT.OK) return false;
            FMOD.System core = RuntimeManager.CoreSystem;
            if (!_sound.hasHandle())
            {
                short[] samples = FireNoise.Make();
                var bytes = new byte[samples.Length * 2];
                Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
                var info = new CREATESOUNDEXINFO
                {
                    cbsize = Marshal.SizeOf(typeof(CREATESOUNDEXINFO)), length = (uint)bytes.Length,
                    numchannels = 1, defaultfrequency = FireNoise.Rate, format = SOUND_FORMAT.PCM16
                };
                RESULT made = core.createSound(bytes, MODE.OPENMEMORY | MODE.OPENRAW | MODE.LOOP_NORMAL | MODE._3D | MODE._3D_LINEARSQUAREROLLOFF, ref info, out _sound);
                if (made != RESULT.OK) throw new InvalidOperationException(made.ToString());
                _sound.set3DMinMaxDistance(Near, Far);
            }
            if (core.playSound(_sound, group, true, out _channel) != RESULT.OK) return false;
            // Several fires side by side must not sound like one loud one.
            _channel.setPosition((uint)UnityEngine.Random.Range(0, FireNoise.Rate * FireNoise.Seconds), TIMEUNIT.PCM);
            _channel.setPitch(UnityEngine.Random.Range(0.9f, 1.05f));
            return true;
        }
    }
}
