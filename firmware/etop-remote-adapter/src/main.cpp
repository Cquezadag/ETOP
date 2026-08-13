#include <Arduino.h>
#include "config.h"
#include "serial_handler.h"
#include "api_client.h"
#include "wifi_manager.h"
#include "telemetry.h"
#include "command_queue.h"

// Global objects
SerialHandler serial;
ApiClient api;
WifiManager wifi;
Telemetry telemetry(serial, api);
CommandQueue commandQueue(serial, api);

// Device configuration
String deviceId = DEVICE_ID;
String apiKey = API_KEY;

// Timing
unsigned long lastHeartbeat = 0;
unsigned long heartbeatInterval = HEARTBEAT_INTERVAL_MS;

// LED state
bool ledState = false;
unsigned long lastLedToggle = 0;
unsigned long ledPattern = LED_PATTERN_IDLE;

// State machine
enum AppState {
    APP_INIT,
    APP_CONNECTING_WIFI,
    APP_REGISTERING,
    APP_RUNNING,
    APP_ERROR
};

AppState appState = APP_INIT;
String errorMessage = "";

// Function prototypes
void setupLed();
void updateLed();
void handleError(const String& error);
void printWelcome();
void printStatus();

void setup() {
    // Initialize serial for debug output
    Serial.begin(115200);
    delay(1000);
    
    printWelcome();
    
    // Initialize LED
    setupLed();
    
    // Initialize serial handler for IsatDock
    Serial.println("[INIT] Initializing serial connection to IsatDock...");
    if (!serial.begin(SERIAL_BAUD_RATE)) {
        handleError("Failed to connect to IsatDock");
        return;
    }
    Serial.println("[INIT] Serial connection established");
    
    // Initialize WiFi
    Serial.println("[INIT] Connecting to WiFi...");
    appState = APP_CONNECTING_WIFI;
    if (!wifi.connect(WIFI_SSID, WIFI_PASSWORD)) {
        handleError("Failed to connect to WiFi");
        return;
    }
    Serial.println("[INIT] WiFi connected");
    
    // Initialize API client
    Serial.println("[INIT] Initializing API client...");
    if (!api.begin(ETOP_API_HOST, ETOP_API_PORT, apiKey)) {
        handleError("Failed to initialize API client");
        return;
    }
    Serial.println("[INIT] API client initialized");
    
    // Register adapter with API
    Serial.println("[INIT] Registering adapter with API...");
    appState = APP_REGISTERING;
    if (!api.registerAdapter(deviceId, "ESP32 Remote Adapter")) {
        handleError("Failed to register adapter");
        return;
    }
    Serial.println("[INIT] Adapter registered successfully");
    
    // Initialize telemetry
    Serial.println("[INIT] Initializing telemetry...");
    if (!telemetry.begin(deviceId)) {
        handleError("Failed to initialize telemetry");
        return;
    }
    Serial.println("[INIT] Telemetry initialized");
    
    // Initialize command queue
    Serial.println("[INIT] Initializing command queue...");
    if (!commandQueue.begin(deviceId)) {
        handleError("Failed to initialize command queue");
        return;
    }
    Serial.println("[INIT] Command queue initialized");
    
    // All good
    appState = APP_RUNNING;
    ledPattern = LED_PATTERN_CONNECTED;
    
    Serial.println("[INIT] ========================================");
    Serial.println("[INIT] ETOP Remote Adapter Ready!");
    Serial.println("[INIT] ========================================");
    printStatus();
}

void loop() {
    // Update LED
    updateLed();
    
    // Check WiFi connection
    if (!wifi.isConnected()) {
        Serial.println("[WIFI] Connection lost, attempting reconnection...");
        if (!wifi.reconnect()) {
            handleError("WiFi reconnection failed");
            delay(5000);
            return;
        }
    }
    
    // Check app state
    switch (appState) {
        case APP_INIT:
        case APP_CONNECTING_WIFI:
        case APP_REGISTERING:
            // Should not be in these states during loop
            delay(1000);
            break;
            
        case APP_RUNNING:
            // Send heartbeat
            if (millis() - lastHeartbeat >= heartbeatInterval) {
                api.sendHeartbeat();
                lastHeartbeat = millis();
            }
            
            // Poll telemetry
            telemetry.poll(telemetry.isCallActive());
            
            // Poll commands
            commandQueue.poll();
            
            // Small delay to prevent watchdog issues
            delay(10);
            break;
            
        case APP_ERROR:
            // Try to recover
            Serial.println("[ERROR] Attempting recovery...");
            delay(5000);
            
            // Reset state
            appState = APP_INIT;
            errorMessage = "";
            
            // Reinitialize
            setup();
            break;
    }
}

void setupLed() {
    pinMode(LED_PIN, OUTPUT);
    digitalWrite(LED_PIN, LOW);
}

void updateLed() {
    unsigned long now = millis();
    
    if (now - lastLedToggle >= ledPattern) {
        ledState = !ledState;
        digitalWrite(LED_PIN, ledState ? HIGH : LOW);
        lastLedToggle = now;
    }
}

void handleError(const String& error) {
    Serial.printf("[ERROR] %s\n", error.c_str());
    errorMessage = error;
    appState = APP_ERROR;
    ledPattern = LED_PATTERN_ERROR;
}

void printWelcome() {
    Serial.println();
    Serial.println("========================================");
    Serial.println("   ETOP Remote Adapter v1.0.0");
    Serial.println("   ESP32-S3 Firmware");
    Serial.println("========================================");
    Serial.println();
}

void printStatus() {
    Serial.println("[STATUS] Current Configuration:");
    Serial.printf("  Device ID: %s\n", deviceId.c_str());
    Serial.printf("  API Host: %s:%d\n", ETOP_API_HOST, ETOP_API_PORT);
    Serial.printf("  WiFi SSID: %s\n", WIFI_SSID);
    Serial.printf("  Serial Baud: %d\n", SERIAL_BAUD_RATE);
    Serial.println();
    
    Serial.println("[STATUS] Current State:");
    Serial.printf("  WiFi: %s\n", wifi.isConnected() ? "Connected" : "Disconnected");
    Serial.printf("  IP Address: %s\n", wifi.getIPAddress().c_str());
    Serial.printf("  Signal Strength: %d dBm\n", wifi.getSignalStrength());
    Serial.printf("  IsatDock: %s\n", serial.isConnected() ? "Connected" : "Disconnected");
    Serial.printf("  API: %s\n", api.isConnected() ? "Connected" : "Disconnected");
    Serial.println();
}
