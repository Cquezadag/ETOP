import paramiko, sys

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
    try:
        # Check logs for the adapter connection
        cmd = "docker logs etop-api --tail 100 2>&1"
        stdin, stdout, stderr = client.exec_command(cmd)
        print("=== API LOGS ===")
        print(stdout.read().decode('utf-8', errors='replace'))
    finally:
        client.close()

if __name__ == '__main__':
    run()
