#include "command_queue.h"
#include "config.h"

CommandQueue::CommandQueue(SerialHandler& serial, ApiClient& api)
    : _serial(serial)
    , _api(api)
    , _deviceId("")
    , _queueHead(0)
    , _queueTail(0)
    , _queueSize(0)
    , _processing(false)
    , _lastPollTime(0)
    , _pollInterval(COMMAND_POLL_INTERVAL_MS) {
}

CommandQueue::~CommandQueue() {
}

bool CommandQueue::begin(const String& deviceId) {
    _deviceId = deviceId;
    
    // Initialize queue
    _queueHead = 0;
    _queueTail = 0;
    _queueSize = 0;
    _processing = false;
    
    return true;
}

void CommandQueue::poll() {
    unsigned long now = millis();
    
    // Check if it's time to poll
    if (now - _lastPollTime < _pollInterval) {
        return;
    }
    
    _lastPollTime = now;
    
    // Poll for new commands
    JsonDocument doc;
    JsonArray commands = doc.to<JsonArray>();
    
    if (_api.pollCommands(commands)) {
        for (JsonVariant cmd : commands) {
            JsonObject cmdObj = cmd.as<JsonObject>();
            
            String id = cmdObj["id"].as<String>();
            String commandType = cmdObj["commandType"].as<String>();
            String parameters = "";
            
            // Extract parameters if present
            if (cmdObj.containsKey("parameters")) {
                serializeJson(cmdObj["parameters"], parameters);
            }
            
            // Add to queue
            if (!enqueue(id, commandType, parameters)) {
                Serial.println("Command queue full, dropping command: " + id);
            }
        }
    }
    
    // Process next command if not currently processing
    if (!_processing && _queueSize > 0) {
        processNext();
    }
}

void CommandQueue::processNext() {
    Command cmd;
    
    if (!dequeue(cmd)) {
        return;
    }
    
    _processing = true;
    cmd.status = CMD_IN_PROGRESS;
    cmd.startTime = millis();
    
    Serial.printf("Processing command: %s (%s)\n", 
                  cmd.commandType.c_str(), cmd.id.c_str());
    
    // Execute command
    String output = executeCommand(cmd.commandType, cmd.parameters);
    
    cmd.durationMs = millis() - cmd.startTime;
    cmd.output = output;
    cmd.status = (output.length() > 0 && output.indexOf("ERROR") < 0) 
                 ? CMD_COMPLETED : CMD_FAILED;
    
    // Send response to API
    bool success = (cmd.status == CMD_COMPLETED);
    _api.sendCommandResponse(cmd.id, success, cmd.output, cmd.durationMs);
    
    Serial.printf("Command completed: %s in %lu ms\n", 
                  cmd.commandType.c_str(), cmd.durationMs);
    
    _processing = false;
}

int CommandQueue::getQueueSize() const {
    return _queueSize;
}

bool CommandQueue::isProcessing() const {
    return _processing;
}

void CommandQueue::cancelAll() {
    _queueHead = 0;
    _queueTail = 0;
    _queueSize = 0;
    _processing = false;
}

bool CommandQueue::enqueue(const String& id, const String& commandType, const String& parameters) {
    if (_queueSize >= MAX_QUEUE_SIZE) {
        return false;
    }
    
    _queue[_queueTail].id = id;
    _queue[_queueTail].commandType = commandType;
    _queue[_queueTail].parameters = parameters;
    _queue[_queueTail].status = CMD_PENDING;
    _queue[_queueTail].output = "";
    _queue[_queueTail].startTime = 0;
    _queue[_queueTail].durationMs = 0;
    
    _queueTail = (_queueTail + 1) % MAX_QUEUE_SIZE;
    _queueSize++;
    
    return true;
}

bool CommandQueue::dequeue(Command& command) {
    if (_queueSize == 0) {
        return false;
    }
    
    command = _queue[_queueHead];
    
    _queueHead = (_queueHead + 1) % MAX_QUEUE_SIZE;
    _queueSize--;
    
    return true;
}

String CommandQueue::executeCommand(const String& commandType, const String& parameters) {
    String atCommand = mapToAtCommand(commandType, parameters);
    
    if (atCommand.length() == 0) {
        return "ERROR: Unknown command";
    }
    
    // Determine timeout based on command type
    unsigned long timeout = SERIAL_TIMEOUT_MS;
    if (commandType == "ATH" || commandType == "ATD") {
        timeout = 30000;  // 30 seconds for call commands
    } else if (commandType == "GET_GPS") {
        timeout = 10000;  // 10 seconds for GPS
    }
    
    return _serial.sendCommand(atCommand, timeout);
}

String CommandQueue::mapToAtCommand(const String& commandType, const String& parameters) {
    if (commandType == "GET_CSQ" || commandType == "GET_RSSI") {
        return AT_CMD_CSQ;
    } else if (commandType == "GET_GPS") {
        return AT_CMD_CGPSLOC;
    } else if (commandType == "GET_STATUS" || commandType == "GET_CPAS") {
        return AT_CMD_CPAS;
    } else if (commandType == "GET_CREG") {
        return AT_CMD_CREG;
    } else if (commandType == "GET_CPIN") {
        return AT_CMD_CPIN;
    } else if (commandType == "GET_IMEI") {
        return AT_CMD_GSN;
    } else if (commandType == "ATH") {
        return AT_CMD_ATH;
    } else if (commandType == "ATD") {
        // Parse phone number from parameters
        JsonDocument doc;
        DeserializationError error = deserializeJson(doc, parameters);
        
        if (!error && doc.containsKey("number")) {
            String number = doc["number"].as<String>();
            // Remove any non-digit characters except +
            String cleanNumber = "";
            for (unsigned int i = 0; i < number.length(); i++) {
                char c = number.charAt(i);
                if (isdigit(c) || c == '+') {
                    cleanNumber += c;
                }
            }
            return AT_CMD_ATD + cleanNumber + ";";
        }
        return "ERROR: Missing phone number";
    } else if (commandType == "GPS_ON") {
        return AT_CMD_CGPS1;
    } else if (commandType == "GPS_OFF") {
        return AT_CMD_CGPS0;
    } else if (commandType.startsWith("AT")) {
        // Raw AT command passthrough
        return commandType;
    }
    
    return "";
}

String CommandQueue::getCommandTypeString(const Command& cmd) const {
    return cmd.commandType;
}

String CommandQueue::getStatusString(CommandStatus status) const {
    switch (status) {
        case CMD_PENDING: return "pending";
        case CMD_IN_PROGRESS: return "in_progress";
        case CMD_COMPLETED: return "completed";
        case CMD_FAILED: return "failed";
        case CMD_TIMEOUT: return "timeout";
        default: return "unknown";
    }
}
