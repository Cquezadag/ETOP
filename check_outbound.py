import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.15", username="root", password="T3lr3ds4t")
# Check outbound routes that handle 9+number pattern
stdin, stdout, _ = client.exec_command("asterisk -rx \"dialplan show from-internal-additional\"")
print("FROM-INTERNAL-ADDITIONAL (first 3000):", stdout.read().decode()[:3000])
stdin2, stdout2, _ = client.exec_command("grep -n \"^exten.*9[._]\" /etc/asterisk/extensions_additional.conf | head -20")
print("9 PREFIX PATTERNS:", stdout2.read().decode())
stdin3, stdout3, _ = client.exec_command("grep -A 5 \"pattern.*9\.\" /etc/asterisk/extensions_additional.conf | head -40")
print("OUTBOUND 9 ROUTE:", stdout3.read().decode())
