import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.15", username="root", password="T3lr3ds4t")
stdin, stdout, stderr = client.exec_command("cat /etc/asterisk/manager.conf | head -40")
print("MANAGER.CONF:", stdout.read().decode())
stdin2, stdout2, _ = client.exec_command("cat /etc/asterisk/manager_custom.conf")
print("MANAGER CUSTOM:", stdout2.read().decode())
