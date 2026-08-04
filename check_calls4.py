import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.15", username="root", password="T3lr3ds4t")

# Analyze the last 2 recordings using sox/ffprobe if available
# Penultima: 0000003e (4009004 bytes, 251 seconds) - 01:48:38 to 01:52:56 - OK (4min call)
# Ultima: 0000003f (407404 bytes, 26 seconds) - 01:54:54 to 01:55:20 - suena ocupado

print("=== PENULTIMA (0000003e - 251 seconds, ~4min) ===")
stdin, stdout, _ = client.exec_command("stat /var/spool/asterisk/monitor/etop_PJSIP_addpac_isatdock_0000003e_20260804_014838.wav")
print(stdout.read().decode())

print("=== ULTIMA (0000003f - 26 seconds) ===")
stdin2, stdout2, _ = client.exec_command("stat /var/spool/asterisk/monitor/etop_PJSIP_addpac_isatdock_0000003f_20260804_015447.wav")
print(stdout2.read().decode())

# Check if sox is available to analyze audio
stdin3, stdout3, _ = client.exec_command("which sox && sox /var/spool/asterisk/monitor/etop_PJSIP_addpac_isatdock_0000003f_20260804_015447.wav -n stat 2>&1 | head -20")
print("SOX STATS:", stdout3.read().decode())

# Check asterisk CDR for these calls
stdin4, stdout4, _ = client.exec_command("asterisk -rx \"cdr show status\"")
print("CDR:", stdout4.read().decode())
