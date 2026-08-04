import paramiko
import sys

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            'docker exec etop-postgres psql -U postgres -d etop -c "SELECT \\"Id\\", \\"Status\\", \\"StartedAt\\", \\"FileSizeBytes\\", \\"RecordingPath\\" FROM recordings.\\"CallRecordings\\" ORDER BY \\"StartedAt\\" DESC LIMIT 10;"'
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            sys.stdout.buffer.write(stdout.read())
            sys.stderr.buffer.write(stderr.read())
            
    finally:
        client.close()

if __name__ == '__main__':
    run()
