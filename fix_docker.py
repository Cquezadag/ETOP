import paramiko
import sys
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.119", username="root", password="T3lr3ds4t$$2026..")
stdin, stdout, stderr = client.exec_command("cd /opt/etop && docker compose down && docker rm -f 96d02ed3ba59_etop-api || true && docker compose up -d --force-recreate")
print(stdout.read().decode())
print(stderr.read().decode())
