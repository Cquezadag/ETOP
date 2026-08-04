import paramiko
import sys
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.15", username="root", password="T3lr3ds4t")
stdin, stdout, stderr = client.exec_command("tail -n 100 /var/log/asterisk/messages")
print(stdout.read().decode())
print(stderr.read().decode())
