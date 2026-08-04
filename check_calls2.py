import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.15", username="root", password="T3lr3ds4t")
# Check asterisk CDR for last calls
stdin, stdout, stderr = client.exec_command("asterisk -rx \"cdr show status\"")
print(stdout.read().decode())
# Check logs around 01:54
stdin2, stdout2, _ = client.exec_command("cat /var/log/asterisk/full 2>/dev/null | grep -A 3 \"01:54\" | head -60")
print(stdout2.read().decode())
stdin3, stdout3, _ = client.exec_command("ls /var/spool/asterisk/monitor/ 2>/dev/null | sort | tail -10")
print("Monitor files:", stdout3.read().decode())
