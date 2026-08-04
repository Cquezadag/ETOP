import paramiko
import re

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "docker logs etop-api --tail 500 > /tmp/etop.log && cat /tmp/etop.log | grep -v 'GetHealthReport' | grep -v 'SwaggerUIMiddleware' | grep -B 20 'POST /api/devices/.*/commands responded 500' | tail -n 50"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            import sys
            sys.stdout.buffer.write(stdout.read())
            sys.stderr.buffer.write(stderr.read())
            
    finally:
        client.close()

if __name__ == '__main__':
    run()
