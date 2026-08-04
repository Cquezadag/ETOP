import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            'cd /opt/etop && docker compose build etop-api',
            'cd /opt/etop && docker compose up -d',
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            import sys
            sys.stdout.buffer.write(stdout.read())
            sys.stderr.buffer.write(stderr.read())
            exit_status = stdout.channel.recv_exit_status()
            if exit_status != 0:
                print(f"Failed with {exit_status}")
                break
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
