#ifndef COMMAND_QUEUE_H
#define COMMAND_QUEUE_H

#include <Arduino.h>
#include <ArduinoJson.h>
#include "serial_handler.h"
#include "api_client.h"

// Command status enum
enum CommandStatus {
    CMD_PENDING,
    CMD_IN_PROGRESS,
    CMD_COMPLETED,
    CMD_FAILED,
    CMD_TIMEOUT
};

// Command structure
struct Command {
    String id;
    String commandType;
    String parameters;
    CommandStatus status;
    String output;
    unsigned long startTime;
    unsigned long durationMs;
};

// Command queue size
#define MAX_QUEUE_SIZE 10

class CommandQueue {
public:
    CommandQueue(SerialHandler& serial, ApiClient& api);
    ~CommandQueue();
    
    // Initialize command queue
    bool begin(const String& deviceId);
    
    // Poll for new commands from API
    void poll();
    
    // Process next command in queue
    void processNext();
    
    // Get queue status
    int getQueueSize() const;
    bool isProcessing() const;
    
    // Cancel all pending commands
    void cancelAll();

private:
    SerialHandler& _serial;
    ApiClient& _api;
    String _deviceId;
    
    // Command queue
    Command _queue[MAX_QUEUE_SIZE];
    int _queueHead;
    int _queueTail;
    int _queueSize;
    bool _processing;
    
    // Timing
    unsigned long _lastPollTime;
    unsigned long _pollInterval;
    
    // Add command to queue
    bool enqueue(const String& id, const String& commandType, const String& parameters);
    
    // Remove command from queue
    bool dequeue(Command& command);
    
    // Execute command on IsatDock
    String executeCommand(const String& commandType, const String& parameters);
    
    // Map logical command to AT command
    String mapToAtCommand(const String& commandType, const String& parameters);
    
    // Get command type string
    String getCommandTypeString(const Command& cmd) const;
    
    // Get command status string
    String getStatusString(CommandStatus status) const;
};

#endif // COMMAND_QUEUE_H
