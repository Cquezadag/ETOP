import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        # Look for ETOP deployment directories
        commands = [
            "ls -la /var/www",
            "ls -la /opt",
            "systemctl list-units --type=service | grep -i etop",
            "find / -maxdepth 3 -type d -name '*ETOP*' 2>/dev/null",
            "find / -maxdepth 3 -type d -name '*etop*' 2>/dev/null"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            print(stdout.read().decode('utf-8'))
            err = stderr.read().decode('utf-8')
            if err:
                print(f"ERR: {err}")
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
