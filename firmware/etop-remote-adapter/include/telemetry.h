#ifndef TELEMETRY_H
#define TELEMETRY_H

#include <Arduino.h>
#include "serial_handler.h"
#include "api_client.h"

// Telemetry data structures
struct SignalQuality {
    int rssi;       // 0-31
    int ber;        // 0-7
    bool valid;
};

struct GpsPosition {
    double latitude;
    double longitude;
    double altitude;
    bool valid;
};

struct DeviceStatus {
    int phoneActivity;  // 0=ready, 1=unknown, 2=ring, 3=call, 4=asleep
    bool valid;
};

struct SimStatus {
    bool ready;
    bool valid;
};

struct NetworkRegistration {
    int status;  // 0=not registered, 1=registered, 2=searching, 3=denied, 4=unknown, 5=roaming
    bool valid;
};

struct DeviceInfo {
    String imei;
    String imsi;
    bool valid;
};

class Telemetry {
public:
    Telemetry(SerialHandler& serial, ApiClient& api);
    ~Telemetry();
    
    // Initialize telemetry system
    bool begin(const String& deviceId);
    
    // Poll all telemetry (call this periodically)
    void poll(bool isInCall);
    
    // Force poll specific metrics
    SignalQuality getSignalQuality();
    GpsPosition getGpsPosition();
    DeviceStatus getDeviceStatus();
    SimStatus getSimStatus();
    NetworkRegistration getNetworkRegistration();
    DeviceInfo getDeviceInfo();
    
    // Check if call is active
    bool isCallActive() const;
    
    // Get last known values
    SignalQuality getLastSignalQuality() const;
    GpsPosition getLastGpsPosition() const;
    DeviceStatus getLastDeviceStatus() const;

private:
    SerialHandler& _serial;
    ApiClient& _api;
    String _deviceId;
    
    // Last known values
    SignalQuality _lastSignalQuality;
    GpsPosition _lastGpsPosition;
    DeviceStatus _lastDeviceStatus;
    SimStatus _lastSimStatus;
    NetworkRegistration _lastNetworkRegistration;
    DeviceInfo _lastDeviceInfo;
    
    // Timing
    unsigned long _lastCsqPoll;
    unsigned long _lastCregPoll;
    unsigned long _lastCpinPoll;
    unsigned long _lastDeviceInfoPoll;
    unsigned long _lastTelemetryPush;
    
    // Intervals
    unsigned long _csqIdleInterval;
    unsigned long _csqActiveInterval;
    unsigned long _cregInterval;
    unsigned long _cpinInterval;
    unsigned long _deviceInfoInterval;
    unsigned long _telemetryPushInterval;
    
    // Parse CSQ response
    SignalQuality parseCSQ(const String& response);
    
    // Parse GPS response
    GpsPosition parseGPS(const String& response);
    
    // Parse CPAS response
    DeviceStatus parseCPAS(const String& response);
    
    // Parse CPIN response
    SimStatus parseCPIN(const String& response);
    
    // Parse CREG response
    NetworkRegistration parseCREG(const String& response);
    
    // Parse IMEI/IMSI response
    DeviceInfo parseDeviceInfo(const String& response);
    
    // Push telemetry to API
    void pushTelemetry(const String& streamName, const String& metricName, double value, const String& unit);
    
    // Push batch telemetry
    void pushTelemetryBatch();
};

#endif // TELEMETRY_H
