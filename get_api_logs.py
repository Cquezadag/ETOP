import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.119", username="root", password="T3lr3ds4t$$2026..")
stdin, stdout, stderr = client.exec_command("docker logs --tail 80 etop-api 2>&1 | grep -E \"(ATH|Hangup|hangup|ForceHangup|HangupAsync|channel|Channel)\"")
print(stdout.read().decode())
