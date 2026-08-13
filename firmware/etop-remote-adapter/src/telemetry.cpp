#include "telemetry.h"
#include "config.h"

Telemetry::Telemetry(SerialHandler& serial, ApiClient& api)
    : _serial(serial)
    , _api(api)
    , _deviceId("")
    , _lastCsqPoll(0)
    , _lastCregPoll(0)
    , _lastCpinPoll(0)
    , _lastDeviceInfoPoll(0)
    , _lastTelemetryPush(0)
    , _csqIdleInterval(CSQ_IDLE_INTERVAL_MS)
    , _csqActiveInterval(CSQ_ACTIVE_INTERVAL_MS)
    , _cregInterval(1800000)   // 30 minutes
    , _cpinInterval(3600000)   // 60 minutes
    , _deviceInfoInterval(3600000)  // 60 minutes
    , _telemetryPushInterval(5000) {  // 5 seconds
    
    // Initialize with invalid values
    _lastSignalQuality = {-1, -1, false};
    _lastGpsPosition = {0.0, 0.0, 0.0, false};
    _lastDeviceStatus = {-1, false};
    _lastSimStatus = {false, false};
    _lastNetworkRegistration = {-1, false};
    _lastDeviceInfo = {"", "", false};
}

Telemetry::~Telemetry() {
}

bool Telemetry::begin(const String& deviceId) {
    _deviceId = deviceId;
    
    // Initial telemetry poll
    poll(false);
    
    return true;
}

void Telemetry::poll(bool isInCall) {
    unsigned long now = millis();
    unsigned long csqInterval = isInCall ? _csqActiveInterval : _csqIdleInterval;
    
    // Poll CSQ
    if (now - _lastCsqPoll >= csqInterval) {
        SignalQuality sq = getSignalQuality();
        if (sq.valid) {
            pushTelemetry("signal-quality", "rssi", sq.rssi, "idx");
            pushTelemetry("signal-quality", "ber", sq.ber, "idx");
        }
        _lastCsqPoll = now;
    }
    
    // Poll CPAS
    if (now - _lastTelemetryPush >= _telemetryPushInterval) {
        DeviceStatus status = getDeviceStatus();
        if (status.valid) {
            pushTelemetry("call-status", "phone-activity", status.phoneActivity, "status");
        }
        _lastTelemetryPush = now;
    }
    
    // Poll CREG (less frequent)
    if (now - _lastCregPoll >= _cregInterval) {
        NetworkRegistration reg = getNetworkRegistration();
        if (reg.valid) {
            pushTelemetry("network-registration", "registration-status", reg.status, "status");
        }
        _lastCregPoll = now;
    }
    
    // Poll CPIN (less frequent)
    if (now - _lastCpinPoll >= _cpinInterval) {
        SimStatus sim = getSimStatus();
        if (sim.valid) {
            pushTelemetry("sim-status", "sim-status", sim.ready ? 1 : 0, "status");
        }
        _lastCpinPoll = now;
    }
    
    // Poll device info (less frequent)
    if (now - _lastDeviceInfoPoll >= _deviceInfoInterval) {
        DeviceInfo info = getDeviceInfo();
        if (info.valid) {
            // Device info is not pushed as telemetry, but stored locally
        }
        _lastDeviceInfoPoll = now;
    }
}

SignalQuality Telemetry::getSignalQuality() {
    String response = _serial.sendCommand(AT_CMD_CSQ, 3000);
    _lastSignalQuality = parseCSQ(response);
    return _lastSignalQuality;
}

GpsPosition Telemetry::getGpsPosition() {
    // Enable GNSS first
    _serial.sendCommand(AT_CMD_CGPS1, 2000);
    delay(1000);
    
    String response = _serial.sendCommand(AT_CMD_CGPSLOC, 5000);
    _lastGpsPosition = parseGPS(response);
    return _lastGpsPosition;
}

DeviceStatus Telemetry::getDeviceStatus() {
    String response = _serial.sendCommand(AT_CMD_CPAS, 2000);
    _lastDeviceStatus = parseCPAS(response);
    return _lastDeviceStatus;
}

SimStatus Telemetry::getSimStatus() {
    String response = _serial.sendCommand(AT_CMD_CPIN, 2000);
    _lastSimStatus = parseCPIN(response);
    return _lastSimStatus;
}

NetworkRegistration Telemetry::getNetworkRegistration() {
    String response = _serial.sendCommand(AT_CMD_CREG, 2000);
    _lastNetworkRegistration = parseCREG(response);
    return _lastNetworkRegistration;
}

DeviceInfo Telemetry::getDeviceInfo() {
    DeviceInfo info;
    
    // Get IMEI
    String imeiResponse = _serial.sendCommand(AT_CMD_GSN, 2000);
    int imeiStart = imeiResponse.indexOf("\r\n");
    int imeiEnd = imeiResponse.indexOf("\r\n", imeiStart + 2);
    if (imeiStart >= 0 && imeiEnd > imeiStart) {
        info.imei = imeiResponse.substring(imeiStart + 2, imeiEnd);
        info.imei.trim();
    }
    
    // IMSI requires SIM card access
    String imsiResponse = _serial.sendCommand("AT+CIMI", 2000);
    int imsiStart = imsiResponse.indexOf("\r\n");
    int imsiEnd = imsiResponse.indexOf("\r\n", imsiStart + 2);
    if (imsiStart >= 0 && imsiEnd > imsiStart) {
        info.imsi = imsiResponse.substring(imsiStart + 2, imsiEnd);
        info.imsi.trim();
    }
    
    info.valid = info.imei.length() > 0;
    _lastDeviceInfo = info;
    
    return info;
}

