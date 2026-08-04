import paramiko
import time
import sys

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "rm -rf /opt/etop",
            "git clone git@github.com:Cquezadag/ETOP.git /opt/etop",
            "cd /opt/etop && docker compose up -d --build"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            # Some commands like docker compose take time, we read line by line
            exit_status = stdout.channel.recv_exit_status() # Blocking call
            print(stdout.read().decode('utf-8'))
            err = stderr.read().decode('utf-8')
            if err:
                print("ERR: ", err)
            print(f"Exit status: {exit_status}")
            if exit_status != 0:
                print("Command failed! Stopping.")
                break
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
