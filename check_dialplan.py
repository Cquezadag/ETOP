import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.15", username="root", password="T3lr3ds4t")
# Check outbound routes
stdin, stdout, _ = client.exec_command("asterisk -rx \"dialplan show from-internal-noxfer\"")
print("FROM-INTERNAL-NOXFER:", stdout.read().decode()[:2000])
stdin2, stdout2, _ = client.exec_command("asterisk -rx \"dialplan show from-internal-xfer\"")
print("FROM-INTERNAL-XFER:", stdout2.read().decode()[:2000])
stdin3, stdout3, _ = client.exec_command("grep -r \"addpac_isatdock\" /etc/asterisk/ --include=\"*.conf\" -l")
print("ADDPAC CONF FILES:", stdout3.read().decode())
stdin4, stdout4, _ = client.exec_command("grep -A 10 \"addpac_isatdock\" /etc/asterisk/extensions_additional.conf | head -50")
print("ADDPAC ROUTES:", stdout4.read().decode())
