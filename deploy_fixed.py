import paramiko
import sys
import codecs

# Fix console encoding for windows
sys.stdout = codecs.getwriter('utf8')(sys.stdout.buffer, 'strict')
sys.stderr = codecs.getwriter('utf8')(sys.stderr.buffer, 'strict')

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            'cd /opt/etop && git reset --hard HEAD',
            'cd /opt/etop && git pull origin main',
            'cd /opt/etop && docker compose build etop-client',
            'cd /opt/etop && docker compose build etop-api',
            'cd /opt/etop && docker compose up -d'
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            sys.stdout.write(stdout.read().decode('utf-8', 'ignore'))
            sys.stderr.write(stderr.read().decode('utf-8', 'ignore'))
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
