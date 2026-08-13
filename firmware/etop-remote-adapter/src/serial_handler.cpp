#include "serial_handler.h"
#include "config.h"

SerialHandler::SerialHandler() 
    : _serial(&Serial1)  // USB CDC on ESP32-S3
    , _connected(false)
    , _lastError("")
    , _mutex(NULL) {
    _mutex = xSemaphoreCreateMutex();
}

SerialHandler::~SerialHandler() {
    if (_mutex) {
        vSemaphoreDelete(_mutex);
    }
}

bool SerialHandler::begin(unsigned long baudRate) {
    if (_mutex) xSemaphoreTake(_mutex, portMAX_DELAY);
    
    // Initialize USB CDC serial for ESP32-S3
    // Serial1 is USB CDC by default on ESP32-S3
    _serial->begin(baudRate, SERIAL_8N1);
    _serial->setTimeout(SERIAL_TIMEOUT_MS);
    
    delay(1000);  // Wait for serial to stabilize
    
    // Test connection with AT command
    String response = sendCommand("AT", 1000);
    _connected = response.indexOf("OK") >= 0;
    
    if (!_connected) {
        _lastError = "Failed to connect to device";
    }
    
    if (_mutex) xSemaphoreGive(_mutex);
    
    return _connected;
}

String SerialHandler::sendCommand(const String& command, unsigned long timeoutMs) {
    if (_mutex) xSemaphoreTake(_mutex, portMAX_DELAY);
    
    String response = "";
    
    if (!_serial) {
        _lastError = "Serial not initialized";
        if (_mutex) xSemaphoreGive(_mutex);
        return response;
    }
    
    // Clear any pending data
    _serial->flush();
    while (_serial->available()) {
        _serial->read();
    }
    
    // Send command with carriage return
    _serial->println(command);
    
    // Read response
    response = readResponse(timeoutMs);
    
    if (_mutex) xSemaphoreGive(_mutex);
    
    return response;
}

bool SerialHandler::sendRaw(const uint8_t* data, size_t len, uint8_t* response, size_t* responseLen, unsigned long timeoutMs) {
    if (_mutex) xSemaphoreTake(_mutex, portMAX_DELAY);
    
    bool success = false;
    
    if (!_serial) {
        _lastError = "Serial not initialized";
        if (_mutex) xSemaphoreGive(_mutex);
        return false;
    }
    
    // Clear any pending data
    _serial->flush();
    while (_serial->available()) {
        _serial->read();
    }
    
    // Send raw data
    _serial->write(data, len);
    
    // Wait for response
    unsigned long startTime = millis();
    size_t received = 0;
    
    while ((millis() - startTime) < timeoutMs) {
        if (_serial->available()) {
            int bytesRead = _serial->read(response + received, *responseLen - received);
            if (bytesRead > 0) {
                received += bytesRead;
                
                // Check for OK/ERROR
                String partialResponse = String((char*)response, received);
                if (partialResponse.indexOf("OK") >= 0 || partialResponse.indexOf("ERROR") >= 0) {
                    success = true;
                    break;
                }
            }
        }
        delay(1);
    }
    
    *responseLen = received;
    
    if (_mutex) xSemaphoreGive(_mutex);
    
    return success;
}

String SerialHandler::readResponse(unsigned long timeoutMs) {
    String response = "";
    unsigned long startTime = millis();
    
    while ((millis() - startTime) < timeoutMs) {
        if (_serial->available()) {
            char c = _serial->read();
            response += c;
            
            // Check for OK or ERROR
            if (response.indexOf("OK") >= 0 || response.indexOf("ERROR") >= 0) {
                break;
            }
        }
        delay(1);
    }
    
    return response;
}

bool SerialHandler::isConnected() const {
    return _connected;
}

void SerialHandler::flush() {
    if (_mutex) xSemaphoreTake(_mutex, portMAX_DELAY);
    
    if (_serial) {
        _serial->flush();
        while (_serial->available()) {
            _serial->read();
        }
    }
    
    if (_mutex) xSemaphoreGive(_mutex);
}

String SerialHandler::getLastError() const {
    return _lastError;
}
