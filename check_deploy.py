import paramiko
import sys
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.119", username="root", password="T3lr3ds4t$$2026..")
stdin, stdout, stderr = client.exec_command("cd /opt/etop && git log --oneline -3 && docker ps --format \"table {{.Names}}\t{{.Status}}\"")
out = stdout.read().decode("utf-8", errors="replace")
print(out)
