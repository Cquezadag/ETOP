import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.119", username="root", password="T3lr3ds4t$$2026..")
stdin, stdout, stderr = client.exec_command("docker logs --tail 150 etop-api 2>&1")
out = stdout.read().decode() + stderr.read().decode()
print(out[-4000:])
