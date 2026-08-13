#include "wifi_manager.h"
#include "config.h"

WifiManager::WifiManager()
    : _ssid("")
    , _password("")
    , _connected(false)
    , _lastConnectAttempt(0)
    , _reconnectIntervalMs(5000) {
}

WifiManager::~WifiManager() {
    disconnect();
}

bool WifiManager::connect(const String& ssid, const String& password, unsigned long timeoutMs) {
    _ssid = ssid;
    _password = password;
    
    Serial.printf("Connecting to WiFi: %s\n", ssid.c_str());
    
    WiFi.mode(WIFI_STA);
    WiFi.begin(ssid.c_str(), password.c_str());
    
    unsigned long startTime = millis();
    
    while (WiFi.status() != WL_CONNECTED) {
        if (millis() - startTime > timeoutMs) {
            Serial.println("WiFi connection timeout");
            return false;
        }
        
        delay(100);
        Serial.print(".");
    }
    
    Serial.println();
    Serial.printf("Connected to WiFi: %s\n", ssid.c_str());
    Serial.printf("IP Address: %s\n", WiFi.localIP().toString().c_str());
    
    _connected = true;
    _lastConnectAttempt = millis();
    
    return true;
}

void WifiManager::disconnect() {
    WiFi.disconnect();
    _connected = false;
}

bool WifiManager::reconnect(unsigned long timeoutMs) {
    if (WiFi.status() == WL_CONNECTED) {
        return true;
    }
    
    unsigned long now = millis();
    if (now - _lastConnectAttempt < _reconnectIntervalMs) {
        return false;
    }
    
    _lastConnectAttempt = now;
    
    Serial.println("Attempting WiFi reconnection...");
    
    WiFi.disconnect();
    delay(100);
    WiFi.begin(_ssid.c_str(), _password.c_str());
    
    unsigned long startTime = millis();
    
    while (WiFi.status() != WL_CONNECTED) {
        if (millis() - startTime > timeoutMs) {
            Serial.println("WiFi reconnection timeout");
            return false;
        }
        
        delay(100);
        Serial.print(".");
    }
    
    Serial.println();
    Serial.printf("Reconnected to WiFi: %s\n", _ssid.c_str());
    
    _connected = true;
    return true;
}

bool WifiManager::isConnected() const {
    return WiFi.status() == WL_CONNECTED;
}

String WifiManager::getIPAddress() const {
    return WiFi.localIP().toString();
}

int WifiManager::getSignalStrength() const {
    return WiFi.RSSI();
}

wl_status_t WifiManager::getStatus() const {
    return WiFi.status();
}
