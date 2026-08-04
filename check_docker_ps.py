import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "cd /opt/etop && docker compose ps",
            "docker ps"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            # Just read binary and replace bad characters manually
            out = stdout.read().decode('utf-8', errors='ignore')
            print(out)
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
