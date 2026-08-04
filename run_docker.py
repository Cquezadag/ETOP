import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "cd /opt/etop && docker compose up -d --build"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            exit_status = stdout.channel.recv_exit_status()
            
            # Using sys.stdout.buffer.write to avoid any charmap issues
            import sys
            out = stdout.read()
            sys.stdout.buffer.write(out)
            err = stderr.read()
            sys.stderr.buffer.write(err)
            
            if exit_status != 0:
                print(f"Command failed with exit status {exit_status}! Stopping.")
                break
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
