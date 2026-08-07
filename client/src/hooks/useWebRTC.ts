import { useState, useEffect, useRef } from 'react';
import { UserAgent, UserAgentOptions, Inviter, SessionState, Session, Registerer, RegistererState } from 'sip.js';

export interface WebRTCOptions {
  wssServer: string;
  uri: string;
  authorizationUsername?: string;
  authorizationPassword?: string;
  displayName?: string;
  onCallStateChange?: (state: SessionState) => void;
  onIncomingCall?: (session: Session) => void;
}

export function useWebRTC(options: WebRTCOptions) {
  const [userAgent, setUserAgent] = useState<UserAgent | null>(null);
  const [registerer, setRegisterer] = useState<Registerer | null>(null);
  const [session, setSession] = useState<Session | null>(null);
  const [sessionState, setSessionState] = useState<SessionState>(SessionState.Initial);
  const [isRegistered, setIsRegistered] = useState(false);
  const [isMuted, setIsMuted] = useState(false);
  const [error, setError] = useState<string | null>(null);
  
  const remoteAudioRef = useRef<HTMLAudioElement>(null);

  useEffect(() => {
    if (!options.wssServer || !options.uri) return;

    let ua: UserAgent;
    try {
      const uri = UserAgent.makeURI(options.uri);
      if (!uri) throw new Error("Invalid URI");

      const uaOptions: UserAgentOptions = {
        uri: uri,
        transportOptions: {
          server: options.wssServer,
        },
        authorizationPassword: options.authorizationPassword,
        authorizationUsername: options.authorizationUsername,
        displayName: options.displayName,
        delegate: {
          onInvite: (invitation) => {
            if (options.onIncomingCall) {
              options.onIncomingCall(invitation);
            }
          },
        },
      };

      ua = new UserAgent(uaOptions);
      setUserAgent(ua);

      ua.start().then(() => {
        const reg = new Registerer(ua);
        setRegisterer(reg);
        
        reg.stateChange.addListener((state) => {
          setIsRegistered(state === RegistererState.Registered);
        });

        reg.register().catch((error: any) => {
          console.error("Failed to register:", error);
        });
      }).catch((error: any) => {
        console.error("Failed to start UserAgent:", error);
      });
    } catch (e) {
      console.error(e);
    }

    return () => {
      if (ua) {
        ua.stop();
      }
    };
  }, [options.wssServer, options.uri]);

  const call = async (targetUri: string) => {
    if (!userAgent) return;
    setError(null);
    
    const target = UserAgent.makeURI(targetUri);
    if (!target) return;

    const inviter = new Inviter(userAgent, target, {
      sessionDescriptionHandlerOptions: {
        constraints: { audio: true, video: false }
      }
    });

    inviter.stateChange.addListener((state) => {
      console.log(`[WebRTC] Session state changed to: ${state}`);
      setSessionState(state);
      
      if (state === SessionState.Terminated) {
        // If it terminated quickly, check if there was a response code
        const response = (inviter as any)._response;
        if (response && response.message && response.message.statusCode) {
          const code = response.message.statusCode;
          const reason = response.message.reasonPhrase;
          if (code >= 400) {
            setError(`Error de llamada en PBX: ${code} ${reason}`);
          }
        } else {
           // Maybe no response, just terminated
        }
      }

      if (options.onCallStateChange) {
        options.onCallStateChange(state);
      }
    });

    // Handle remote track for audio
    const setupRemoteMedia = () => {
      const remoteStream = new MediaStream();
      const pc = (inviter.sessionDescriptionHandler as any)?.peerConnection;
      if (pc) {
        pc.getReceivers().forEach((receiver: any) => {
          if (receiver.track) {
            remoteStream.addTrack(receiver.track);
          }
        });
        if (remoteAudioRef.current) {
          remoteAudioRef.current.srcObject = remoteStream;
          remoteAudioRef.current.play().catch(e => console.error("Error playing audio", e));
        }
      }
    };

    inviter.delegate = {
      onSessionDescriptionHandler: (sdh: any) => {
        sdh.on('trackAdded', setupRemoteMedia);
      }
    };

    try {
      await inviter.invite();
      setSession(inviter);
    } catch (e: any) {
      console.error("Failed to invite:", e);
      let errorMsg = "Error al iniciar la llamada.";
      if (e.message && e.message.includes('getUserMedia')) {
        errorMsg = "Permiso de micrófono denegado o no disponible. Para usar WebRTC, debes acceder por HTTPS o darle permisos al navegador.";
      } else if (e.message) {
        errorMsg = `Error: ${e.message}`;
      }
      setError(errorMsg);
      setSessionState(SessionState.Terminated);
    }
  };

  const hangup = () => {
    if (session) {
      switch (session.state) {
        case SessionState.Establishing:
          if (session instanceof Inviter) {
            session.cancel();
          }
          break;
        case SessionState.Established:
          session.bye();
          break;
      }
    }
  };

  const toggleMute = () => {
    if (session && session.sessionDescriptionHandler) {
      const pc = (session.sessionDescriptionHandler as any).peerConnection;
      if (pc) {
        pc.getSenders().forEach((sender: any) => {
          if (sender.track && sender.track.kind === 'audio') {
            sender.track.enabled = isMuted; // Toggle to whatever it wasn't
          }
        });
        setIsMuted(!isMuted);
      }
    }
  };

  return {
    isRegistered,
    sessionState,
    session,
    remoteAudioRef,
    isMuted,
    error,
    clearError: () => setError(null),
    call,
    hangup,
    toggleMute
  };
}
