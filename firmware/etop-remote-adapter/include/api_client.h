#ifndef API_CLIENT_H
#define API_CLIENT_H

#include <Arduino.h>
#include <ArduinoJson.h>
#include <HTTPClient.h>

// Command structure from API
struct ApiCommand {
    String id;
    String deviceId;
    String commandType;
    String parameters;
    String status;
    unsigned long createdAt;
};

// Telemetry structure for API
struct ApiTelemetry {
    String streamName;
    String metricName;
    double value;
    String unit;
    String timestamp;
};

class ApiClient {
public:
    ApiClient();
    ~ApiClient();
    
    // Initialize with API configuration
    bool begin(const String& host, int port, const String& apiKey);
    
    // Register this adapter with the API
    bool registerAdapter(const String& deviceId, const String& deviceName);
    
    // Send heartbeat to API
    bool sendHeartbeat();
    
    // Poll for pending commands
    bool pollCommands(JsonArray& commands);
    
    // Send command response back to API
    bool sendCommandResponse(const String& commandId, bool success, const String& output, unsigned long durationMs);
    
    // Push telemetry data to API
    bool pushTelemetry(const String& streamName, const String& metricName, double value, const String& unit);
    
    // Push multiple telemetry points at once
    bool pushTelemetryBatch(const JsonArray& telemetryPoints);
    
    // Get device status from API
    bool getDeviceStatus(JsonObject& status);
    
    // Check if connected to API
    bool isConnected() const;
    
    // Get last error
    String getLastError() const;

private:
    String _host;
    int _port;
    String _apiKey;
    String _deviceId;
    bool _connected;
    String _lastError;
    HTTPClient _http;
    
    // Make HTTP request
    bool httpRequest(const String& method, const String& path, const String& body = "", String* response = NULL);
    
    // Build full URL
    String buildUrl(const String& path);
    
    // Set common headers
    void setHeaders(HTTPClient& http);
};

#endif // API_CLIENT_H