bool Telemetry::isCallActive() const {
    return _lastDeviceStatus.valid && _lastDeviceStatus.phoneActivity == 3;
}

SignalQuality Telemetry::getLastSignalQuality() const {
    return _lastSignalQuality;
}

GpsPosition Telemetry::getLastGpsPosition() const {
    return _lastGpsPosition;
}

DeviceStatus Telemetry::getLastDeviceStatus() const {
    return _lastDeviceStatus;
}

SignalQuality Telemetry::parseCSQ(const String& response) {
    SignalQuality sq = {-1, -1, false};
    
    // Response format: +CSQ: <rssi>,<ber>\r\nOK
    int csqStart = response.indexOf("+CSQ:");
    if (csqStart >= 0) {
        int commaPos = response.indexOf(",", csqStart);
        int endPos = response.indexOf("\r\n", commaPos);
        
        if (commaPos >= 0 && endPos > commaPos) {
            sq.rssi = response.substring(csqStart + 6, commaPos).toInt();
            sq.ber = response.substring(commaPos + 1, endPos).toInt();
            sq.valid = (sq.rssi >= 0 && sq.rssi <= 31);
        }
    }
    
    return sq;
}

GpsPosition Telemetry::parseGPS(const String& response) {
    GpsPosition gps = {0.0, 0.0, 0.0, false};
    
    // Response format: +QGPSLOC: <lat>,<lon>,<alt>,...
    int gpsStart = response.indexOf("+QGPSLOC:");
    if (gpsStart >= 0) {
        int firstComma = response.indexOf(",", gpsStart);
        int secondComma = response.indexOf(",", firstComma + 1);
        int thirdComma = response.indexOf(",", secondComma + 1);
        
        if (firstComma >= 0 && secondComma >= 0 && thirdComma >= 0) {
            gps.latitude = response.substring(gpsStart + 10, firstComma).toDouble();
            gps.longitude = response.substring(firstComma + 1, secondComma).toDouble();
            gps.altitude = response.substring(secondComma + 1, thirdComma).toDouble();
            gps.valid = true;
        }
    }
    
    return gps;
}

DeviceStatus Telemetry::parseCPAS(const String& response) {
    DeviceStatus status = {-1, false};
    
    // Response format: +CPAS: <status>\r\nOK
    int cpasStart = response.indexOf("+CPAS:");
    if (cpasStart >= 0) {
        int endPos = response.indexOf("\r\n", cpasStart);
        if (endPos > cpasStart) {
            status.phoneActivity = response.substring(cpasStart + 6, endPos).toInt();
            status.valid = (status.phoneActivity >= 0 && status.phoneActivity <= 4);
        }
    }
    
    return status;
}

SimStatus Telemetry::parseCPIN(const String& response) {
    SimStatus sim = {false, false};
    
    // Response format: +CPIN: <pin>\r\nOK
    int cpinStart = response.indexOf("+CPIN:");
    if (cpinStart >= 0) {
        int endPos = response.indexOf("\r\n", cpinStart);
        if (endPos > cpinStart) {
            String pin = response.substring(cpinStart + 6, endPos);
            pin.trim();
            sim.ready = (pin == "READY");
            sim.valid = true;
        }
    }
    
    return sim;
}

NetworkRegistration Telemetry::parseCREG(const String& response) {
    NetworkRegistration reg = {-1, false};
    
    // Response format: +CREG: <stat>[,<lac>,<ci>]\r\nOK
    int cregStart = response.indexOf("+CREG:");
    if (cregStart >= 0) {
        int firstComma = response.indexOf(",", cregStart);
        int endPos = response.indexOf("\r\n", cregStart);
        
        if (firstComma >= 0 && endPos > firstComma) {
            reg.status = response.substring(cregStart + 7, firstComma).toInt();
            reg.valid = true;
        } else if (endPos > cregStart) {
            reg.status = response.substring(cregStart + 7, endPos).toInt();
            reg.valid = true;
        }
    }
    
    return reg;
}

void Telemetry::pushTelemetry(const String& streamName, const String& metricName, double value, const String& unit) {
    _api.pushTelemetry(streamName, metricName, value, unit);
}

void Telemetry::pushTelemetryBatch() {
    JsonDocument doc;
    JsonArray telemetryArray = doc.to<JsonArray>();
    
    // Add signal quality
    if (_lastSignalQuality.valid) {
        JsonObject rssi = telemetryArray.add<JsonObject>();
        rssi["streamName"] = "signal-quality";
        rssi["metricName"] = "rssi";
        rssi["value"] = _lastSignalQuality.rssi;
        rssi["unit"] = "idx";
        
        JsonObject ber = telemetryArray.add<JsonObject>();
        ber["streamName"] = "signal-quality";
        ber["metricName"] = "ber";
        ber["value"] = _lastSignalQuality.ber;
        ber["unit"] = "idx";
    }
    
    // Add device status
    if (_lastDeviceStatus.valid) {
        JsonObject status = telemetryArray.add<JsonObject>();
        status["streamName"] = "call-status";
        status["metricName"] = "phone-activity";
        status["value"] = _lastDeviceStatus.phoneActivity;
        status["unit"] = "status";
    }
    
    // Push batch
    _api.pushTelemetryBatch(telemetryArray);
}
