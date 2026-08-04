import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        # We will use sed to insert the environment variable in docker-compose.yml
        commands = [
            "sed -i '/- Adapters__IsatPhone__ComPort=\\/dev\\/ttyACM0/a \\      - AsteriskCall__LocalRecordingPath=/app/recordings' /opt/etop/docker-compose.yml",
            "cat /opt/etop/docker-compose.yml"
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
