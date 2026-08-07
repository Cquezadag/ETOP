import React, { useEffect } from "react";
import { useTranslation } from "react-i18next";
import { Box, Typography, IconButton, CircularProgress, alpha, useTheme } from "@mui/material";
import SettingsInputAntennaIcon from "@mui/icons-material/SettingsInputAntenna";
import VolumeUpIcon from "@mui/icons-material/VolumeUp";
import VolumeOffIcon from "@mui/icons-material/VolumeOff";
import { useAudioStream } from "../hooks/useAudioStream";

interface SoftphoneProps {
  isInCall: boolean;
  activeChannel?: string | null;
}

export default function Softphone({ isInCall, activeChannel }: SoftphoneProps) {
  const { t } = useTranslation();
  const theme = useTheme();
  const { status, error, muted, isSuspended, connect, disconnect, toggleMute, resumeAudio } = useAudioStream({});

  useEffect(() => {
    if (isInCall && activeChannel && status === "disconnected") {
      connect(activeChannel);
    } else if (!isInCall && status !== "disconnected") {
      disconnect();
    }
  }, [isInCall, activeChannel, status, connect, disconnect]);

  const isStreaming = status === "streaming";
  const isConnecting = status === "connecting";
  const actuallyStreaming = isStreaming && !isSuspended;

  const statusColor = actuallyStreaming
    ? theme.palette.success.main
    : isConnecting || isStreaming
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
        borderColor: actuallyStreaming
          ? alpha(theme.palette.success.main, 0.3)
          : alpha(theme.palette.divider, 0.5),
        background: actuallyStreaming
          ? alpha(theme.palette.success.main, 0.06)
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
        {actuallyStreaming
          ? t("softphone.monitoringAudio") || "Audio activo"
          : isStreaming && isSuspended
          ? "Audio en pausa (Toque para escuchar)"
          : isConnecting
          ? t("softphone.connecting") || "Conectando..."
          : t("softphone.disconnected") || "Softphone desconectado"}
      </Typography>

      {actuallyStreaming && (
        <IconButton
          onClick={toggleMute}
          size="small"
          sx={{
            width: 28,
            height: 28,
            flexShrink: 0,
            color: muted ? "error.main" : "success.main",
            border: "1px solid",
            borderColor: muted ? "error.main" : "success.main",
            borderRadius: 1.5,
            "&:hover": {
              background: muted
                ? alpha(theme.palette.error.main, 0.1)
                : alpha(theme.palette.success.main, 0.1),
            },
          }}
        >
          {muted ? <VolumeOffIcon sx={{ fontSize: 14 }} /> : <VolumeUpIcon sx={{ fontSize: 14 }} />}
        </IconButton>
      )}

      {isInCall && activeChannel && (status === "error" || status === "disconnected" || (isStreaming && isSuspended)) && !isConnecting && (
        <IconButton
          onClick={() => {
            if (isStreaming && isSuspended) {
              resumeAudio();
            } else {
              connect(activeChannel);
            }
          }}
          size="small"
          sx={{
            width: 28,
            height: 28,
            flexShrink: 0,
            color: "warning.main",
            border: "1px solid",
            borderColor: "warning.main",
            borderRadius: 1.5,
            "&:hover": {
              background: alpha(theme.palette.warning.main, 0.1),
            },
          }}
          title={isStreaming && isSuspended ? "Reanudar Audio" : (t("softphone.reconnect") || "Reconectar Audio")}
        >
          <VolumeUpIcon sx={{ fontSize: 14 }} />
        </IconButton>
      )}

      {error && (
        <Typography variant="caption" color="error" sx={{ fontSize: "0.65rem", flexShrink: 0, maxWidth: 100, overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }} title={error}>
          {error.includes("NotAllowedError") || error.includes("user-gesture") ? "Clic para escuchar" : error}
        </Typography>
      )}

      <audio autoPlay playsInline style={{ display: "none" }} />
    </Box>
  );
}
