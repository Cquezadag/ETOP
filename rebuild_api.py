import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        # We will use scp to copy RecordingsController.cs from Windows to Linux
        sftp = client.open_sftp()
        sftp.put(r'd:\ETOP\src\ETOP.API\Controllers\RecordingsController.cs', '/opt/etop/src/ETOP.API/Controllers/RecordingsController.cs')
        sftp.close()
        
        commands = [
            "cd /opt/etop && docker compose up --build -d etop-api"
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
