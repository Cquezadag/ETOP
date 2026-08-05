import React from "react";
import { Card, alpha, useTheme } from "@mui/material";

interface GlassCardProps {
  children: React.ReactNode;
  sx?: object;
  onClick?: () => void;
}

const GlassCard = ({ children, sx = {}, onClick }: GlassCardProps) => {
  const theme = useTheme();
  return (
    <Card
      elevation={0}
      onClick={onClick}
      sx={{
        background: `linear-gradient(135deg, ${alpha(theme.palette.background.paper, 0.85)} 0%, ${alpha(theme.palette.background.paper, 0.5)} 100%)`,
        backdropFilter: "blur(10px)",
        border: `1px solid ${alpha(theme.palette.divider, 0.15)}`,
        borderRadius: 3,
        boxShadow: `0 8px 32px 0 ${alpha(theme.palette.common.black, 0.06)}`,
        transition: "transform 0.2s ease, box-shadow 0.2s ease",
        "&:hover": onClick
          ? {
              transform: "translateY(-2px)",
              boxShadow: `0 12px 40px 0 ${alpha(theme.palette.common.black, 0.1)}`,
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
