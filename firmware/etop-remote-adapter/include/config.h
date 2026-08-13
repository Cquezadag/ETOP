#ifndef CONFIG_H
#define CONFIG_H

// WiFi Configuration
#define WIFI_SSID "YOUR_WIFI_SSID"
#define WIFI_PASSWORD "YOUR_WIFI_PASSWORD"
#define WIFI_TIMEOUT_MS 15000

// ETOP API Configuration (HTTPS + Domain)
#define ETOP_API_HOST "isat.telredsat.top"
#define ETOP_API_PORT 443
#define ETOP_API_USE_SSL true
#define ETOP_API_BASE_URL "https://isat.telredsat.top"

// SSL Certificate (for self-signed certs, leave empty to skip validation)
// For production, use the full certificate chain
#define ETOP_API_SSL_FINGERPRINT ""  // Optional: SHA1 fingerprint of certificate

// Device Configuration
#define DEVICE_ID "esp32-remote-office-001"  // Unique device identifier
#define API_KEY "etop-remote-RkEHTfHEpwYOKFJ36RbhdONzXMZs41bd"  // Generated for esp32-remote-office-001

// Serial Configuration (USB CDC for ESP32-S3)
#define SERIAL_BAUD_RATE 19200
#define SERIAL_TIMEOUT_MS 5000

// Telemetry Intervals (milliseconds)
#define TELEMETRY_IDLE_INTERVAL_MS 900000   // 15 minutes
#define TELEMETRY_ACTIVE_INTERVAL_MS 5000   // 5 seconds
#define CSQ_IDLE_INTERVAL_MS 900000         // 15 minutes
#define CSQ_ACTIVE_INTERVAL_MS 5000         // 5 seconds
#define HEARTBEAT_INTERVAL_MS 30000         // 30 seconds
#define COMMAND_POLL_INTERVAL_MS 1000       // 1 second

// AT Command Mapping
#define AT_CMD_CSQ "AT+CSQ"
#define AT_CMD_CGPSLOC "AT+QGPSLOC=2"
#define AT_CMD_CPAS "AT+CPAS"
#define AT_CMD_CREG "AT+CREG?"
#define AT_CMD_CPIN "AT+CPIN?"
#define AT_CMD_GSN "AT+GSN"
#define AT_CMD_ATH "ATH"
#define AT_CMD_ATD "ATD"
#define AT_CMD_CGPS1 "AT+QGPS=1"
#define AT_CMD_CGPS0 "AT+QGPS=0"

// Buffer Sizes
#define RX_BUFFER_SIZE 512
#define TX_BUFFER_SIZE 256
#define JSON_BUFFER_SIZE 1024
#define MAX_COMMAND_LENGTH 128

// LED Pin (built-in)
#define LED_PIN 48

// Status LED Patterns
#define LED_PATTERN_IDLE 1000      // Slow blink
#define LED_PATTERN_CONNECTED 500  // Medium blink
#define LED_PATTERN_CALL 200       // Fast blink
#define LED_PATTERN_ERROR 100      // Very fast blink

#endif // CONFIG_H
