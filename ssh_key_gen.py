import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "if [ ! -f ~/.ssh/id_rsa ]; then ssh-keygen -t ed25519 -C 'proxmox-deploy' -f ~/.ssh/id_rsa -N ''; fi",
            "cat ~/.ssh/id_rsa.pub"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            print(stdout.read().decode('utf-8'))
            err = stderr.read().decode('utf-8')
            if err:
                print("ERR: ", err)
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
