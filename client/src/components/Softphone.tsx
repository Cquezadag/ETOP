import React, { useRef, useCallback, useState, useEffect } from "react";
import { useTranslation } from "react-i18next";
import { Box, Typography, IconButton, CircularProgress, alpha, useTheme, Tooltip } from "@mui/material";
import SettingsInputAntennaIcon from "@mui/icons-material/SettingsInputAntenna";
import MicIcon from "@mui/icons-material/Mic";
import MicOffIcon from "@mui/icons-material/MicOff";
import Headset from "@mui/icons-material/Headset";
import HeadsetOff from "@mui/icons-material/HeadsetOff";

interface SoftphoneProps {
  isRegistered: boolean;
  isInCall: boolean;
  isMuted: boolean;
  toggleMute: () => void;
  remoteAudioRef: React.RefObject<HTMLAudioElement>;
  activeChannel?: string;
  isListening?: boolean;
  onToggleListen?: () => void;
}

export default function Softphone({ isRegistered, isInCall, isMuted, toggleMute, remoteAudioRef, activeChannel, isListening, onToggleListen }: SoftphoneProps) {
  const { t } = useTranslation();
  const theme = useTheme();

  const isConnecting = !isRegistered;
  const hasActiveCall = !!activeChannel;

  const statusColor = isListening
    ? theme.palette.success.main
    : hasActiveCall
    ? theme.palette.warning.main
    : isConnecting
    ? theme.palette.info.main
    : theme.palette.text.disabled;

  return (
    <Box
      sx={{
        display: "flex",
        alignItems: "center",
        gap: 1,
        px: { xs: 1.5, sm: 2 },
        py: { xs: 0.75, sm: 1 },
        borderRadius: { xs: '0 0 12px 12px', sm: 2 },
        border: "1px solid",
        borderBottom: { xs: 'none', sm: '1px solid' },
        borderColor: isListening
          ? alpha(theme.palette.success.main, 0.3)
          : hasActiveCall
          ? alpha(theme.palette.warning.main, 0.3)
          : alpha(theme.palette.divider, 0.5),
        background: isListening
          ? alpha(theme.palette.success.main, 0.06)
          : hasActiveCall
          ? alpha(theme.palette.warning.main, 0.04)
          : alpha(theme.palette.background.paper, 0.5),
        backdropFilter: "blur(8px)",
        transition: "all 0.3s ease",
        minWidth: 0,
      }}
    >
      <Box sx={{ display: "flex", alignItems: "center", flexShrink: 0 }}>
        {isConnecting ? (
          <CircularProgress size={16} color="info" />
        ) : (
          <SettingsInputAntennaIcon sx={{ fontSize: 16, color: statusColor }} />
        )}
      </Box>

      <Typography
        variant="caption"
        sx={{
          fontWeight: 600,
          color: statusColor,
          fontSize: "0.7rem",
          whiteSpace: "nowrap",
          flex: 1,
          minWidth: 0,
          overflow: "hidden",
          textOverflow: "ellipsis",
        }}
      >
        {isListening
          ? t('softphone.monitoringAudio')
          : isConnecting
          ? t('softphone.registeringSip')
          : hasActiveCall
          ? t('dialer.inCall')
          : t('softphone.registered')}
      </Typography>

      {/* Listen button - always reserve space */}
      <Tooltip title={isListening ? t('softphone.stopListening') : t('softphone.listenCall')}>
        <IconButton
          onClick={onToggleListen}
          size="small"
          sx={{
            width: 28,
            height: 28,
            flexShrink: 0,
            color: hasActiveCall && onToggleListen ? (isListening ? "success.main" : "warning.main") : "text.disabled",
            border: "1px solid",
            borderColor: hasActiveCall && onToggleListen ? (isListening ? "success.main" : "warning.main") : "divider",
            borderRadius: 1.5,
            opacity: hasActiveCall && onToggleListen ? 1 : 0.3,
            pointerEvents: hasActiveCall && onToggleListen ? 'auto' : 'none',
            "&:hover": {
              background: hasActiveCall && onToggleListen ? (isListening ? alpha(theme.palette.success.main, 0.1) : alpha(theme.palette.warning.main, 0.1)) : 'transparent',
            },
          }}
        >
          {isListening ? <HeadsetOff sx={{ fontSize: 14 }} /> : <Headset sx={{ fontSize: 14 }} />}
        </IconButton>
      </Tooltip>

      {/* Mute button - always reserve space */}
      <IconButton
        onClick={toggleMute}
        size="small"
        sx={{
          width: 28,
          height: 28,
          flexShrink: 0,
          color: isInCall ? (isMuted ? "error.main" : "success.main") : "text.disabled",
          border: "1px solid",
          borderColor: isInCall ? (isMuted ? "error.main" : "success.main") : "divider",
          borderRadius: 1.5,
          opacity: isInCall ? 1 : 0.3,
          pointerEvents: isInCall ? 'auto' : 'none',
          "&:hover": {
            background: isInCall ? (isMuted ? alpha(theme.palette.error.main, 0.1) : alpha(theme.palette.success.main, 0.1)) : 'transparent',
          },
        }}
      >
        {isMuted ? <MicOffIcon sx={{ fontSize: 14 }} /> : <MicIcon sx={{ fontSize: 14 }} />}
      </IconButton>

      <audio ref={remoteAudioRef} autoPlay playsInline style={{ display: "none" }} />
    </Box>
  );
}
