import paramiko
import sys
client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect('192.168.10.119', username='root', password='T3lr3ds4t2026..')
stdin, stdout, stderr = client.exec_command('docker exec etop-postgres psql -U postgres -d etop -c "SELECT \\\"Format\\\", \\\"FileSizeBytes\\\", \\\"RecordingPath\\\" FROM \\\"CallRecordings\\\" LIMIT 5;"')
print(stdout.read().decode())
print(stderr.read().decode())
