import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "netstat -tulpn",
            "ps aux | grep -i dotnet",
            "ps aux | grep -i node",
            "ls -la /opt/monitoreo"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            print(stdout.read().decode('utf-8'))
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
