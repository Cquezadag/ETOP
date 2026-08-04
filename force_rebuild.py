import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.119", username="root", password="T3lr3ds4t$$2026..")
# Pull latest and force rebuild API
stdin, stdout, stderr = client.exec_command("cd /opt/etop && git pull origin main && docker compose build --no-cache etop-api && docker compose up -d --force-recreate etop-api")
print(stdout.read().decode())
print(stderr.read().decode())
