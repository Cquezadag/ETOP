import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "ls -la /opt/monitoreo/.git",
            "git --version",
            "ssh -T git@github.com -o StrictHostKeyChecking=no"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            print(stdout.read().decode('utf-8'))
            print("ERR: ", stderr.read().decode('utf-8'))
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
