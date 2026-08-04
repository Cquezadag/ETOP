import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.15", username="root", password="T3lr3ds4t")

# Check telemetry/RSSI from the ETOP API during both calls
# Penultima: 01:48:38 - 01:52:56 UTC (canal 0000003e)
# Ultima: 01:54:54 - 01:55:20 UTC (canal 0000003f)

# Check Asterisk log for the penultimate call
stdin, stdout, _ = client.exec_command("grep -E \"0000003e\" /var/log/asterisk/full | grep -E \"(answered|hangup|busy|BUSY|bridge|monitor|originate)\" | head -20")
print("PENULTIMA (0000003e):", stdout.read().decode())

stdin2, stdout2, _ = client.exec_command("grep -E \"0000003f\" /var/log/asterisk/full | grep -E \"(answered|hangup|busy|BUSY|bridge|monitor|originate|making progress)\" | head -20")
print("ULTIMA (0000003f):", stdout2.read().decode())

# Check if last call was actually answered (not just busy)
stdin3, stdout3, _ = client.exec_command("grep \"0000003f\" /var/log/asterisk/full | grep -i \"answer\" | head -10")
print("ULTIMA ANSWER:", stdout3.read().decode())

# Check sox analysis on penultimate
stdin4, stdout4, _ = client.exec_command("sox /var/spool/asterisk/monitor/etop_PJSIP_addpac_isatdock_0000003e_20260804_014838.wav -n stat 2>&1 | head -10")
print("SOX PENULTIMA:", stdout4.read().decode())
