using System;
using UnityEngine;
using Unity.Netcode;
using TheLastHouse.Data;

namespace TheLastHouse.Network
{
    /// <summary>
    /// Global (distance-independent) voice chat for all 5 players.
    /// Sends 20 ms PCM16 frames over unreliable Netcode RPCs and plays them through a
    /// streamed AudioClip. No external voice SDK required; can be replaced by Photon Voice 2
    /// (Opus) by implementing the same RPC relay or Voice Bridge (see Docs/SETUP_GUIDE.md).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class GlobalVoiceChat : NetworkBehaviour
    {
        [Header("Capture")]
        public int SampleRate = GameConfig.VoiceSampleRate;
        public int FrameSamples = GameConfig.VoiceFrameSamples;
        public float VoiceGateThreshold = 0.007f;
        public bool PushToTalk = false;
        public KeyCode PushToTalkKey = KeyCode.V;

        public bool Muted { get; private set; }
        public bool Speaking { get; private set; }
        public event Action<bool> OnMuteChanged;

        private AudioClip micClip;
        private AudioSource playback;
        private AudioClip streamClip;
        private readonly float[] ring = new float[GameConfig.VoiceSampleRate * 2];
        private int writePos;
        private int readPos;
        private int lastMicPos;
        private float[] captureBuffer;
        private float[] frameFloats;
        private readonly object ringLock = new object();
        private bool streamStarted;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            playback = GetComponent<AudioSource>();
            if (playback != null)
            {
                playback.spatialBlend = 0f;
                playback.loop = true;
                playback.playOnAwake = false;
                playback.volume = 0.9f;
            }
            if (IsOwner)
            {
                StartMicrophone();
            }
        }

        private void OnDestroy()
        {
            StopMicrophone();
        }

        private void StartMicrophone()
        {
            if (Application.isMobilePlatform || Microphone.devices != null && Microphone.devices.Length > 0)
            {
                micClip = Microphone.Start(null, true, 1, SampleRate);
                captureBuffer = new float[FrameSamples];
                frameFloats = new float[FrameSamples];
                lastMicPos = 0;
            }
        }

        private void StopMicrophone()
        {
            if (micClip != null)
            {
                Microphone.End(null);
                micClip = null;
            }
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            if (OnMuteChanged != null) OnMuteChanged(Muted);
        }

        public void SetPushToTalk(bool enabled)
        {
            PushToTalk = enabled;
        }

        private void Update()
        {
            if (!IsOwner || micClip == null) return;
            bool wantSend = !Muted && (!PushToTalk || Input.GetKey(PushToTalkKey.ToString()));
            if (!wantSend)
            {
                Speaking = false;
                lastMicPos = Microphone.GetPosition(null);
                return;
            }

            int pos = Microphone.GetPosition(null);
            int available = pos - lastMicPos;
            if (available < 0) available += micClip.samples;
            if (available < FrameSamples)
            {
                Speaking = false;
                return;
            }
            if (available > FrameSamples * 4) lastMicPos = pos - FrameSamples; // catch up after lag

            micClip.GetData(captureBuffer, lastMicPos);
            lastMicPos = (lastMicPos + FrameSamples) % Mathf.Max(1, micClip.samples);

            float rms = 0f;
            for (int i = 0; i < captureBuffer.Length; i++) rms += captureBuffer[i] * captureBuffer[i];
            rms = Mathf.Sqrt(rms / Mathf.Max(1, captureBuffer.Length));
            Speaking = rms > VoiceGateThreshold;
            if (!Speaking) return;

            byte[] pcm = new byte[FrameSamples * 2];
            for (int i = 0; i < FrameSamples; i++)
            {
                float s = Mathf.Clamp(captureBuffer[i], -1f, 1f);
                short v = (short)(s * 32767f);
                pcm[i * 2] = (byte)(v & 0xFF);
                pcm[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
            }
            SendVoiceFrameServerRpc(pcm);
        }

        [ServerRpc(Delivery = RpcDelivery.Unreliable)]
        private void SendVoiceFrameServerRpc(byte[] pcm)
        {
            if (!IsServer || pcm == null) return;
            RelayVoiceFrameClientRpc(pcm, OwnerClientId);
        }

        [ClientRpc(Delivery = RpcDelivery.Unreliable)]
        private void RelayVoiceFrameClientRpc(byte[] pcm, ulong senderId)
        {
            if (NetworkManager.Singleton != null && senderId == NetworkManager.Singleton.LocalClientId) return;
            if (pcm == null || pcm.Length < 2) return;
            int count = pcm.Length / 2;
            if (frameFloats == null || frameFloats.Length != count) frameFloats = new float[count];
            for (int i = 0; i < count; i++)
            {
                short v = (short)(pcm[i * 2] | (pcm[i * 2 + 1] << 8));
                frameFloats[i] = v / 32767f;
            }
            WriteRing(frameFloats);
            EnsureStream();
        }

        private void WriteRing(float[] samples)
        {
            lock (ringLock)
            {
                for (int i = 0; i < samples.Length; i++)
                {
                    // Drop oldest sample if the reader fell behind (network jitter)
                    if (((writePos - readPos + ring.Length) % ring.Length) >= ring.Length - 1)
                    {
                        readPos = (readPos + 1) % ring.Length;
                    }
                    ring[writePos] = samples[i];
                    writePos = (writePos + 1) % ring.Length;
                }
            }
        }

        private void EnsureStream()
        {
            if (streamStarted || playback == null) return;
            streamClip = AudioClip.Create("GlobalVoiceStream", 2400, 1, SampleRate, true, OnAudioRead);
            playback.clip = streamClip;
            playback.Play();
            streamStarted = true;
        }

        private void OnAudioRead(float[] data)
        {
            lock (ringLock)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    if (readPos != writePos)
                    {
                        data[i] = ring[readPos];
                        readPos = (readPos + 1) % ring.Length;
                    }
                    else
                    {
                        data[i] = 0f;
                    }
                }
            }
        }
    }
}
