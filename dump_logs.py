import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        cmd = "docker logs etop-api --tail 500"
        print(f"--- Running: {cmd} ---")
        stdin, stdout, stderr = client.exec_command(cmd)
        
        with open("api_logs.txt", "w", encoding="utf-8") as f:
            f.write(stdout.read().decode('utf-8', errors='replace'))
            f.write(stderr.read().decode('utf-8', errors='replace'))
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
