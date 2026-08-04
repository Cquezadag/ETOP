import paramiko
import os

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        sftp = client.open_sftp()
        local_path = r'd:\ETOP\local_etop.sql'
        remote_path = '/root/local_etop.sql'
        
        print(f"Uploading {local_path} to {remote_path}...")
        sftp.put(local_path, remote_path)
        print("Upload successful.")
        sftp.close()
        
    finally:
        client.close()

if __name__ == '__main__':
    run()
