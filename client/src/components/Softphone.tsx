import React from "react";
import { useTranslation } from "react-i18next";
import { Box, Typography, IconButton, CircularProgress, alpha, useTheme } from "@mui/material";
import SettingsInputAntennaIcon from "@mui/icons-material/SettingsInputAntenna";
import MicIcon from "@mui/icons-material/Mic";
import MicOffIcon from "@mui/icons-material/MicOff";

interface SoftphoneProps {
  isRegistered: boolean;
  isInCall: boolean;
  isMuted: boolean;
  toggleMute: () => void;
  remoteAudioRef: React.RefObject<HTMLAudioElement>;
}

export default function Softphone({ isRegistered, isInCall, isMuted, toggleMute, remoteAudioRef }: SoftphoneProps) {
  const { t } = useTranslation();
  const theme = useTheme();

  const isConnecting = !isRegistered;
  const actuallyStreaming = isRegistered && isInCall;

  const statusColor = actuallyStreaming
    ? theme.palette.success.main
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
          ? "Llamada SIP Activa"
          : isConnecting
          ? "Registrando SIP..."
          : "Softphone Registrado"}
      </Typography>

      {actuallyStreaming && (
        <IconButton
          onClick={toggleMute}
          size="small"
          sx={{
            width: 28,
            height: 28,
            flexShrink: 0,
            color: isMuted ? "error.main" : "success.main",
            border: "1px solid",
            borderColor: isMuted ? "error.main" : "success.main",
            borderRadius: 1.5,
            "&:hover": {
              background: isMuted
                ? alpha(theme.palette.error.main, 0.1)
                : alpha(theme.palette.success.main, 0.1),
            },
          }}
        >
          {isMuted ? <MicOffIcon sx={{ fontSize: 14 }} /> : <MicIcon sx={{ fontSize: 14 }} />}
        </IconButton>
      )}

      <audio ref={remoteAudioRef} autoPlay playsInline style={{ display: "none" }} />
    </Box>
  );
}
