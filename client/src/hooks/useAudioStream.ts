import { useRef, useCallback, useEffect, useState } from 'react';

type AudioStreamState = 'disconnected' | 'connecting' | 'streaming' | 'error';

interface UseAudioStreamOptions {
  onStateChange?: (state: AudioStreamState) => void;
  onError?: (error: string) => void;
}

export function useAudioStream({ onStateChange, onError }: UseAudioStreamOptions) {
  const wsRef = useRef<WebSocket | null>(null);
  const audioContextRef = useRef<AudioContext | null>(null);
  const nextPlayTimeRef = useRef<number>(0);
  const sampleRateRef = useRef<number>(8000);
  const channelsRef = useRef<number>(1);
  const chunksSkippedRef = useRef<number>(0);
  const connectTimeRef = useRef<number>(0);
  const [status, setStatus] = useState<AudioStreamState>('disconnected');
  const [error, setError] = useState<string | null>(null);
  const [muted, setMuted] = useState(false);
  const [isSuspended, setIsSuspended] = useState(false);
  const gainNodeRef = useRef<GainNode | null>(null);

  const updateStatus = useCallback((newStatus: AudioStreamState) => {
    setStatus(newStatus);
    onStateChange?.(newStatus);
  }, [onStateChange]);

  const updateError = useCallback((msg: string | null) => {
    setError(msg);
    if (msg) onError?.(msg);
  }, [onError]);

  const connect = useCallback(async (channel: string) => {
    try {
      updateStatus('connecting');
      updateError(null);

      // Get JWT token from localStorage
      const token = localStorage.getItem('etop_token') || '';
      const protocol = window.location.protocol === 'https:' ? 'wss:' : 'ws:';
      const wsUrl = `${protocol}//${window.location.host}/ws/audio/stream?channel=${encodeURIComponent(channel)}&token=${encodeURIComponent(token)}`;

      const ws = new WebSocket(wsUrl);
      ws.binaryType = 'arraybuffer';
      wsRef.current = ws;

      const audioContext = new AudioContext({ sampleRate: 8000 });
      audioContextRef.current = audioContext;
      
      const checkState = () => setIsSuspended(audioContext.state === 'suspended');
      audioContext.addEventListener('statechange', checkState);
      checkState();

      audioContext.resume().then(() => checkState()).catch((err) => {
        setIsSuspended(true);
        console.warn('AudioContext resume blocked:', err);
      });

      const gainNode = audioContext.createGain();
      gainNode.connect(audioContext.destination);
      gainNodeRef.current = gainNode;

      ws.onopen = () => {
        console.log('[AudioStream] WebSocket connected, waiting for metadata...');
        updateStatus('connecting');
      };

      ws.onmessage = (event) => {
        if (typeof event.data === 'string') {
          const msg = JSON.parse(event.data);
          if (msg.type === 'metadata') {
            sampleRateRef.current = msg.sampleRate;
            channelsRef.current = msg.channels;
            connectTimeRef.current = Date.now();
            updateStatus('streaming');
          } else if (msg.type === 'end') {
            updateStatus('disconnected');
          } else if (msg.type === 'error') {
            updateError(msg.message);
          }
        } else {
          handlePcmData(event.data, audioContext);
        }
      };

      ws.onerror = () => {
        updateError('WebSocket connection error');
        updateStatus('error');
      };

      ws.onclose = () => {
        updateStatus('disconnected');
        if (audioContextRef.current) {
          audioContextRef.current.close();
          audioContextRef.current = null;
        }
      };
    } catch (err: any) {
      updateError(err.message || 'Failed to connect');
      updateStatus('error');
    }
  }, [updateStatus, updateError]);

  const handlePcmData = useCallback((buffer: ArrayBuffer, audioContext: AudioContext) => {
    // Skip first 0.5 seconds of audio to eliminate connection noise
    const elapsed = Date.now() - connectTimeRef.current;
    if (elapsed < 500) return;

    const int16Array = new Int16Array(buffer);
    const float32Array = new Float32Array(int16Array.length);
    for (let i = 0; i < int16Array.length; i++) {
      float32Array[i] = int16Array[i] / 32768.0;
    }

    const audioBuffer = audioContext.createBuffer(
      channelsRef.current,
      float32Array.length / channelsRef.current,
      sampleRateRef.current
    );
    const channelData = audioBuffer.getChannelData(0);
    channelData.set(float32Array);

    const source = audioContext.createBufferSource();
    source.buffer = audioBuffer;
    source.connect(gainNodeRef.current || audioContext.destination);

    const now = audioContext.currentTime;
    if (nextPlayTimeRef.current < now) {
      nextPlayTimeRef.current = now + 0.05;
    }

    source.start(nextPlayTimeRef.current);
    nextPlayTimeRef.current += audioBuffer.duration;
  }, []);

  const disconnect = useCallback(() => {
    if (wsRef.current) {
      wsRef.current.close();
      wsRef.current = null;
    }
    if (audioContextRef.current) {
      audioContextRef.current.close();
      audioContextRef.current = null;
    }
    nextPlayTimeRef.current = 0;
    updateStatus('disconnected');
  }, [updateStatus]);

  const toggleMute = useCallback(() => {
    setMuted((prev) => {
      const newMuted = !prev;
      if (gainNodeRef.current) {
        gainNodeRef.current.gain.value = newMuted ? 0 : 1;
      }
      return newMuted;
    });
  }, []);

  useEffect(() => {
    return () => {
      disconnect();
    };
  }, []);

  const resumeAudio = useCallback(() => {
    if (audioContextRef.current && audioContextRef.current.state === 'suspended') {
      audioContextRef.current.resume();
    }
  }, []);

  return { status, error, muted, isSuspended, connect, disconnect, toggleMute, resumeAudio };
}
