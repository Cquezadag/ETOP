#ifndef SERIAL_HANDLER_H
#define SERIAL_HANDLER_H

#include <Arduino.h>
#include <string>

class SerialHandler {
public:
    SerialHandler();
    ~SerialHandler();
    
    // Initialize serial connection to IsatDock
    bool begin(unsigned long baudRate = 19200);
    
    // Send AT command and wait for response
    // Returns the response string, empty on failure
    String sendCommand(const String& command, unsigned long timeoutMs = 5000);
    
    // Send raw bytes and receive response
    bool sendRaw(const uint8_t* data, size_t len, uint8_t* response, size_t* responseLen, unsigned long timeoutMs = 5000);
    
    // Check if serial is connected
    bool isConnected() const;
    
    // Flush serial buffers
    void flush();
    
    // Get last error
    String getLastError() const;

private:
    HardwareSerial* _serial;
    bool _connected;
    String _lastError;
    SemaphoreHandle_t _mutex;
    
    // Read response until OK/ERROR or timeout
    String readResponse(unsigned long timeoutMs);
    
    // Wait for specific string in response
    bool waitForString(const String& target, unsigned long timeoutMs);
};

#endif // SERIAL_HANDLER_H
