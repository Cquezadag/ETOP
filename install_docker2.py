import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin",
            "rm -rf /opt/etop",
            "git clone git@github.com:Cquezadag/ETOP.git /opt/etop",
            "cd /opt/etop && docker compose up -d --build"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            exit_status = stdout.channel.recv_exit_status()
            print(stdout.read().decode('utf-8', errors='replace'))
            err = stderr.read().decode('utf-8', errors='replace')
            if err:
                print("ERR: ", err)
            if exit_status != 0:
                print("Command failed! Stopping.")
                break
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
