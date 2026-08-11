import { useRef, useCallback, useState, useEffect } from 'react';

type AudioStreamState = 'disconnected' | 'connecting' | 'streaming' | 'error';

interface UseAudioStreamOptions {
  onStateChange?: (state: AudioStreamState) => void;
  onError?: (error: string) => void;
}

export function useAudioStream({ onStateChange, onError }: UseAudioStreamOptions = {}) {
  const wsRef = useRef<WebSocket | null>(null);
  const audioContextRef = useRef<AudioContext | null>(null);
  const gainNodeRef = useRef<GainNode | null>(null);
  const nextPlayTimeRef = useRef<number>(0);
  const sampleRateRef = useRef<number>(8000);
  const channelsRef = useRef<number>(1);
  const [status, setStatus] = useState<AudioStreamState>('disconnected');
  const [error, setError] = useState<string | null>(null);
  const [isSuspended, setIsSuspended] = useState(false);

  const updateStatus = useCallback((newStatus: AudioStreamState) => {
    setStatus(newStatus);
    onStateChange?.(newStatus);
  }, [onStateChange]);

  const updateError = useCallback((msg: string | null) => {
    setError(msg);
    if (msg) onError?.(msg);
  }, [onError]);

  const handlePcmData = useCallback((buffer: ArrayBuffer) => {
    const audioContext = audioContextRef.current;
    const gainNode = gainNodeRef.current;
    if (!audioContext || !gainNode) return;

    try {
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
      source.connect(gainNode);

      const now = audioContext.currentTime;
      if (nextPlayTimeRef.current < now) {
        nextPlayTimeRef.current = now + 0.05;
      }

      source.start(nextPlayTimeRef.current);
      nextPlayTimeRef.current += audioBuffer.duration;
    } catch (err) {
      console.warn('[AudioStream] PCM playback error:', err);
    }
  }, []);

  const disconnect = useCallback(() => {
    try {
      if (wsRef.current) {
        wsRef.current.close();
        wsRef.current = null;
      }
      if (audioContextRef.current) {
        audioContextRef.current.close().catch(() => {});
        audioContextRef.current = null;
      }
      gainNodeRef.current = null;
      nextPlayTimeRef.current = 0;
      updateStatus('disconnected');
    } catch (err) {
      console.warn('[AudioStream] Disconnect error:', err);
    }
  }, [updateStatus]);

  const connect = useCallback(async (channel: string) => {
    try {
      // Disconnect any existing connection first
      disconnect();

      updateStatus('connecting');
      updateError(null);

      const token = localStorage.getItem('etop_token') || '';
      const protocol = window.location.protocol === 'https:' ? 'wss:' : 'ws:';
      const wsUrl = `${protocol}//${window.location.host}/ws/audio/stream?channel=${encodeURIComponent(channel)}&token=${encodeURIComponent(token)}`;

      const ws = new WebSocket(wsUrl);
      ws.binaryType = 'arraybuffer';
      wsRef.current = ws;

      // Create AudioContext - must be created after user gesture (click)
      const audioContext = new AudioContext({ sampleRate: 8000 });
      audioContextRef.current = audioContext;

      // Force resume (required after user gesture)
      await audioContext.resume().catch(() => {});
      setIsSuspended(audioContext.state === 'suspended');

      const gainNode = audioContext.createGain();
      gainNode.gain.value = 2.0;
      gainNode.connect(audioContext.destination);
      gainNodeRef.current = gainNode;

      ws.onopen = () => {
        console.log('[AudioStream] WebSocket connected, waiting for metadata...');
        updateStatus('connecting');
      };

      ws.onmessage = (event) => {
        if (typeof event.data === 'string') {
          try {
            const msg = JSON.parse(event.data);
            if (msg.type === 'metadata') {
              sampleRateRef.current = msg.sampleRate || 8000;
              channelsRef.current = msg.channels || 1;
              updateStatus('streaming');
              console.log('[AudioStream] Streaming started');
            } else if (msg.type === 'end') {
              updateStatus('disconnected');
            } else if (msg.type === 'error') {
              updateError(msg.message);
            }
          } catch (e) {
            console.warn('[AudioStream] Failed to parse message:', e);
          }
        } else {
          handlePcmData(event.data);
        }
      };

      ws.onerror = (e) => {
        console.error('[AudioStream] WebSocket error:', e);
        updateError('WebSocket connection error');
        updateStatus('error');
      };

      ws.onclose = () => {
        console.log('[AudioStream] WebSocket closed');
        if (audioContextRef.current) {
          audioContextRef.current.close().catch(() => {});
          audioContextRef.current = null;
        }
        gainNodeRef.current = null;
        updateStatus('disconnected');
      };
    } catch (err: any) {
      console.error('[AudioStream] Connect failed:', err);
      updateError(err.message || 'Failed to connect');
      updateStatus('error');
    }
  }, [disconnect, updateStatus, updateError, handlePcmData]);

  // Cleanup on unmount
  useEffect(() => {
    return () => {
      disconnect();
    };
  }, [disconnect]);

  const toggleMute = useCallback(() => {
    const gainNode = gainNodeRef.current;
    if (gainNode) {
      gainNode.gain.value = gainNode.gain.value > 0 ? 0 : 2.0;
    }
  }, []);

  const resumeAudio = useCallback(() => {
    if (audioContextRef.current && audioContextRef.current.state === 'suspended') {
      audioContextRef.current.resume();
    }
  }, []);

  return { status, error, isSuspended, connect, disconnect, toggleMute, resumeAudio };
}
