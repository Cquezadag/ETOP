import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "cd /app && git pull origin main && docker-compose up -d",
            "docker exec etop-postgres psql -U postgres -d etop -c \"UPDATE devices.\\\"Devices\\\" SET \\\"ComPort\\\" = '/dev/ttyACM0'\"",
            "docker restart etop-api"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            import sys
            sys.stdout.buffer.write(stdout.read())
            sys.stderr.buffer.write(stderr.read())
            
        print("Done.")
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
