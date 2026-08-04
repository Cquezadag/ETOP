import paramiko
import os

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        sftp = client.open_sftp()
        
        # Files to upload
        files_to_upload = [
            (r'd:\ETOP\src\ETOP.Application\Devices\Commands\SendCommand\SendCommandCommand.cs', '/opt/etop/src/ETOP.Application/Devices/Commands/SendCommand/SendCommandCommand.cs'),
            (r'd:\ETOP\src\ETOP.Application\Devices\Commands\SendCommand\SendCommandCommandValidator.cs', '/opt/etop/src/ETOP.Application/Devices/Commands/SendCommand/SendCommandCommandValidator.cs'),
            (r'd:\ETOP\src\ETOP.Application\Devices\Commands\SendCommand\SendCommandCommandHandler.cs', '/opt/etop/src/ETOP.Application/Devices/Commands/SendCommand/SendCommandCommandHandler.cs'),
            (r'd:\ETOP\src\ETOP.API\Controllers\DevicesController.cs', '/opt/etop/src/ETOP.API/Controllers/DevicesController.cs')
        ]
        
        for local_file, remote_file in files_to_upload:
            print(f"Uploading {local_file} to {remote_file}")
            sftp.put(local_file, remote_file)
            
        sftp.close()
        
        # Rebuild and restart API
        commands = [
            "cd /opt/etop && docker compose build etop-api && docker compose up -d etop-api"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            
            # Print output line by line as it comes
            for line in stdout:
                print(line, end="")
            for line in stderr:
                print(line, end="")
            
    finally:
        client.close()

if __name__ == '__main__':
    run()
