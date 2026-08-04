import paramiko
import sys

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            'cat /opt/etop/docker-compose.yml',
            'docker exec etop-api env | grep FetchFromRemote'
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
