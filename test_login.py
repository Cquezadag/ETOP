import paramiko
import json

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        data = '{"email":"admin@etop.local","password":"Admin123!"}'
        cmd = f'curl -s -X POST http://localhost:3080/api/auth/login -H "Content-Type: application/json" -d \'{data}\''
        
        stdin, stdout, stderr = client.exec_command(cmd)
        import sys
        sys.stdout.buffer.write(stdout.read())
        sys.stderr.buffer.write(stderr.read())
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
