#ifndef WIFI_MANAGER_H
#define WIFI_MANAGER_H

#include <Arduino.h>
#include <WiFi.h>

class WifiManager {
public:
    WifiManager();
    ~WifiManager();
    
    // Connect to WiFi network
    bool connect(const String& ssid, const String& password, unsigned long timeoutMs = 15000);
    
    // Disconnect from WiFi
    void disconnect();
    
    // Reconnect if disconnected
    bool reconnect(unsigned long timeoutMs = 15000);
    
    // Check if connected
    bool isConnected() const;
    
    // Get IP address
    String getIPAddress() const;
    
    // Get signal strength (RSSI)
    int getSignalStrength() const;
    
    // Get connection status
    wl_status_t getStatus() const;

private:
    String _ssid;
    String _password;
    bool _connected;
    unsigned long _lastConnectAttempt;
    unsigned long _reconnectIntervalMs;
};

#endif // WIFI_MANAGER_H
