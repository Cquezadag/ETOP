import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.15", username="root", password="T3lr3ds4t")

# Check RSSI telemetry around the call times
# Also check Asterisk full log for the last two calls
stdin, stdout, _ = client.exec_command("grep -E \"(addpac_isatdock-0000003e|addpac_isatdock-0000003f)\" /var/log/asterisk/full 2>/dev/null | tail -30")
log = stdout.read().decode()
print("ASTERISK LOG:", log[:3000] if log else "No log file found")

# Alternative: check recent asterisk logs
stdin2, stdout2, _ = client.exec_command("ls /var/log/asterisk/")
print("\\nAsterisk log files:", stdout2.read().decode())

stdin3, stdout3, _ = client.exec_command("journalctl -u asterisk --since \"2026-08-03 20:48:00\" --until \"2026-08-03 20:56:00\" 2>/dev/null | grep -E \"(PJSIP|addpac|originate|answer|hangup|busy)\" | head -30")
print("\\nJournal:", stdout3.read().decode())
