import React, { useState } from 'react';
import { useAuth } from './AuthContext';
import {
  Box,
  Card,
  CardContent,
  Typography,
  TextField,
  Button,
  Alert,
  Avatar,
  Container,
} from '@mui/material';

export function LoginPage() {
  const { login } = useAuth();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      await login(email, password);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Login failed');
    } finally {
      setLoading(false);
    }
  };

  return (
    <Box
      sx={{
        minHeight: '100vh',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        backgroundColor: 'background.default',
        backgroundImage: 'radial-gradient(circle at center, rgba(25, 118, 210, 0.05) 0%, transparent 100%)',
      }}
    >
      <Container maxWidth={false} sx={{ maxWidth: 380, px: { xs: 2, sm: 3 } }}>
        <Card elevation={4} sx={{ borderRadius: 4 }}>
          <CardContent sx={{ p: { xs: 3, sm: 4 } }}>
            <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', mb: 3 }}>
              <Avatar
                variant="rounded"
                sx={{
                  bgcolor: 'primary.main',
                  width: 48,
                  height: 48,
                  mb: 1.5,
                  fontWeight: 700,
                  fontSize: 22,
                  background: 'linear-gradient(135deg, #1976d2, #9c27b0)',
                  boxShadow: 2,
                }}
              >
                E
              </Avatar>
              <Typography variant="h5" component="h1" sx={{ fontWeight: 700, mb: 0.5, fontSize: '1.25rem' }}>
                ETOP Platform
              </Typography>
              <Typography variant="body2" color="text.secondary" sx={{ fontSize: '0.85rem' }}>
                Enterprise Telecom Observability
              </Typography>
            </Box>

            <form onSubmit={handleSubmit}>
              <TextField
                label="Email Address"
                variant="outlined"
                fullWidth
                margin="normal"
                type="email"
                size="small"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
                autoFocus
                sx={{ mb: 1.5 }}
              />
              <TextField
                label="Password"
                variant="outlined"
                fullWidth
                margin="normal"
                type="password"
                size="small"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
                sx={{ mb: 2 }}
              />

              {error && (
                <Alert severity="error" sx={{ mb: 2 }}>
                  {error}
                </Alert>
              )}

              <Button
                type="submit"
                variant="contained"
                color="primary"
                fullWidth
                size="large"
                disabled={loading}
                sx={{
                  mt: 1,
                  mb: 2,
                  py: 1,
                  borderRadius: 2,
                  textTransform: 'none',
                  fontSize: '1rem',
                  fontWeight: 700,
                  background: 'linear-gradient(135deg, #1976d2, #9c27b0)',
                  '&:hover': {
                    background: 'linear-gradient(135deg, #1565c0, #7b1fa2)',
                  }
                }}
              >
                {loading ? 'Signing in...' : 'Sign In'}
              </Button>
            </form>
          </CardContent>
        </Card>
        
        <Box sx={{ mt: 3, textAlign: 'center' }}>
          <Typography variant="caption" color="text.secondary" sx={{ opacity: 0.8 }}>
            By Cia Telredsat Sac. <a href="https://www.telredsat.com" target="_blank" rel="noopener noreferrer" style={{ color: 'inherit' }}>www.telredsat.com</a>
          </Typography>
        </Box>
      </Container>
    </Box>
  );
}
