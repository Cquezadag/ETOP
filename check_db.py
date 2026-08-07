import paramiko, sys

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
    try:
        cmd = 'docker exec etop-postgres psql -U postgres -d etop -c "\\dt"'
        stdin, stdout, stderr = client.exec_command(cmd)
        print("=== TABLES IN DB ===")
        print(stdout.read().decode('utf-8', errors='replace'))
    finally:
        client.close()

if __name__ == '__main__':
    run()
