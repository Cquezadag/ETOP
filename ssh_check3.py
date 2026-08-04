import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "find / -name 'ETOP.API*' 2>/dev/null",
            "find / -name 'ETOP*' 2>/dev/null",
            "ps aux | grep -i etop"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            print(stdout.read().decode('utf-8'))
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
