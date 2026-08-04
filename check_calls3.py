import paramiko
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("192.168.10.15", username="root", password="T3lr3ds4t")
# Buscar los archivos recientes en monitor
stdin, stdout, _ = client.exec_command("ls -la /var/spool/asterisk/monitor/ | grep \"Aug  3\" | tail -20")
print("Recent files:", stdout.read().decode())
stdin2, stdout2, _ = client.exec_command("ls -lt /var/spool/asterisk/monitor/ | head -20")
print("Latest files by time:", stdout2.read().decode())
