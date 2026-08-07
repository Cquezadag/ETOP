import paramiko
import sys
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
stdin, stdout, stderr = client.exec_command('docker exec etop-api curl -s http://localhost:8080/api/devices')
print(stdout.read().decode())
client.close()
