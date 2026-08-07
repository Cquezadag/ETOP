import React from "react";
import { Card, alpha, useTheme } from "@mui/material";

interface GlassCardProps {
  children: React.ReactNode;
  sx?: object;
  onClick?: () => void;
}

const GlassCard = ({ children, sx = {}, onClick }: GlassCardProps) => {
  const theme = useTheme();
  const isDark = theme.palette.mode === 'dark';

  return (
    <Card
      elevation={0}
      onClick={onClick}
      sx={{
        background: isDark 
          ? `linear-gradient(135deg, ${alpha('#1E293B', 0.7)} 0%, ${alpha('#0F172A', 0.4)} 100%)`
          : `linear-gradient(135deg, ${alpha('#ffffff', 0.9)} 0%, ${alpha('#f8fafc', 0.6)} 100%)`,
        backdropFilter: "blur(12px)",
        border: `1px solid ${isDark ? alpha(theme.palette.common.white, 0.08) : alpha(theme.palette.common.black, 0.04)}`,
        borderRadius: 4,
        boxShadow: isDark
          ? `0 4px 24px -1px ${alpha(theme.palette.common.black, 0.5)}, inset 0 1px 0 0 ${alpha(theme.palette.common.white, 0.05)}`
          : `0 4px 24px -1px ${alpha(theme.palette.common.black, 0.03)}, inset 0 1px 0 0 ${alpha(theme.palette.common.white, 0.5)}`,
        transition: "all 0.3s cubic-bezier(0.4, 0, 0.2, 1)",
        "&:hover": onClick
          ? {
              transform: "translateY(-2px)",
              boxShadow: isDark
                ? `0 12px 32px -1px ${alpha(theme.palette.common.black, 0.6)}, inset 0 1px 0 0 ${alpha(theme.palette.common.white, 0.08)}`
                : `0 12px 32px -1px ${alpha(theme.palette.common.black, 0.06)}, inset 0 1px 0 0 ${alpha(theme.palette.common.white, 0.8)}`,
              cursor: "pointer",
            }
          : {},
        ...sx,
      }}
    >
      {children}
    </Card>
  );
};

export default GlassCard;
