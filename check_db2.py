import paramiko, sys

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
    try:
        cmd = 'cat /opt/etop/docker-compose.yml | grep POSTGRES_DB'
        stdin, stdout, stderr = client.exec_command(cmd)
        print("=== DB NAME ===")
        print(stdout.read().decode('utf-8', errors='replace'))
        
        cmd = 'docker exec etop-postgres psql -U etop_user -d etop_db -c "\\dt"'
        stdin, stdout, stderr = client.exec_command(cmd)
        print("=== TABLES IN etop_db ===")
        print(stdout.read().decode('utf-8', errors='replace'))
    finally:
        client.close()

if __name__ == '__main__':
    run()
