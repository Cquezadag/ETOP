#include "api_client.h"
#include "config.h"

ApiClient::ApiClient()
    : _host(ETOP_API_HOST)
    , _port(ETOP_API_PORT)
    , _apiKey(API_KEY)
    , _deviceId(DEVICE_ID)
    , _connected(false)
    , _lastError("") {
}

ApiClient::~ApiClient() {
    _http.end();
}

bool ApiClient::begin(const String& host, int port, const String& apiKey) {
    _host = host;
    _port = port;
    _apiKey = apiKey;
    
    Serial.printf("[API] Initialized: %s\n", _host.c_str());
    
    // Test connection
    _connected = true;  // Will be verified on first API call
    
    return true;
}

bool ApiClient::registerAdapter(const String& deviceId, const String& deviceName) {
    _deviceId = deviceId;
    
    // Build registration payload with API key
    JsonDocument doc;
    doc["deviceId"] = deviceId;
    doc["apiKey"] = _apiKey;
    doc["deviceName"] = deviceName;
    doc["adapterType"] = "esp32-remote";
    doc["firmwareVersion"] = "1.0.0";
    doc["capabilities"][0] = "telemetry";
    doc["capabilities"][1] = "commands";
    doc["capabilities"][2] = "gps";
    
    String body;
    serializeJson(doc, body);
    
    String response;
    bool success = httpRequest("POST", "/api/remote-adapters/register", body, &response);
    
    if (success) {
        JsonDocument respDoc;
        DeserializationError error = deserializeJson(respDoc, response);
        
        if (!error && respDoc["success"].as<bool>()) {
            _connected = true;
            Serial.printf("[API] Registered successfully\n");
            return true;
        } else {
            _lastError = "Registration failed: " + response;
            Serial.printf("[API] Registration failed: %s\n", response.c_str());
            return false;
        }
    }
    
    return false;
}

bool ApiClient::sendHeartbeat() {
    JsonDocument doc;
    doc["deviceId"] = _deviceId;
    doc["apiKey"] = _apiKey;
    doc["timestamp"] = millis();
    
    String body;
    serializeJson(doc, body);
    
    return httpRequest("POST", "/api/remote-adapters/heartbeat", body);
}

bool ApiClient::pollCommands(JsonArray& commands) {
    String response;
    String path = "/api/remote-adapters/" + _deviceId + "/commands?apiKey=" + _apiKey;
    bool success = httpRequest("GET", path, "", &response);
    
    if (success) {
        JsonDocument doc;
        DeserializationError error = deserializeJson(doc, response);
        
        if (!error && doc["success"].as<bool>()) {
            JsonArray cmds = doc["commands"].as<JsonArray>();
            for (JsonVariant cmd : cmds) {
                commands.add(cmd);
            }
            return true;
        }
    }
    
    return false;
}

bool ApiClient::sendCommandResponse(const String& commandId, bool success, const String& output, unsigned long durationMs) {
    JsonDocument doc;
    doc["commandId"] = commandId;
    doc["apiKey"] = _apiKey;
    doc["success"] = success;
    doc["output"] = output;
    doc["durationMs"] = durationMs;
    
    String body;
    serializeJson(doc, body);
    
    return httpRequest("POST", "/api/remote-adapters/" + _deviceId + "/commands/" + commandId + "/response", body);
}

bool ApiClient::pushTelemetry(const String& streamName, const String& metricName, double value, const String& unit) {
    JsonDocument doc;
    doc["apiKey"] = _apiKey;
    doc["streamName"] = streamName;
    doc["metricName"] = metricName;
    doc["value"] = value;
    doc["unit"] = unit;
    doc["timestamp"] = String(millis());
    
    String body;
    serializeJson(doc, body);
    
    return httpRequest("POST", "/api/remote-adapters/" + _deviceId + "/telemetry", body);
}

bool ApiClient::pushTelemetryBatch(const JsonArray& telemetryPoints) {
    JsonDocument doc;
    doc["apiKey"] = _apiKey;
    doc["telemetry"] = telemetryPoints;
    
    String body;
    serializeJson(doc, body);
    
    return httpRequest("POST", "/api/remote-adapters/" + _deviceId + "/telemetry/batch", body);
}

bool ApiClient::getDeviceStatus(JsonObject& status) {
    String response;
    String path = "/api/remote-adapters/" + _deviceId + "/status?apiKey=" + _apiKey;
    bool success = httpRequest("GET", path, "", &response);
    
    if (success) {
        JsonDocument doc;
        DeserializationError error = deserializeJson(doc, response);
        
        if (!error && doc["success"].as<bool>()) {
            status = doc["status"].as<JsonObject>();
            return true;
        }
    }
    
    return false;
}

bool ApiClient::isConnected() const {
    return _connected;
}

String ApiClient::getLastError() const {
    return _lastError;
}

bool ApiClient::httpRequest(const String& method, const String& path, const String& body, String* response) {
    String url = buildUrl(path);
    
    Serial.printf("[API] %s %s\n", method.c_str(), url.c_str());
    
    // Configure HTTPS
    #if ETOP_API_USE_SSL
        _http.begin(url);
        // For self-signed certificates, you can set the fingerprint
        // _http.setFingerprint(ETOP_API_SSL_FINGERPRINT);
        // Or disable certificate validation (NOT recommended for production)
        _http.setInsecure();  // Accept any certificate (for testing)
    #else
        _http.begin(url);
    #endif
    
    setHeaders(_http);
    
    int httpCode = -1;
    
    if (method == "GET") {
        httpCode = _http.GET();
    } else if (method == "POST") {
        httpCode = _http.POST(body);
    } else if (method == "PUT") {
        httpCode = _http.PUT(body);
    } else if (method == "DELETE") {
        httpCode = _http.sendRequest("DELETE");
    }
    
    bool success = (httpCode >= 200 && httpCode < 300);
    
    if (success && response) {
        *response = _http.getString();
    } else if (!success) {
        _lastError = "HTTP " + String(httpCode) + ": " + _http.errorToString(httpCode);
        Serial.printf("[API] Error: %s\n", _lastError.c_str());
    }
    
    _http.end();
    
    return success;
}

String ApiClient::buildUrl(const String& path) {
    #if ETOP_API_USE_SSL
        return "https://" + _host + path;
    #else
        return "http://" + _host + ":" + String(_port) + path;
    #endif
}

void ApiClient::setHeaders(HTTPClient& http) {
    http.addHeader("Content-Type", "application/json");
}
